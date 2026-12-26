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

        public bool Known { get; set; }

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
    private readonly List<FileQueryAsk> _asks = [];
    private readonly Watch _watch = new();
    private readonly FileQueryPool _pool;

    public FileQueryPoolTests() => _pool = new FileQueryPool(
        ask =>
        {
            var done = new TaskCompletionSource<FileQueryRead>();
            _asks.Add(ask);
            _reads.Add((done, ask.Changed, ask.Token));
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

    [Fact]
    public void S24242_what_is_known_to_have_changed_is_looked_at_at_once_however_large_the_tree_and_quietly()
    {
        using var query = _pool.Open(Query(), () => { });
        Assert.Null(_asks[0].Last);
        End(0, 10_000);
        _watch.Known = true;

        _reads[0].News(FileQueryNews.Listed);
        Assert.Same(query.Current, _asks[1].Last);
        Assert.False(query.Busy);
        End(1, 10_000);

        // Written waits for the tick, and is looked at alone then.
        _reads[1].News(FileQueryNews.Written);
        Assert.Equal(2, _asks.Count);
        query.Tick();
        Assert.Same(query.Current, _asks[2].Last);

        // Refresh searches the whole query, after the look that is out.
        query.Refresh();
        End(2);
        Assert.Null(_asks[3].Last);
        Assert.True(query.Busy);
        End(3);

        // One that failed left its changes unseen: the whole query next.
        _reads[3].News(FileQueryNews.Listed);
        _reads[4].Done.SetException(new IOException("a"));
        _reads[4].News(FileQueryNews.Listed);
        Assert.Null(_asks[5].Last);
        End(5);
    }

    [Fact]
    public void S24243_the_first_search_says_how_far_it_is_and_a_later_one_keeps_what_was_found()
    {
        var told = 0;
        using var query = _pool.Open(Query(), () => told++);
        var before = told;
        _asks[0].Going!(new FileQuerySoFar([], 40));
        Assert.Equal((40, before + 1), (query.SoFar!.FoldersRead, told));

        End(0);
        Assert.Null(query.SoFar);
        _asks[0].Going!(new FileQuerySoFar([], 50)); // said late
        Assert.Null(query.SoFar);

        query.Refresh();
        Assert.Null(_asks[1].Going);
        End(1);
    }

    [Fact]
    public void S24245_a_query_asked_again_starts_with_what_it_found_last_and_only_a_few_are_kept()
    {
        var one = _pool.Open(Query("1.*"), () => { });
        End(0);
        var found = one.Current;
        one.Dispose();

        one = _pool.Open(Query("1.*"), () => { });
        Assert.Same(found, one.Current);
        Assert.True(one.Busy);
        Assert.Null(_asks[1].Last); // nothing followed it meanwhile
        one.Dispose();

        for (var i = 0; i < FileQueryPool.Kept; i++)
        {
            var other = _pool.Open(Query($"other{i}.*"), () => { });
            End(i + 2);
            other.Dispose();
        }

        using var late = _pool.Open(Query("1.*"), () => { });
        Assert.Null(late.Current);
    }
}

/// <summary>[S-24242] [S-24243] Only what changed looked at, over a made-up tree; what a watch gathers; how often a search says how far it is.</summary>
public sealed class FileQueryAgainTests
{
    private const string Root = @"C:\Work";

    private readonly Dictionary<string, WalkEntry> _there = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _listed = [];

    public FileQueryAgainTests()
    {
        Folder(Root);
        File(@"C:\Work\a.pptx");
        Folder(@"C:\Work\Decks");
        File(@"C:\Work\Decks\b.pptx");
        Folder(@"C:\Work\Decks\Old");
        File(@"C:\Work\Decks\Old\c.pptx");
    }

    private static FileQuery Query(bool deep = true, bool hidden = false) => FileQuery.Create([Root], "*.pptx", deep, hidden)!;

    private void File(string path, long size = 1, bool hidden = false, int day = 0)
        => _there[path] = new WalkEntry(new FolderEntry(Path.GetFileName(path), path, false, size, DateTimeOffset.UnixEpoch.AddDays(day), hidden));

    private void Folder(string path, bool hidden = false, bool link = false)
        => _there[path] = new WalkEntry(new FolderEntry(Path.GetFileName(path), path, true, 0, DateTimeOffset.UnixEpoch, hidden), link);

    private void Gone(string path)
    {
        foreach (var under in _there.Keys.Where(k => FileDrops.IsWithin(k, path)).ToList())
        {
            _there.Remove(under);
        }
    }

    private IEnumerable<WalkEntry> List(string folder)
    {
        lock (_listed)
        {
            _listed.Add(folder);
        }

        return [.. _there.Where(e => FileDrops.SamePath(FileDrops.Parent(e.Key), folder)).Select(e => e.Value)];
    }

    private FileQueryResult Whole(FileQuery query, FileQueryLimits? limits = null) => FileQueryWalk.Run(query, List, limits ?? FileQueryLimits.Default, CancellationToken.None);

    private FileQueryResult? Again(FileQuery query, FileQueryResult last, string[] listed, string[]? written = null, FileQueryLimits? limits = null)
    {
        _listed.Clear();
        return FileQueryWalk.Again(query, last, new FileQueryTouched(listed, written ?? []), path => _there.TryGetValue(path, out var found) ? found : null, List, limits ?? FileQueryLimits.Default, CancellationToken.None);
    }

    private static string[] Names(FileQueryResult? result) => [.. result!.Files.Select(f => f.Name).Order(StringComparer.Ordinal)];

    [Fact]
    public void S24242_a_file_that_comes_goes_or_is_renamed_is_looked_at_and_no_folder_read()
    {
        var last = Whole(Query());
        File(@"C:\Work\Decks\new.pptx");
        File(@"C:\Work\Decks\new.pdf");
        Gone(@"C:\Work\a.pptx");
        var now = Again(Query(), last, [@"C:\Work\Decks\new.pptx", @"C:\Work\Decks\new.pdf", @"C:\Work\a.pptx"]);
        Assert.Equal(["b.pptx", "c.pptx", "new.pptx"], Names(now));
        Assert.Empty(_listed);

        // The same as a whole search says.
        Assert.Equal(Names(Whole(Query())), Names(now));
    }

    [Fact]
    public void S24242_a_folder_that_goes_takes_what_was_below_it_and_one_that_comes_is_searched()
    {
        var last = Whole(Query());
        Gone(@"C:\Work\Decks");
        Folder(@"C:\Work\Talks");
        File(@"C:\Work\Talks\b.pptx");
        Folder(@"C:\Work\Talks\2026");
        File(@"C:\Work\Talks\2026\d.pptx");

        // Its files' own news in the same breath: each stands once.
        var now = Again(Query(), last, [@"C:\Work\Decks", @"C:\Work\Talks", @"C:\Work\Talks\2026", @"C:\Work\Talks\2026\d.pptx"]);
        Assert.Equal(["a.pptx", "b.pptx", "d.pptx"], Names(now));
        Assert.Equal([@"C:\Work\Talks", @"C:\Work\Talks\2026"], _listed);
    }

    [Fact]
    public void S24242_what_the_query_does_not_reach_stays_out()
    {
        Folder(@"C:\Work\.git", hidden: true);
        Folder(@"C:\Work\Loop", link: true);
        var last = Whole(Query());
        File(@"C:\Work\.git\x.pptx");
        File(@"C:\Work\Loop\x.pptx");
        File(@"C:\Work\~$a.pptx", hidden: true);
        Assert.Same(last, Again(Query(), last, [@"C:\Work\.git\x.pptx", @"C:\Work\Loop\x.pptx", @"C:\Work\~$a.pptx", @"C:\Work\.git", @"D:\Other\x.pptx"]));
        Assert.Contains("x.pptx", Names(Again(Query(hidden: true), last, [@"C:\Work\.git\x.pptx"])));

        var flat = Whole(Query(deep: false));
        Assert.Same(flat, Again(Query(deep: false), flat, [@"C:\Work\Decks\b.pptx"]));
    }

    [Fact]
    public void S24242_a_written_file_has_its_new_size_and_a_written_folder_says_nothing()
    {
        var last = Whole(Query());
        File(@"C:\Work\a.pptx", size: 9);
        var now = Again(Query(), last, [], [@"C:\Work\a.pptx", @"C:\Work\Decks", Root]);
        Assert.Equal(9, now!.Files.Single(f => f.Name == "a.pptx").Size);
        Assert.Equal(3, now.Files.Count);
        Assert.Empty(_listed);
    }

    [Fact]
    public void S24242_only_a_whole_search_can_say_when_its_own_folder_goes_or_a_bound_is_passed()
    {
        var last = Whole(Query());
        Assert.Null(Again(Query(), last, [Root]));
        Assert.Null(Again(Query(), last, [@"C:\"]));

        Folder(@"C:\Work\Talks");
        Assert.Null(Again(Query(), last, [@"C:\Work\Talks"], limits: new FileQueryLimits(last.FoldersRead, 100)));
    }

    [Fact]
    public void S24242_past_the_bound_the_newest_files_stay()
    {
        var limits = new FileQueryLimits(100, 3);
        var last = Whole(Query(), limits);
        File(@"C:\Work\new.pptx", day: 5);
        var now = Again(Query(), last, [@"C:\Work\new.pptx"], limits: limits);
        Assert.Equal((3, true), (now!.Files.Count, now.Capped));
        Assert.Contains("new.pptx", Names(now));
    }

    [Fact]
    public void S24242_a_watch_gathers_each_path_once_and_too_many_are_not_known()
    {
        var changes = new FileQueryChanges();
        changes.Listed(@"C:\Work\a");
        changes.Listed(@"c:\work\A");
        changes.Written(@"C:\Work\b");
        var taken = changes.Take()!;
        Assert.Equal((1, 1), (taken.Listed.Count, taken.Written.Count));
        Assert.Empty(changes.Take()!.Listed);

        for (var i = 0; i <= FileQueryChanges.Most; i++)
        {
            changes.Listed($@"C:\Work\{i}");
        }

        Assert.False(changes.Known);
        Assert.Null(changes.Take());
        Assert.True(changes.Known);
    }

    [Fact]
    public void S24241_folders_read_at_once_are_taken_in_their_order()
    {
        for (var i = 0; i < 200; i++)
        {
            Folder($@"C:\Work\{i:000}");
            File($@"C:\Work\{i:000}\{i:000}.pptx");
        }

        var query = Query();
        var turns = 0;
        IEnumerable<WalkEntry> Uneven(string folder)
        {
            Thread.SpinWait(Interlocked.Increment(ref turns) % 7 * 2000);
            return List(folder);
        }

        var files = FileQueryWalk.Run(query, Uneven, new FileQueryLimits(1000, 100), CancellationToken.None);
        Assert.Equal(Whole(query, new FileQueryLimits(1000, 100)).Files, files.Files);
        Assert.True(files.Capped);
    }

    private sealed class Clock : TimeProvider
    {
        public long Now { get; set; }

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => Now;
    }

    [Fact]
    public void S24243_a_search_says_how_far_it_is_soon_and_then_ever_more_seldom()
    {
        var clock = new Clock();
        var pace = new FileQueryPace(clock);
        var said = new List<long>();
        for (; clock.Now < 5000; clock.Now += 10)
        {
            if (pace.Due())
            {
                said.Add(clock.Now);
            }
        }

        Assert.Equal([150, 450, 1050, 2050, 3050, 4050], said);
    }
}
