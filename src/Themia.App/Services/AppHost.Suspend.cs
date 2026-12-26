using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-920..S-929] Game mode: while a full-screen game, video or presentation covers a display, that display's
/// widgets are paused — its surface hidden, every widget detached — and when it is gone they come back, rebuilt
/// from the state. With every display paused the shared ticker and the z-order controller rest too.
/// <para>
/// [S-23640] Each display by itself: widgets the user can still see beside a full-screen app go on running, and a
/// click on another display changes nothing under the app.
/// </para>
/// <para>
/// The point is resource conservation as much as getting out of the way: a desktop nobody can see
/// should cost nothing. Detaching is what guarantees that, because every widget already stops its
/// own timers, samplers and network feeds on detach; the shared services they used go idle with
/// their last subscriber. What is deliberately <b>not</b> paused: screen time ([S-459]; it is a
/// recorder, and the game is exactly the time it exists to count), the alarms ([S-4623], a service of their own) and
/// a timer the user has running ([S-23641]).
/// </para>
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The event source, alive only while the switch is on.</summary>
    private FullscreenWatch? _fullscreenWatch;

    /// <summary>[S-925] Windows' presentation settings, as last read.</summary>
    private bool _presenting;

    /// <summary>Every display is paused: the z-order controller rests.</summary>
    private bool _allPaused;

    /// <summary>A check is already queued, so the next event need not queue another.</summary>
    private bool _gameModeCheckQueued;

    /// <summary>Whether game mode holds a display's widgets right now — the General page's "Paused now".</summary>
    public bool Suspended => _windows.Exists(static w => w.IsSuspended);

    /// <summary>Raised on the UI thread when a display's widgets are paused or resumed.</summary>
    public event Action? SuspendedChanged;

    /// <summary>[S-921] Flip the game-mode switch. Applies at once: off while a game runs brings the widgets back.</summary>
    public void SetGameModeSuspend(bool enabled)
    {
        Mutate(state => state.Preferences.GameModeSuspend = enabled, relayout: false);
        SyncGameModeWatch();
    }

    private void StartGameMode()
    {
        // An import or a reset can change the switch too, and it arrives as a state change.
        StateChanged += OnGameModeState;

        // What no window event tells of: windows can have come and gone behind the lock screen or in sleep.
        _command.SessionUnlocked += RequestGameModeCheck;
        _command.Resumed += RequestGameModeCheck;
        SyncGameModeWatch();
    }

    private void OnGameModeState(StateChange change) => SyncGameModeWatch();

    private void StopGameMode()
    {
        StateChanged -= OnGameModeState;
        _command.SessionUnlocked -= RequestGameModeCheck;
        _command.Resumed -= RequestGameModeCheck;
        _fullscreenWatch?.Dispose();
        _fullscreenWatch = null;
    }

    /// <summary>
    /// [S-927] Install the watch when the switch is on and remove it when it is off, then decide
    /// straight away. Synchronous on purpose: at startup it runs before the first surface is built,
    /// so a launch under a running game holds its surfaces instead of flashing them.
    /// </summary>
    private void SyncGameModeWatch()
    {
        var wanted = State.Preferences.GameModeSuspend && !_disposed;
        if (wanted == (_fullscreenWatch is not null))
        {
            return;
        }

        if (wanted)
        {
            var watch = new FullscreenWatch();
            if (!watch.Start())
            {
                watch.Dispose();
                Log.Error(Scope, "game mode is on but cannot watch for full-screen apps; widgets stay up");
                return;
            }

            watch.Changed += RequestGameModeCheck;
            _fullscreenWatch = watch;
            Log.Info(Scope, "game mode on: the widgets of a display pause while a full-screen app covers it");
        }
        else
        {
            _fullscreenWatch?.Dispose();
            _fullscreenWatch = null;
            Log.Info(Scope, "game mode off");
        }

        CheckGameMode();
    }

    /// <summary>
    /// Something may have changed: check once, soon. Coalesced, not timed — one alt-tab produces a
    /// foreground event, z-order events and a shell notification, and the first queues a check at low priority behind
    /// the rest of the burst. Each check reads everything fresh, so a later event queues the next.
    /// </summary>
    private void RequestGameModeCheck()
    {
        if (_disposed || _fullscreenWatch is null || _gameModeCheckQueued)
        {
            return;
        }

        _gameModeCheckQueued = true;
        if (!_dispatcher.TryEnqueue(DispatcherQueuePriority.Low, RunQueuedGameModeCheck))
        {
            _gameModeCheckQueued = false;
            Log.Error(Scope, "could not queue a game-mode check; the widgets keep their state until the next change");
        }
    }

    private void RunQueuedGameModeCheck()
    {
        _gameModeCheckQueued = false;
        if (!_disposed)
        {
            CheckGameMode();
        }
    }

    /// <summary>[S-920] The one decision for every display, from one fresh read of the windows, and the one place it is applied.</summary>
    private void CheckGameMode()
    {
        var pauses = PausesNow(_windows);
        var pausing = new List<(DesktopWindow Window, Pause Pause)>();
        var resuming = new List<DesktopWindow>();
        for (var i = 0; i < pauses.Length; i++)
        {
            var window = _windows[i];
            if (pauses[i] is { } pause && (!window.IsSuspended || window.PauseSign != pause.Sign))
            {
                pausing.Add((window, pause));
            }
            else if (pauses[i] is null && window.IsSuspended)
            {
                resuming.Add(window);
            }
        }

        if (pausing.Count > 0)
        {
            // Edit mode on a hidden surface would hold a lease and a placement nobody can see.
            SetEditMode(false);
        }

        if (resuming.Count > 0 || pausing.Exists(static p => p.Pause.Sign != PauseSign.None))
        {
            // [S-929] Awake before the first widget attaches, [S-24261] or a sign takes its place on the desktop.
            WakeShared();
        }

        foreach (var (window, pause) in pausing)
        {
            Step(window, () => window.Suspend(pause.Why, pause.Sign), "pause");
        }

        var over = _fullscreenWatch is null ? "the switch is off" : "nothing full screen covers it any more";
        foreach (var window in resuming)
        {
            Step(window, () => window.Resume(over), "resume");
        }

        RestShared();
        if (pausing.Count == 0 && resuming.Count == 0)
        {
            return;
        }

        NoteSurfaces();
        if (pausing.Count > 0)
        {
            // [S-3411] The cards have let go: decoded pictures nobody shows are memory a game wants.
            _gallery.Trim();
        }

        if (resuming.Count > 0)
        {
            // [S-929] An exclusive full-screen game changes the display mode and back; a monitor may have been
            // plugged in or out meanwhile. The display pass is idempotent, so asking costs nothing.
            RequestDisplayPass();
        }

        try
        {
            SuspendedChanged?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a subscriber to the pause threw", ex);
        }
    }

    /// <summary>One display's pause.</summary>
    /// <param name="Why">For the log ([S-20083]), so never a title, a class or a program.</param>
    /// <param name="Sign">[S-24261] What the display says of it.</param>
    private readonly record struct Pause(string Why, PauseSign Sign);

    /// <summary>Why each of <paramref name="windows"/> is to be paused now, or null.</summary>
    private Pause?[] PausesNow(IReadOnlyList<DesktopWindow> windows)
    {
        var why = new Pause?[windows.Count];
        if (_fullscreenWatch is not { } watch)
        {
            _presenting = false;
            return why;
        }

        _presenting = GameMode.Presenting(UserNotification.Query(), _presenting);
#if DEBUG
        _presenting |= PresentingForCheck;
#endif
        var displays = windows.Select(static w => w.Monitor.Bounds)
            .Select(static b => DeviceRect.FromEdges(b.Left, b.Top, b.Right, b.Bottom)).ToArray();
        var seen = FullScreenApps.Read(displays);
        for (var i = 0; i < why.Length; i++)
        {
            var app = seen[i].App;
            if (GameMode.Paused(enabled: true, _presenting, covered: app != 0))
            {
                why[i] = new Pause(
                    app != 0 ? FullScreenApps.Describe(app) : "Windows' presentation settings are on",
                    GameMode.Sign(_presenting, covered: app != 0, app != 0 && DesktopZOrder.LetsThrough(app)));
            }
        }

        // The whole desktop's surfaces are asked for in every check but a new surface's ([S-928]), which the pass's own check follows.
        if (ReferenceEquals(windows, _windows))
        {
            watch.Follow(displays, seen);
        }

        return why;
    }

#if DEBUG
    /// <summary>Checks: Windows' presentation settings on, without touching the PC's.</summary>
    internal bool PresentingForCheck
    {
        get;
        set
        {
            field = value;
            RequestGameModeCheck();
        }
    }
#endif

    /// <summary>[S-929] The shared parts run again before a surface comes back.</summary>
    private void WakeShared()
    {
        if (_allPaused)
        {
            _allPaused = false;
            DesktopZOrder.Start(_dispatcher);
        }

        Ticker.SetPaused(_away && !_windows.Exists(static w => w.KeepsTime));
    }

    /// <summary>
    /// [S-928] With no surface in sight the shared parts rest: the z-order controller, whose hooks wake it on every z-order
    /// change on the desktop, a game's included (it catches up on its next start), and the ticker, unless a timer runs on ([S-23641]).
    /// </summary>
    private void RestShared()
    {
        var all = _windows.Count > 0 && _windows.TrueForAll(static w => w.IsSuspended);
        if (!all)
        {
            WakeShared();
            return;
        }

        // [S-24261] A sign on the desktop is kept in its place there, as the widgets are.
        if (!_allPaused && !_windows.Exists(static w => w.PauseSign != PauseSign.None))
        {
            _allPaused = true;
            DesktopZOrder.Stop();
        }

        SyncTicker();
    }

    /// <summary>
    /// [S-20082] One surface that throws must not keep the others from following: a resume cut short left them hidden for
    /// good, whatever the switch said.
    /// </summary>
    private static void Step(DesktopWindow window, Action step, string what)
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"could not {what} the surface for {window.Monitor.GdiName}", ex);
        }
    }

    /// <summary>
    /// [S-928] A surface the display pass has just built: shown, unless a full-screen app covers its display —
    /// then it starts paused, so a start or a monitor connected under a game never flashes the widgets.
    /// </summary>
    private void ShowOrHold(DesktopWindow window)
    {
        if (PausesNow([window])[0] is { } pause)
        {
            window.Suspend(pause.Why, pause.Sign);
        }
        else
        {
            window.ShowSurface();
        }
    }
}
