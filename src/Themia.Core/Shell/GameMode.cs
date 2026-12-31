using Themia.Core.Geometry;

namespace Themia.Core.Shell;

/// <summary>
/// What Windows says about the user's attention: its <c>QUERY_USER_NOTIFICATION_STATE</c>, asked for its
/// presentation settings alone ([S-925]). The numbers are the Win32 values, so the
/// interop layer casts straight into this.
/// </summary>
public enum UserNotificationState
{
    /// <summary>The question could not be asked, or Windows answered with a value this app does not know.</summary>
    Unknown = 0,

    /// <summary>A screen saver is running, the machine is locked, or a remote session is not active.</summary>
    NotPresent = 1,

    /// <summary>A full-screen application has the foreground (borderless-fullscreen video, a kiosk app, a borderless game).</summary>
    Busy = 2,

    /// <summary>An exclusive full-screen Direct3D application is running.</summary>
    RunningD3DFullScreen = 3,

    /// <summary>Windows' presentation settings are on ("I am currently giving a presentation").</summary>
    PresentationMode = 4,

    /// <summary>Nothing is in the way.</summary>
    AcceptsNotifications = 5,

    /// <summary>The first hour after a new user's first sign-in.</summary>
    QuietTime = 6,

    /// <summary>A Store app is running full-screen (a Windows 8 notion; not a game signal).</summary>
    App = 7,
}

/// <summary>[S-23640] One top-level window on screen, as game mode judges it.</summary>
/// <param name="Rect">Where it is, in physical pixels.</param>
public readonly record struct ScreenWindow(DeviceRect Rect)
{
    /// <summary>Minimised, hidden, or cloaked (another virtual desktop's window, a suspended Store app): nobody sees it.</summary>
    public bool Hidden { get; init; }

    /// <summary>A window of this process: a surface (edit mode's spans its display), its flyouts, an editor.</summary>
    public bool Own { get; init; }

    /// <summary>The shell's own: Start, Search, Task View, Alt+Tab, the taskbar, the lock screen.</summary>
    public bool Shell { get; init; }

    /// <summary>The desktop itself (<c>Progman</c>, a <c>WorkerW</c>): raised over the apps by Show Desktop.</summary>
    public bool DesktopLayer { get; init; }

    /// <summary>A click-through, tool or never-active window: an overlay drawn over a display (a recorder's, a game bar's), no app.</summary>
    public bool Overlay { get; init; }

    /// <summary>Maximised with a title bar: it covers a display only where no taskbar holds a strip there, and is no full-screen app.</summary>
    public bool MaximizedWithCaption { get; init; }

    /// <summary>[S-24871] A screenshot tool's: it lies over the display to have a part of it picked.</summary>
    public bool Capture { get; init; }

    /// <summary>Whether it is an app's window the user sees.</summary>
    public bool IsApp => !Hidden && !Own && !Shell && !DesktopLayer && !Overlay && !Capture;
}

/// <summary>[S-24261] What a paused display says of itself, where the user can see it.</summary>
public enum PauseSign
{
    /// <summary>Nothing: the full-screen app covers the display, and nobody would see it.</summary>
    None = 0,

    /// <summary>One sees through the full-screen app (a drawing tool, an overlay) onto a desktop without its widgets.</summary>
    FullScreen,

    /// <summary>[S-925] Windows' presentation settings pause a display nothing covers.</summary>
    Presenting,
}

/// <summary>
/// [S-920] Game mode's decision, for one display: are its widgets paused right now?
/// <para>
/// [S-23640] Judged from the windows themselves, display by display: a full-screen app covers this display, so nobody
/// can see its widgets. It was the shell's one answer about the window in front (<c>QUNS_BUSY</c>), for every display
/// at once: a video on one display took the widgets off the other, and a click on the other display brought all of
/// them back under the video. Pure, kept out of the Win32 that reads the windows, so every rule can be tested.
/// </para>
/// </summary>
public static class GameMode
{
    /// <param name="enabled">The user's "Pause during full-screen apps" switch. [S-921] Off means off, at once.</param>
    /// <param name="presenting">[S-925] Windows' presentation settings are on: a promise about every display.</param>
    /// <param name="covered">A full-screen app covers this display (<see cref="AppOver"/>).</param>
    public static bool Paused(bool enabled, bool presenting, bool covered) => enabled && (presenting || covered);

    /// <summary>[S-24261] The sign of a paused display: only where its desktop is in sight, so never behind an app that hides it.</summary>
    /// <param name="seeThrough">What lies under the app that covers it shows through.</param>
    public static PauseSign Sign(bool presenting, bool covered, bool seeThrough)
        => covered ? (seeThrough ? PauseSign.FullScreen : PauseSign.None) : presenting ? PauseSign.Presenting : PauseSign.None;

    /// <summary>
    /// The full-screen app over <paramref name="display"/>, by its position in <paramref name="topDown"/>, or -1. It need
    /// not be in front: a video on this display goes on covering it while the user works on another, and a window over the
    /// video does not bring the widgets into sight ([S-924]). [S-926] The desktop raised over it (Show Desktop) does.
    /// </summary>
    /// <param name="topDown">The windows, the top one first.</param>
    public static int AppOver(DeviceRect display, ReadOnlySpan<ScreenWindow> topDown)
    {
        for (var i = 0; i < topDown.Length; i++)
        {
            var window = topDown[i];
            if (IsDesktopOver(window, display))
            {
                return -1;
            }

            if (window.IsApp && !window.MaximizedWithCaption && ZOrderPolicy.Covers(window.Rect, display))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// [S-23642] The topmost app window on <paramref name="display"/>, or -1: the one that could become full screen where it
    /// stands without coming to the front, so it is listened to beside the window in front. The desktop raised over it is that
    /// window ([S-926]): it going away again is what brings a full-screen app back.
    /// </summary>
    public static int FrontApp(DeviceRect display, ReadOnlySpan<ScreenWindow> topDown)
    {
        for (var i = 0; i < topDown.Length; i++)
        {
            if (IsDesktopOver(topDown[i], display))
            {
                return i;
            }

            var rect = topDown[i].Rect;
            if (topDown[i].IsApp && rect.X < display.Right && rect.Right > display.X && rect.Y < display.Bottom && rect.Bottom > display.Y)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>[S-24871] The programs that take screenshots: Windows' own (the second is Windows 10's) and the common ones.</summary>
    private static readonly string[] CapturePrograms =
        ["SnippingTool.exe", "ScreenClippingHost.exe", "ScreenSketch.exe", "ShareX.exe", "Greenshot.exe", "Lightshot.exe", "flameshot.exe", "picpick.exe", "PixPin.exe", "Snagit32.exe", "SnagitCapture.exe"];

    /// <summary>
    /// [S-24871] Whether a program takes screenshots, by its file's name. Its picker covers the display for a moment as a game
    /// does, and the widgets went off the very desktop being photographed (issue 120).
    /// </summary>
    public static bool IsCaptureProgram(string? path)
        => path is not null && CapturePrograms.Contains(path[(path.LastIndexOf('\\') + 1)..], StringComparer.OrdinalIgnoreCase);

    private static bool IsDesktopOver(ScreenWindow window, DeviceRect display)
        => window.DesktopLayer && !window.Hidden && ZOrderPolicy.Covers(window.Rect, display);

    /// <summary>
    /// [S-925] Whether presentation settings are on, from the shell's fresh answer. The lock screen and a screen saver
    /// (<see cref="UserNotificationState.NotPresent"/>) hide the answer, so what held before holds; [S-923] an unread or
    /// unknown one is no.
    /// </summary>
    public static bool Presenting(UserNotificationState state, bool before) => state switch
    {
        UserNotificationState.PresentationMode => true,
        UserNotificationState.NotPresent => before,
        _ => false,
    };

    /// <summary>
    /// Map a raw <c>QUERY_USER_NOTIFICATION_STATE</c> into the closed set, so a value a future Windows
    /// adds reads as <see cref="UserNotificationState.Unknown"/> (fail open, [S-923]) rather than as
    /// whatever enum member happens to share its number.
    /// </summary>
    public static UserNotificationState FromRaw(int raw)
        => raw is >= 1 and <= 7 ? (UserNotificationState)raw : UserNotificationState.Unknown;
}
