namespace Themia.Core.Files;

/// <summary>[S-24242] What changed under a query's folders, path by path.</summary>
/// <param name="Listed">Files and folders that came, went or were renamed (the old name and the new).</param>
/// <param name="Written">Files whose size or date changed.</param>
public sealed record FileQueryTouched(IReadOnlyCollection<string> Listed, IReadOnlyCollection<string> Written);

/// <summary>
/// [S-24242] The changes a watch hears between two looks: each path once, <see cref="Most"/> at the most. More than that, or changes that
/// were lost, and what changed is not known any more: only a whole search can say. Any thread.
/// </summary>
public sealed class FileQueryChanges
{
    /// <summary>The most paths looked at one by one; a copied folder tree is searched whole instead.</summary>
    public const int Most = 256;

    private readonly Lock _lock = new();
    private HashSet<string> _listed = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _written = new(StringComparer.OrdinalIgnoreCase);
    private bool _lost;

    /// <summary>Whether every change since the last <see cref="Take"/> is known by its path.</summary>
    public bool Known
    {
        get
        {
            lock (_lock)
            {
                return !_lost;
            }
        }
    }

    public void Listed(string path) => Add(path, listed: true);

    public void Written(string path) => Add(path, listed: false);

    /// <summary>Changes were missed.</summary>
    public void Lose()
    {
        lock (_lock)
        {
            (_lost, _listed, _written) = (true, New(), New());
        }
    }

    /// <summary>What changed since the last time, and from now on nothing; null where that is not known.</summary>
    public FileQueryTouched? Take()
    {
        lock (_lock)
        {
            var taken = _lost ? null : new FileQueryTouched(_listed, _written);
            (_lost, _listed, _written) = (false, New(), New());
            return taken;
        }
    }

    private void Add(string path, bool listed)
    {
        lock (_lock)
        {
            if (_lost)
            {
                return;
            }

            (listed ? _listed : _written).Add(path);
            if (_listed.Count + _written.Count > Most)
            {
                (_lost, _listed, _written) = (true, New(), New());
            }
        }
    }

    private static HashSet<string> New() => new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// [S-24243] How often a running search says how far it is: soon for the first time, then ever more seldom (every second at the most), so a long one
/// does not keep the widget drawing its list again.
/// </summary>
public sealed class FileQueryPace(TimeProvider clock)
{
    private static readonly TimeSpan First = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan Slowest = TimeSpan.FromSeconds(1);

    private long _last = clock.GetTimestamp();
    private TimeSpan _wait = First;

    /// <summary>Whether to say it now; the next time is counted from here.</summary>
    public bool Due()
    {
        if (clock.GetElapsedTime(_last) < _wait)
        {
            return false;
        }

        _last = clock.GetTimestamp();
        _wait = _wait * 2 < Slowest ? _wait * 2 : Slowest;
        return true;
    }
}
