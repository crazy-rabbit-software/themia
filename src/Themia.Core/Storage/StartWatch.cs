namespace Themia.Core.Storage;

/// <summary>
/// [S-890] [S-20080] [S-20081] One start of the app under the crash-loop guard (<see cref="BootGuard"/>): when it
/// counts as good, and when a safe one stops being safe.
/// <para>
/// Nothing is counted down: each question is asked of the surfaces and cards as they are now, so a surface that
/// closed before it was ever drawn cannot leave a good start unfinished on disk, and with it a later start in safe mode.
/// </para>
/// </summary>
public sealed class StartWatch
{
    private readonly BootGuard _guard;
    private bool _good;

    /// <param name="paused">[S-23863] Safe whatever the guard says: the last start froze.</param>
    public StartWatch(BootGuard guard, bool paused = false)
    {
        ArgumentNullException.ThrowIfNull(guard);
        _guard = guard;
        Safe = guard.Begin() || paused;
    }

    /// <summary>[S-890] This start is a safe one: the widgets are paused until the user starts them.</summary>
    public bool Safe { get; private set; }

    /// <summary>
    /// [S-20080] The surfaces up now, each with whether it has laid out (or has nothing to lay out). The start is good
    /// the first time none is still waiting. Asked again whenever one lays out, closes or is held.
    /// </summary>
    public void Surfaces(IEnumerable<bool> laidOut)
    {
        ArgumentNullException.ThrowIfNull(laidOut);

        if (!Safe && !_good && laidOut.All(done => done))
        {
            Good();
        }
    }

    /// <summary>
    /// [S-20081] The user started a paused widget and <paramref name="stillPaused"/> are left. True when that was the
    /// last one: safe mode is over, as if all had been started at once.
    /// </summary>
    public bool Started(int stillPaused)
    {
        if (!Safe || stillPaused > 0)
        {
            return false;
        }

        Safe = false;
        Good();
        return true;
    }

    private void Good()
    {
        _good = true;
        _guard.MarkStable();
    }
}
