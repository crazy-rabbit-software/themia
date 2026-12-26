using Themia.Core.Diagnostics;

namespace Themia.Core.Files;

/// <summary>What follows a query's folders for changes.</summary>
public interface IFileQueryWatch : IDisposable
{
    /// <summary>Every folder of the query is followed; false where one cannot be (some network shares, a folder that is not there).</summary>
    bool Whole { get; }

    /// <summary>[S-24242] What changed since the last look is known path by path (<see cref="FileQueryChanges.Known"/>).</summary>
    bool Known { get; }
}

/// <summary>What changed under a query's folders.</summary>
public enum FileQueryNews
{
    /// <summary>A file or a folder came, went or was renamed: the list may be another.</summary>
    Listed,

    /// <summary>A file was written: only its size and date, which wait for the next tick (a log is written all the time).</summary>
    Written,
}

/// <summary>[S-24242] One search asked for.</summary>
/// <param name="Query">What is looked for.</param>
/// <param name="Watch">What follows the folders now; null before the first search. Kept when it is whole.</param>
/// <param name="Last">What was found last, when only what changed since is to be looked at; null: the whole query is searched.</param>
/// <param name="Changed">What to call on the asking thread when something changed.</param>
/// <param name="Going">[S-24243] What to call there as the search goes; null: nobody waits for it.</param>
/// <param name="Token">Ends it.</param>
public sealed record FileQueryAsk(FileQuery Query, IFileQueryWatch? Watch, FileQueryResult? Last, Action<FileQueryNews> Changed, Action<FileQuerySoFar>? Going, CancellationToken Token);

/// <summary>One search done: what it found, and what follows the folders since before it began.</summary>
public readonly record struct FileQueryRead(FileQueryResult Result, IFileQueryWatch Watch);

/// <summary>
/// [S-20264] The queries being answered, one search for every widget that asks for the same (<see cref="FileQuery.Key"/>),
/// begun with the first and let go with the last. A search is single-flight; what changes during one is looked at after it.
/// <para>
/// [S-24242] What changed is looked at and nothing else. When: a file come or gone at once, one only written at the widgets' next tick (a log is
/// written all the time). Where what changed is not known path by path (too much at once), the whole query is searched: at once
/// where the last search was small (<see cref="Small"/>), else at the tick. Folders that cannot be followed are searched again
/// every <see cref="Blind"/>, at a tick. No clock of its own. UI thread; the search itself is the caller's to run elsewhere.
/// </para>
/// <para>
/// [S-24245] What the last few searches found is kept after they are let go: a widget shown again (its view switched back) shows it at once
/// while the search runs. Nothing is followed or read for it meanwhile.
/// </para>
/// </summary>
/// <param name="read">Search off the thread.</param>
public sealed class FileQueryPool(Func<FileQueryAsk, Task<FileQueryRead>> read, TimeProvider clock)
{
    private const string Scope = "file-query";

    /// <summary>The most folders of a search that is run again at once for a change.</summary>
    public const int Small = 200;

    /// <summary>How long folders that cannot be followed go unread.</summary>
    public static readonly TimeSpan Blind = TimeSpan.FromMinutes(5);

    /// <summary>[S-24245] The most answers kept for searches nobody asks for now.</summary>
    public const int Kept = 4;

    private readonly Dictionary<string, Search> _searches = new(StringComparer.Ordinal);

    /// <summary>[S-24245] The answers of the searches let go last, oldest first.</summary>
    private readonly List<(string Key, FileQueryResult Found)> _kept = [];

    /// <summary>How many searches are kept up to date now.</summary>
    public int Count => _searches.Count;

    public IFileQuery Open(FileQuery query, Action changed)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(changed);
        if (!_searches.TryGetValue(query.Key, out var search))
        {
            search = new Search(this, query, _kept.Find(kept => kept.Key == query.Key).Found);
            _kept.RemoveAll(kept => kept.Key == query.Key);
            _searches.Add(query.Key, search);
        }

        return search.Join(changed);
    }

    private void Keep(string key, FileQueryResult found)
    {
        _kept.Add((key, found));
        if (_kept.Count > Kept)
        {
            _kept.RemoveAt(0);
        }
    }

    private sealed class Search(FileQueryPool pool, FileQuery query, FileQueryResult? kept)
    {
        private readonly List<Lease> _leases = [];
        private readonly CancellationTokenSource _ended = new();
        private IFileQueryWatch? _watch;
        private long _readAt;

        /// <summary>A search or a look at changes is out: one at a time.</summary>
        private bool _running;
        private bool _again;

        /// <summary>The next search is of the whole query, whatever is known.</summary>
        private bool _whole = true;
        private bool _stale;

        public FileQueryResult? Current { get; private set; } = kept;

        public FileQuerySoFar? SoFar { get; private set; }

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
            if (Current is { } found)
            {
                pool.Keep(query.Key, found);
            }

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

            _whole = true;
            if (_running)
            {
                _again = true;
                return;
            }

            _ = ReadAsync();
        }

        public void Tick()
        {
            if (!_running && (_stale || (_watch is not { Whole: true } && pool.Clock.GetElapsedTime(_readAt) >= Blind)))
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
            if (news != FileQueryNews.Listed || !(IsSmall || _watch is { Known: true }))
            {
                return;
            }

            if (_running)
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
            _running = true;
            try
            {
                do
                {
                    // [S-24242] What is known to have changed is looked at quietly; a search of the whole query is said to run.
                    var last = !_whole && _watch is { Whole: true, Known: true } ? Current : null;
                    (_again, _stale, _whole) = (false, false, false);
                    if (last is null)
                    {
                        Busy = true;
                        Tell();
                    }

                    try
                    {
                        var ask = new FileQueryAsk(query, _watch, last, OnChanged, Current is null ? OnGoing : null, _ended.Token);
                        var done = await pool.Read(ask).ConfigureAwait(true);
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
                        (Failed, _whole) = (true, true);
                    }

                    SoFar = null;

                    _readAt = pool.Clock.GetTimestamp();
                }
                while (_again);
            }
            finally
            {
                (_running, Busy, SoFar) = (false, false, null);
            }

            Tell();
        }

        /// <summary>[S-24243] The first search says how far it is.</summary>
        private void OnGoing(FileQuerySoFar soFar)
        {
            if (Busy && Current is null && !_ended.IsCancellationRequested)
            {
                SoFar = soFar;
                Tell();
            }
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

    private Func<FileQueryAsk, Task<FileQueryRead>> Read { get; } = read;

    /// <summary>One widget's part in a search.</summary>
    private sealed class Lease(Search search, Action changed) : IFileQuery
    {
        private bool _left;

        public FileQueryResult? Current => search.Current;

        public FileQuerySoFar? SoFar => search.SoFar;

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
