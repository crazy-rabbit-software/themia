namespace Themia.Core.Shell;

/// <summary>The window-manager events the z-order controller listens to ([S-34a]).</summary>
public enum ShellEvent
{
    /// <summary><c>EVENT_SYSTEM_FOREGROUND</c>: another window took the foreground.</summary>
    Foreground = 0,

    /// <summary><c>EVENT_SYSTEM_MINIMIZESTART</c> / <c>MINIMIZEEND</c>: a window was minimised or restored.</summary>
    Minimize = 1,

    /// <summary><c>EVENT_OBJECT_REORDER</c>: a window's children changed z-order.</summary>
    Reorder = 2,

    /// <summary><c>EVENT_OBJECT_SHOW</c>: an object was shown.</summary>
    Show = 3,

    /// <summary><c>EVENT_OBJECT_CLOAKED</c> / <c>UNCLOAKED</c>: DWM stopped or started compositing a window.</summary>
    Cloak = 4,

    /// <summary><c>EVENT_OBJECT_LOCATIONCHANGE</c>: a window moved or changed size; heard only of a full-screen app a repair waits for ([S-20086]).</summary>
    Moved = 5,
}

/// <summary>Which window an event names.</summary>
public enum EventSource
{
    /// <summary>The desktop window itself (<c>GetDesktopWindow</c>), the parent of every top-level window.</summary>
    DesktopWindow = 0,

    /// <summary>A top-level window.</summary>
    TopLevelWindow = 1,

    /// <summary>A child window, or no window at all.</summary>
    Other = 2,
}

/// <summary>What one event asks of the controller.</summary>
public enum ZTrigger
{
    /// <summary>Says nothing about where the surfaces belong.</summary>
    Ignore = 0,

    /// <summary>Queue a check.</summary>
    Check = 1,

    /// <summary>
    /// Queue a check and give the repairs a fresh allowance ([S-34d]): the user did something, so a
    /// repair after it is a new answer, not another round of a fight.
    /// </summary>
    CheckAfresh = 2,
}

/// <summary>
/// [S-34a] Which window-manager events queue a z-order check. Pure, so the filter that decides what
/// wakes the controller is tested without a window manager.
/// </summary>
public static class ZOrderEvents
{
    /// <param name="kind">The event.</param>
    /// <param name="wholeWindow">
    /// Whether it is about the window itself (<c>OBJID_WINDOW</c>, <c>CHILDID_SELF</c>) rather than a
    /// part of one: a caret, a cursor, a list item.
    /// </param>
    /// <param name="source">Which window the event names.</param>
    public static ZTrigger Classify(ShellEvent kind, bool wholeWindow, EventSource source) => kind switch
    {
        // Always a top-level window, and always the user's own doing: the one event that refills.
        ShellEvent.Foreground => ZTrigger.CheckAfresh,

        // A top-level window's z-order change is announced by its parent, the desktop window. The
        // same event from a list view or a toolbar reordering its items says nothing about windows.
        ShellEvent.Reorder => source == EventSource.DesktopWindow ? ZTrigger.Check : ZTrigger.Ignore,

        // A window going away, coming back or appearing changes whether anything is on screen
        // ([S-33a], [S-33e]); a child window, a caret or a cursor doing it does not.
        ShellEvent.Minimize or ShellEvent.Show or ShellEvent.Cloak or ShellEvent.Moved
            => wholeWindow && source == EventSource.TopLevelWindow ? ZTrigger.Check : ZTrigger.Ignore,

        _ => ZTrigger.Ignore,
    };
}

/// <summary>Whether a repair may write.</summary>
public enum RepairGrant
{
    /// <summary>Write.</summary>
    Granted = 0,

    /// <summary>The allowance is spent: do not write, and say so once.</summary>
    Refused = 1,

    /// <summary>Still spent, already said: do not write.</summary>
    RefusedAgain = 2,
}

/// <summary>
/// [S-34d] [S-20085] A bound on the z-order repairs of one surface against one window, between two user actions.
/// <para>
/// A repair is a write that the controller then hears back as a window-manager event, and another
/// program that also insists on a place (a second desktop-widget app anchoring to the desktop, the
/// shell re-raising its own layer) answers each of our writes with one of its own. Each side is
/// right by its own rule, so nothing would ever end the exchange: the controller would burn a core
/// one event at a time. Counting the writes ends it without a clock.
/// </para>
/// <para>
/// Counted per surface and per window it is put right against: only the same window in the way again is a repair
/// undone. One count for everything called sixteen unrelated repairs, each of which held, a fight, and one display's
/// fight took the repairs of the other's. Given back on the next foreground change, display change, unlock or resume.
/// </para>
/// </summary>
public sealed class ZOrderRepairs
{
    /// <summary>Repairs of one surface against one window allowed between two user actions.</summary>
    public const int Allowance = 16;

    private readonly Dictionary<(nint Surface, nint Against), (int Spent, long Since)> _spent = [];

    /// <summary>A user action: every allowance is whole again.</summary>
    public void Refill() => _spent.Clear();

    /// <summary>Ask to write one repair of <paramref name="surface"/>, out of its place because of <paramref name="against"/> (0 for no window).</summary>
    /// <param name="now">Milliseconds since the PC started: only for <paramref name="took"/>, nothing is decided by it.</param>
    /// <param name="took">When refused, how long the spent repairs took.</param>
    public RepairGrant TrySpend(nint surface, nint against, long now, out TimeSpan took)
    {
        var key = (surface, against);
        var (spent, since) = _spent.GetValueOrDefault(key, (0, now));
        took = TimeSpan.FromMilliseconds(now - since);
        if (spent > Allowance)
        {
            return RepairGrant.RefusedAgain;
        }

        _spent[key] = (spent + 1, since);
        return spent < Allowance ? RepairGrant.Granted : RepairGrant.Refused;
    }
}

/// <summary>
/// [S-20087] One try to uncloak per cloak and user action. Clearing <c>DWMWA_CLOAK</c> takes back a cloak of the app's own; one the shell
/// put on stays until the shell lifts it, so asking again at every event could only spend the repairs.
/// </summary>
public sealed class UncloakTries
{
    private readonly HashSet<nint> _tried = [];

    /// <summary>A user action: a cloak still there is tried again (one left behind by a game that has just gone, [S-34]).</summary>
    public void Refill() => _tried.Clear();

    /// <summary>Whether to try now, from <paramref name="surface"/>'s cloak state as just read.</summary>
    public bool Try(nint surface, bool cloaked)
    {
        if (cloaked)
        {
            return _tried.Add(surface);
        }

        _tried.Remove(surface);
        return false;
    }
}
