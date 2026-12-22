using Microsoft.UI.Dispatching;
using Themia.Core.Files;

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

    private static Task<FileQueryRead> ReadAsync(FileQuery query, IFileQueryWatch? watch, Action<FileQueryNews> changed, CancellationToken token)
    {
        var queue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("a query must be asked on a thread with a dispatcher queue");

        // Following a folder touches it too, and one on a dead share takes its time: both on the pool.
        return Task.Run(
            () =>
            {
                var follows = watch is { Whole: true } ? watch : new Watch(query, changed, queue);
                try
                {
                    var result = FileQueryWalk.Run(query, folder => FileQueryWalk.Disk(query, folder), FileQueryLimits.Default, token);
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
            },
            token);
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
                _watches.Add(FolderWatch.OfFiles(root, Moved, () => changed(FileQueryNews.Written), queue, query.Subfolders, query.Patterns.Patterns));
                if (query.Subfolders)
                {
                    _watches.Add(FolderWatch.OfFolders(root, Moved, queue));
                }
            }
        }

        public bool Whole => _watches.TrueForAll(w => w.Watching);

        public void Dispose() => _watches.ForEach(w => w.Dispose());
    }
}
