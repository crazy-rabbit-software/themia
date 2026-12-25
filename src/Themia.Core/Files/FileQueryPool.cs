using Themia.Core.Diagnostics;

namespace Themia.Core.Files;

/// <summary>What follows a query's folders for changes.</summary>
public interface IFileQueryWatch : IDisposable
{
    /// <summary>Every folder of the query is followed; false where one cannot be (some network shares, a folder that is not there).</summary>
    bool Whole { get; }
}

/// <summary>What changed under a query's folders.</summary>
public enum FileQueryNews
{
    /// <summary>A file or a folder came, went or was renamed: the list may be another.</summary>
    Listed,

    /// <summary>A file was written: only its size and date, which wait for the next tick (a log is written all the time).</summary>
    Written,
}

/// <summary>One search done: what it found, and what follows the folders since before it began.</summary>
public readonly record struct FileQueryRead(FileQueryResult Result, IFileQueryWatch Watch);

/// <summary>
/// [S-20264] The queries being answered, one search for every widget that asks for the same (<see cref="FileQuery.Key"/>),
/// begun with the first and let go with the last. A search is single-flight; what changes during one is looked at after it.
/// <para>
/// When a change is searched for: a file come or gone at once where the last search was small (<see cref="Small"/>), else, and
/// for one only written, at the widgets' next tick, so a busy tree costs one search a tick and not one a change. Folders that cannot be followed are searched again
/// every <see cref="Blind"/>, at a tick. No clock of its own. UI thread; the search itself is the caller's to run elsewhere.
/// </para>
/// </summary>
/// <param name="read">Search off the thread: the query, what follows it now (kept when it is whole), and what to call on this thread when something changed.</param>
public sealed class FileQueryPool(Func<FileQuery, IFileQueryWatch?, Action<FileQueryNews>, CancellationToken, Task<FileQueryRead>> read, TimeProvider clock)
{
    private const string Scope = "file-query";

    /// <summary>The most folders of a search that is run again at once for a change.</summary>
    public const int Small = 200;

    /// <summary>How long folders that cannot be followed go unread.</summary>
    public static readonly TimeSpan Blind = TimeSpan.FromMinutes(5);

    private readonly Dictionary<string, Search> _searches = new(StringComparer.Ordinal);

    /// <summary>How many searches are kept up to date now.</summary>
    public int Count => _searches.Count;

    public IFileQuery Open(FileQuery query, Action changed)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(changed);
        if (!_searches.TryGetValue(query.Key, out var search))
        {
            search = new Search(this, query);
            _searches.Add(query.Key, search);
        }

        return search.Join(changed);
    }

    private sealed class Search(FileQueryPool pool, FileQuery query)
    {
        private readonly List<Lease> _leases = [];
        private readonly CancellationTokenSource _ended = new();
        private IFileQueryWatch? _watch;
        private long _readAt;
        private bool _again;
        private bool _stale;

        public FileQueryResult? Current { get; private set; }

        public bool Busy { get; private set; }

        public bool Failed { get; private set; }

        public Lease Join(Action changed)
        {
            var lease = new Lease(this, changed);
            _leases.Add(lease);
            if (_leases.Count == 1)
            {
                _ = ReadAsync();
            }

            return lease;
        }

        public void Leave(Lease lease)
        {
            _leases.Remove(lease);
            if (_leases.Count > 0)
            {
                return;
            }

            pool._searches.Remove(query.Key);
            _ended.Cancel();
            _watch?.Dispose();
            _watch = null;
        }

        public void Refresh()
        {
            // [S-23824] Once in the Refresh of every widget.
            if (!Themia.Core.Sync.RefreshRound.Asks(this))
            {
                return;
            }

            if (Busy)
            {
                _again = true;
                return;
            }

            _ = ReadAsync();
        }

        public void Tick()
        {
            if (!Busy && (_stale || (_watch is not { Whole: true } && pool.Clock.GetElapsedTime(_readAt) >= Blind)))
            {
                _ = ReadAsync();
            }
        }

        /// <summary>Something under the query's folders changed.</summary>
        private void OnChanged(FileQueryNews news)
        {
            if (_ended.IsCancellationRequested)
            {
                return;
            }

            _stale = true;
            if (news != FileQueryNews.Listed || !IsSmall)
            {
                return;
            }

            if (Busy)
            {
                _again = true;
            }
            else
            {
                _ = ReadAsync();
            }
        }

        private bool IsSmall => Current is { } last && last.FoldersRead + last.Unreadable <= Small;

        private async Task ReadAsync()
        {
            Busy = true;
            try
            {
                do
                {
                    _again = false;
                    _stale = false;
                    Tell();
                    try
                    {
                        var done = await pool.Read(query, _watch, OnChanged, _ended.Token).ConfigureAwait(true);
                        if (_ended.IsCancellationRequested)
                        {
                            done.Watch.Dispose();
                            return;
                        }

                        (Current, _watch, Failed) = (done.Result, done.Watch, false);
                    }
                    catch (OperationCanceledException) when (_ended.IsCancellationRequested)
                    {
                        return; // the last widget that asked is gone
                    }
                    catch (Exception ex)
                    {
                        Log.Error(Scope, $"a search failed: {ex.GetType().Name}");
                        Failed = true;
                    }

                    _readAt = pool.Clock.GetTimestamp();
                }
                while (_again);
            }
            finally
            {
                Busy = false;
            }

            Tell();
        }

        private void Tell()
        {
            foreach (var lease in _leases.ToArray())
            {
                lease.Tell();
            }
        }
    }

    private TimeProvider Clock { get; } = clock;

    private Func<FileQuery, IFileQueryWatch?, Action<FileQueryNews>, CancellationToken, Task<FileQueryRead>> Read { get; } = read;

    /// <summary>One widget's part in a search.</summary>
    private sealed class Lease(Search search, Action changed) : IFileQuery
    {
        private bool _left;

        public FileQueryResult? Current => search.Current;

        public bool Busy => search.Busy;

        public bool Failed => search.Failed;

        public void Refresh()
        {
            if (!_left)
            {
                search.Refresh();
            }
        }

        public void Tick()
        {
            if (!_left)
            {
                search.Tick();
            }
        }

        public void Tell()
        {
            if (_left)
            {
                return;
            }

            try
            {
                changed();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "a query's listener failed", ex);
            }
        }

        public void Dispose()
        {
            if (!_left)
            {
                _left = true;
                search.Leave(this);
            }
        }
    }
}
