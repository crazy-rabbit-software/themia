namespace Themia.Core.SystemData;

/// <summary>
/// [S-24691] The answer of a source that is read off the UI thread, begun a moment before the tick that shows it
/// (<see cref="Themia.Core.Time.TickSchedule.Lead"/>). One that came before the tick asked waits here and is shown with everything else the
/// tick draws; one that came after is shown as it comes, as ever. Not thread-safe: the hub's thread alone.
/// </summary>
public sealed class EarlyReading<T>
{
    /// <summary>The oldest an answer may be when it is asked for: a tick that never came (the PC slept) leaves none for the next.</summary>
    public const int FreshMs = 1000;

    private (T Value, long At)? _kept;
    private bool _early;

    /// <summary>A read begins; <paramref name="early"/>: before anything asked for it.</summary>
    public void Begin(bool early) => _early = early;

    /// <summary>The read that is out is asked for now: its answer is shown as it comes.</summary>
    public void Ask() => _early = false;

    /// <summary>Whether the answer is kept until it is asked for; false: show it now.</summary>
    public bool Keep(T value, long now)
    {
        _kept = _early ? (value, now) : null;
        return _early;
    }

    /// <summary>The answer kept, once, while it is fresh.</summary>
    public bool Take(long now, out T value)
    {
        var kept = _kept;
        _kept = null;
        value = kept is { } k ? k.Value : default!;
        return kept is { } at && now - at.At <= FreshMs;
    }
}
