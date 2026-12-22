using Themia.Core.Diagnostics;

namespace Themia.Core.Shell;

/// <summary>[S-20083] Why widgets stand still or are gone: every way Themia itself, or Windows over its head, stops them.</summary>
public enum PauseReason
{
    /// <summary>[S-920] The "Pause during full-screen apps" switch is on and a full-screen app has the screen.</summary>
    FullScreen,

    /// <summary>[S-890] Safe mode: the last starts never finished.</summary>
    SafeMode,

    /// <summary>[S-34] Windows cloaked a surface: it runs, but is not drawn.</summary>
    Cloaked,

    /// <summary>[S-844] A display is no longer reported, so its surface is closed.</summary>
    DisplayGone,

    /// <summary>[S-20088] A surface out of its place is left there: the same window undid every repair ([S-34d]).</summary>
    StoodDown,
}

/// <summary>
/// [S-20083] The record of what paused the widgets: one line when a reason begins and one when it ends, however often
/// it is reported in between. A warning, not information, because the installed build records nothing lower ([S-981])
/// and this is what an "it sometimes pauses" report needs. UI thread only.
/// </summary>
public sealed class PauseLog(Action<string> write)
{
    /// <summary>The log scope of every line.</summary>
    public const string Scope = "pause";

    private readonly HashSet<(PauseReason, string)> _held = [];

    /// <summary>The app's own, into the log.</summary>
    public static PauseLog Shared { get; } = new(line => Log.Warn(Scope, line));

    /// <summary>
    /// <paramref name="reason"/> holds the widgets from now. <paramref name="detail"/> is what was judged: never a
    /// window title, which can hold private text. <paramref name="subject"/> tells apart what it holds for (a surface, a display).
    /// </summary>
    public void Began(PauseReason reason, string detail, string subject = "")
    {
        if (_held.Add((reason, subject)))
        {
            write($"pause began: {reason}: {detail}");
        }
    }

    /// <summary><paramref name="reason"/> no longer holds them; nothing when it did not.</summary>
    public void Ended(PauseReason reason, string detail, string subject = "")
    {
        if (_held.Remove((reason, subject)))
        {
            write($"pause ended: {reason}: {detail}");
        }
    }
}
