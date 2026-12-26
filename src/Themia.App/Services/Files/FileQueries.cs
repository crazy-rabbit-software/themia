using Microsoft.UI.Dispatching;
using Themia.Core.Files;
using Themia.Core.Widgets;

namespace Themia.App.Services.Files;

/// <summary>
/// [S-20264] The host's searches for files (<c>IWidgetHost.Folders.Find</c>): Core's one search a query
/// (<see cref="FileQueryPool"/>) over the disk (<see cref="FileQueryWalk"/>) on the thread pool, its folders followed by
/// <see cref="FolderWatch"/>. The folders are followed before they are read, so nothing that changes meanwhile is missed.
/// </summary>
internal static class FileQueries
{
    private static readonly FileQueryPool Pool = new(ReadAsync, TimeProvider.System);

    public static IFileQuery Open(FileQuery query, Action changed) => Pool.Open(query, changed);

    /// <summary>
    /// [S-24242] How long a change waits for the next one before it is looked at: a program saves a file in several steps (a temporary one, a rename), and
    /// a copy brings many. Only how often is looked depends on it: what comes later is looked at after it.
    /// </summary>
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(200);

    private static Task<FileQueryRead> ReadAsync(FileQueryAsk ask)
    {
        var queue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("a query must be asked on a thread with a dispatcher queue");

        // Following a folder touches it too, and one on a dead share takes its time: both on the pool.
        return Task.Run(() => SearchAsync(ask, queue), ask.Token);
    }

    private static async Task<FileQueryRead> SearchAsync(FileQueryAsk ask, DispatcherQueue queue)
    {
        var (query, token) = (ask.Query, ask.Token);
        IEnumerable<WalkEntry> List(string folder) => FileQueryWalk.Disk(query, folder);

        var watch = ask.Watch as Watch;
        var follows = watch is { Whole: true } ? watch : new Watch(query, ask.Changed, queue);
        try
        {
            if (ask.Last is { } last && ReferenceEquals(follows, watch))
            {
                await Task.Delay(Settle, token).ConfigureAwait(false);
                if (follows.Changes.Take() is { } touched && FileQueryWalk.Again(query, last, touched, FileQueryWalk.Look, List, FileQueryLimits.Default, token) is { } known)
                {
                    return new FileQueryRead(known, follows);
                }
            }

            // Whatever changed until now, the search sees; what changes while it runs is looked at after it.
            follows.Changes.Take();
            var pace = new FileQueryPace(TimeProvider.System);
            void Going(IReadOnlyList<FolderEntry> files, int folders)
            {
                if (pace.Due())
                {
                    var soFar = new FileQuerySoFar([.. files], folders);

                    // Not posted when the UI thread is shutting down: nobody waits any more.
                    _ = queue.TryEnqueue(() => ask.Going!(soFar));
                }
            }

            var result = FileQueryWalk.Run(query, List, FileQueryLimits.Default, token, ask.Going is null ? null : Going);
            if (!ReferenceEquals(follows, watch))
            {
                watch?.Dispose();
            }

            return new FileQueryRead(result, follows);
        }
        catch when (!ReferenceEquals(follows, watch))
        {
            follows.Dispose();
            throw;
        }
        catch
        {
            // The changes were taken and not looked at.
            follows.Changes.Lose();
            throw;
        }
    }

    /// <summary>
    /// What follows a query's folders: for each the files that match arriving, going, renamed or written, and, where the
    /// folders below count, those moved in or out whole (which name no file).
    /// </summary>
    private sealed class Watch : IFileQueryWatch
    {
        private readonly List<FolderWatch> _watches = [];

        public Watch(FileQuery query, Action<FileQueryNews> changed, DispatcherQueue queue)
        {
            void Moved() => changed(FileQueryNews.Listed);
            foreach (var root in query.Roots)
            {
                _watches.Add(FolderWatch.OfFiles(root, Moved, () => changed(FileQueryNews.Written), Touched, queue, query.Subfolders, query.Patterns.Patterns));
                if (query.Subfolders)
                {
                    _watches.Add(FolderWatch.OfFolders(root, Moved, Touched, queue));
                }
            }
        }

        /// <summary>[S-24242] What changed since the last look.</summary>
        public FileQueryChanges Changes { get; } = new();

        public bool Whole => _watches.TrueForAll(w => w.Watching);

        public bool Known => Changes.Known;

        public void Dispose() => _watches.ForEach(w => w.Dispose());

        private void Touched(string? path, bool written)
        {
            if (path is null)
            {
                Changes.Lose();
            }
            else if (written)
            {
                Changes.Written(path);
            }
            else
            {
                Changes.Listed(path);
            }
        }
    }
}
