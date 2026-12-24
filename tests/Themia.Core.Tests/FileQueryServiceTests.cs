using Themia.Core.Files;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20262] [S-20263] One search: what it covers, its bounds, what it passes by; over a made-up tree and the disk itself.</summary>
public sealed class FileQueryWalkTests
{
    private const string Root = @"C:\Work";

    private static FileQuery Query(string patterns = "*.pptx", bool deep = true, bool hidden = false, params string[] roots)
        => FileQuery.Create(roots.Length == 0 ? [Root] : roots, patterns, deep, hidden)!;

    private static WalkEntry File(string path, bool hidden = false) => new(new FolderEntry(Path.GetFileName(path), path, false, 1, DateTimeOffset.UnixEpoch, hidden));

    private static WalkEntry Folder(string path, bool hidden = false, bool link = false) => new(new FolderEntry(Path.GetFileName(path), path, true, 0, DateTimeOffset.UnixEpoch, hidden), link);

    private static FileQueryResult Run(FileQuery query, Dictionary<string, WalkEntry[]> tree, FileQueryLimits? limits = null)
        => FileQueryWalk.Run(query, folder => tree.TryGetValue(folder, out var held) ? held : throw new DirectoryNotFoundException(), limits ?? FileQueryLimits.Default, CancellationToken.None);

    private static readonly Dictionary<string, WalkEntry[]> Tree = new()
    {
        [Root] = [Folder(@"C:\Work\Decks"), File(@"C:\Work\a.pptx"), File(@"C:\Work\b.pdf"), Folder(@"C:\Work\.git", hidden: true), Folder(@"C:\Work\Loop", link: true)],
        [@"C:\Work\Decks"] = [File(@"C:\Work\Decks\c.PPTX"), File(@"C:\Work\Decks\~$c.pptx", hidden: true)],
        [@"C:\Work\.git"] = [File(@"C:\Work\.git\d.pptx")],
        [@"C:\Work\Loop"] = [File(@"C:\Work\Loop\a.pptx")],
    };

    [Fact]
    public void S20263_the_folders_below_are_searched_but_no_hidden_one_and_no_link()
    {
        var result = Run(Query(), Tree);
        Assert.Equal(["a.pptx", "c.PPTX"], result.Files.Select(f => f.Name));
        Assert.Equal((2, 0, 0, false), (result.FoldersRead, result.Unreadable, result.Missing.Count, result.Capped));

        Assert.Equal(["a.pptx"], Run(Query(deep: false), Tree).Files.Select(f => f.Name));
        Assert.Equal(["a.pptx", "c.PPTX", "~$c.pptx", "d.pptx"], Run(Query(hidden: true), Tree).Files.Select(f => f.Name));
    }

    [Fact]
    public void S20263_a_folder_that_cannot_be_read_is_counted_and_the_rest_searched()
    {
        var result = FileQueryWalk.Run(
            Query(roots: [Root, @"D:\Gone", @"E:\Denied"]),
            folder => folder switch
            {
                @"D:\Gone" => throw new DirectoryNotFoundException(),
                @"E:\Denied" => throw new UnauthorizedAccessException(),
                _ => Tree[folder],
            },
            FileQueryLimits.Default,
            CancellationToken.None);
        Assert.Equal((2, 2, 1, 1), (result.Files.Count, result.FoldersRead, result.Unreadable, result.Missing.Count));
    }

    [Fact]
    public void S20262_a_search_ends_at_its_bounds_and_says_so()
    {
        var files = Run(Query(), Tree, new FileQueryLimits(100, 1));
        Assert.Equal((1, true), (files.Files.Count, files.Capped));

        var folders = Run(Query(), Tree, new FileQueryLimits(1, 100));
        Assert.Equal((1, 1, true), (folders.Files.Count, folders.FoldersRead, folders.Capped));

        // Exactly at them is whole.
        Assert.False(Run(Query(), Tree, new FileQueryLimits(2, 2)).Capped);
    }

    [Fact]
    public void S20263_a_cancelled_search_ends_between_two_files()
    {
        using var cancel = new CancellationTokenSource();
        IEnumerable<WalkEntry> Endless(string folder)
        {
            yield return File(@"C:\Work\a.pptx");
            cancel.Cancel();
            yield return File(@"C:\Work\b.pptx");
            Assert.Fail("read on after it was cancelled");
        }

        Assert.Throws<OperationCanceledException>(() => FileQueryWalk.Run(Query(), Endless, FileQueryLimits.Default, cancel.Token));
    }

    [Fact]
    public void S20263_the_disks_own_listing_is_what_the_search_reads()
    {
        var root = Directory.CreateTempSubdirectory("themia-query-").FullName;
        try
        {
            var below = Directory.CreateDirectory(Path.Combine(root, "Decks", "2026")).FullName;
            System.IO.File.WriteAllText(Path.Combine(root, "a.pptx"), "four");
            System.IO.File.WriteAllText(Path.Combine(root, "b.pdf"), string.Empty);
            System.IO.File.WriteAllText(Path.Combine(below, "c.PPTX"), string.Empty);

            var query = Query(roots: [root, root + "-gone"]);
            var result = FileQueryWalk.Run(query, folder => FileQueryWalk.Disk(query, folder), FileQueryLimits.Default, CancellationToken.None);
            Assert.Equal([Path.Combine(root, "a.pptx"), Path.Combine(below, "c.PPTX")], result.Files.Select(f => f.FullPath));
            Assert.Equal((4, 3, 1), (result.Files[0].Size, result.FoldersRead, result.Missing.Count));
            Assert.True(DateTimeOffset.Now - result.Files[0].Modified < TimeSpan.FromHours(1));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

/// <summary>[S-20264] The searches shared: one for all who ask the same, one at a time, and when a change is searched for.</summary>
public sealed class FileQueryPoolTests
{
    private sealed class Watch : IFileQueryWatch
    {
        public bool Whole { get; set; } = true;

        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    private sealed class Clock : TimeProvider
    {
        public long Now { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Now;
    }

    private readonly Clock _clock = new();
    private readonly List<(TaskCompletionSource<FileQueryRead> Done, Action<FileQueryNews> News, CancellationToken Token)> _reads = [];
    private readonly Watch _watch = new();
    private readonly FileQueryPool _pool;

    public FileQueryPoolTests() => _pool = new FileQueryPool(
        (_, _, news, token) =>
        {
            var done = new TaskCompletionSource<FileQueryRead>();
            _reads.Add((done, news, token));
            return done.Task;
        },
        _clock);

    private static FileQuery Query(string patterns = "*.pptx") => FileQuery.Create([@"C:\Work"], patterns, true, false)!;

    private void End(int read, int folders = 1) => _reads[read].Done.SetResult(new FileQueryRead(new FileQueryResult([], folders, 0, [], false), _watch));

    [Fact]
    public void S20264_two_who_ask_the_same_share_one_search_and_the_last_to_leave_ends_it()
    {
        var (told, other) = (0, 0);
        var one = _pool.Open(Query(), () => told++);
        var two = _pool.Open(Query("*.PPTX"), () => other++);
        var three = _pool.Open(Query("*.pdf"), () => { });
        Assert.Equal((2, 2), (_reads.Count, _pool.Count));
        Assert.True(two.Busy);

        End(0);
        Assert.False(one.Busy);
        Assert.Same(one.Current, two.Current);
        Assert.Equal((1, true), (other, told >= 1));

        one.Dispose();
        one.Dispose();
        Assert.Equal((2, 0), (_pool.Count, _watch.Disposed));
        two.Dispose();
        Assert.Equal((1, 1), (_pool.Count, _watch.Disposed));

        three.Dispose();
        Assert.True(_reads[1].Token.IsCancellationRequested);
        End(1);
        Assert.Equal(2, _watch.Disposed); // what a search let go had begun to follow is let go too
    }

    [Fact]
    public void S20264_a_file_come_in_a_small_tree_is_searched_for_at_once_and_during_a_search_once_after_it()
    {
        using var query = _pool.Open(Query(), () => { });
        End(0);
        _reads[0].News(FileQueryNews.Listed);
        Assert.Equal(2, _reads.Count);

        _reads[0].News(FileQueryNews.Listed);
        _reads[0].News(FileQueryNews.Listed);
        Assert.Equal(2, _reads.Count);
        End(1);
        Assert.Equal(3, _reads.Count);
        End(2);
        Assert.Equal((3, false), (_reads.Count, query.Busy));
    }

    [Fact]
    public void S20264_a_large_tree_and_a_file_only_written_wait_for_the_tick()
    {
        using var query = _pool.Open(Query(), () => { });
        End(0, FileQueryPool.Small + 1);
        query.Tick();
        Assert.Single(_reads); // nothing changed: nothing is read

        _reads[0].News(FileQueryNews.Listed);
        Assert.Single(_reads);
        query.Tick();
        Assert.Equal(2, _reads.Count);
        End(1);

        _reads[0].News(FileQueryNews.Written);
        Assert.Equal(2, _reads.Count);
        query.Tick();
        Assert.Equal(3, _reads.Count);
    }

    [Fact]
    public void S20264_folders_that_cannot_be_followed_are_searched_again_at_the_slow_cadence()
    {
        _watch.Whole = false;
        using var query = _pool.Open(Query(), () => { });
        End(0);
        query.Tick();
        Assert.Single(_reads);

        _clock.Now += FileQueryPool.Blind.Ticks;
        query.Tick();
        Assert.Equal(2, _reads.Count);
    }

    [Fact]
    public void S20264_a_failed_search_says_so_keeps_what_was_found_and_the_user_can_ask_again()
    {
        using var query = _pool.Open(Query(), () => { });
        End(0);
        var found = query.Current;
        query.Refresh();
        query.Refresh();
        _reads[1].Done.SetException(new IOException("a"));
        Assert.True(query.Failed);
        Assert.Same(found, query.Current);

        // The second Refresh came during the first's search: once more after it.
        Assert.Equal(3, _reads.Count);
        End(2);
        Assert.Equal((false, false), (query.Failed, query.Busy));
    }
}
