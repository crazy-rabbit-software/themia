using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// Keeps the widget surfaces where they belong: on the desktop, under every application, and
/// <b>visible</b> — including while Windows is showing the desktop.
/// <para>
/// Three separate mechanisms are needed, because the shell has three separate ways of getting a
/// window out of the way, and only one of them is z-order.
/// </para>
/// <para>
/// <b>Z-order.</b> A surface has to sit at the bottom, and it does not stay there by itself: edit
/// mode drops <c>WS_EX_NOACTIVATE</c> so the surface can take keyboard focus for the shortcuts, and
/// an activatable window is raised the moment it is clicked. So every window procedure is subclassed
/// and each <c>WM_WINDOWPOSCHANGING</c> is rewritten back to the anchor.
/// </para>
/// <para>
/// <b>Show Desktop.</b> Win+D raises the desktop window <i>past</i> normal z-order, above everything
/// pinned below it, so the widgets vanish at the one moment the user asked to see their desktop.
/// While the desktop is genuinely fronted the surfaces are lifted to just above that desktop window
/// and under everything else ([S-33f]): a dock, an appbar and every always-on-top window are still on
/// screen then, and stay above the widgets. <see cref="ZOrderPolicy"/> owns that decision.
/// </para>
/// <para>
/// <b>Cloaking.</b> Show Desktop on some builds and a fullscreen exclusive application hide windows by
/// asking DWM to <i>cloak</i> them, which goes through neither <c>SC_MINIMIZE</c> nor
/// <c>WM_SHOWWINDOW</c>, so a window procedure never sees it. A cloaked window is still visible to
/// <c>IsWindowVisible</c>, still not iconic, still at whatever z-order you last put it at — and simply
/// never composited. It is undone by clearing <c>DWMWA_CLOAK</c> on every check.
/// </para>
/// <para>
/// <b>Event-driven, no timer</b> ([S-34a]). Everything a check decides from changes only through a
/// window-manager operation that announces itself when it is done: the foreground, a window minimised
/// or restored, shown or cloaked, and any change to the top-level z-order (the desktop window's
/// <c>EVENT_OBJECT_REORDER</c>, which is also how a desktop raised past the lifted widgets is heard).
/// Out-of-context WinEvents are queued to this thread and arrive in order; each one only queues one
/// coalesced check, and the check reads everything fresh, so a burst costs one check and an event that
/// lands mid-transition is followed by the one that ends it. The host adds what is not a WinEvent:
/// a display change, an Explorer restart, an unlock and a resume (<see cref="Refresh"/>).
/// </para>
/// </summary>
internal static unsafe class DesktopZOrder
{
    private const string Scope = "z-order";
    private const uint WmWindowPosChanging = 0x0046;

    /// <summary>
    /// How far a z-order walk goes before giving up. The z-order can change under a walk, and a walk
    /// that follows a window being moved can revisit the same windows; a real stack is a few hundred.
    /// </summary>
    private const int WalkLimit = 4096;

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos
    {
        public nint Hwnd;
        public nint HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    private static readonly Lock Gate = new();
    private static readonly Dictionary<nint, nint> OriginalProcs = [];

    /// <summary>[S-34d] The bound on repairs between two user actions. UI thread only.</summary>
    private static readonly ZOrderRepairs Repairs = new();

    /// <summary>Reused by the z-order walks, which only ever run on the UI thread.</summary>
    private static readonly List<StackWindow> Walk = [];

    /// <summary>The windows of the last <see cref="ReadLift"/>, top first, beside <see cref="Walk"/>.</summary>
    private static readonly List<nint> WalkHandles = [];

    /// <summary>
    /// [S-33g] The controller is placing a lifted surface right now: the one z-order move its window
    /// procedure lets through while lifted. UI thread only; <c>WM_WINDOWPOSCHANGING</c> arrives inside
    /// the <c>SetWindowPos</c> that causes it.
    /// </summary>
    private static bool _placing;

    private static DispatcherQueue? _dispatcher;
    private static nint _foregroundHook;
    private static nint _minimizeHook;
    private static nint _reorderHook;
    private static nint _cloakHook;

    /// <summary>
    /// [S-34a] Installed only while the widgets are lifted: a window shown without taking the
    /// foreground is the one way an application comes back on screen that no other hook hears, and
    /// outside the lift nothing depends on it. <c>EVENT_OBJECT_SHOW</c> fires for carets and cursors
    /// too, so it is not worth hearing the rest of the time.
    /// </summary>
    private static nint _showHook;

    /// <summary>Between <see cref="Start"/> and <see cref="Stop"/>: game mode stops the controller with the surfaces it hides ([S-928]).</summary>
    private static bool _started;

    /// <summary>Whether the surfaces are held just above the elevated desktop layer ([S-33f]). UI thread only, like every caller.</summary>
    private static bool _pinnedTopmost;

    /// <summary>A check is already queued, so the next event need not queue another.</summary>
    private static bool _checkQueued;

    /// <summary>[S-15872] This process is a render or a check: it takes no part in the desktop's z-order (<see cref="StandAside"/>).</summary>
    private static bool _aside;

    /// <summary>
    /// [S-15872] For a process that runs a render or a check instead of the app, called once before
    /// it builds anything: its surfaces are parked off every display, so they have no place on the
    /// desktop to keep. From here <see cref="Start"/> installs no hook, <see cref="Track"/> subclasses
    /// and anchors nothing and no check runs. A check that built the real host used to run the whole
    /// controller beside the user's running copy: both anchored their surfaces just above the desktop
    /// window, each saw the other's as "a window under a surface", and they re-anchored against each
    /// other until both ran out of repairs ([S-34d]'s warning in the user's log at every check run);
    /// during Show Desktop both lifted, for the same place.
    /// </summary>
    public static void StandAside() => _aside = true;

    /// <summary>
    /// Start watching the shell. Idempotent. The hooks are installed out-of-context so their
    /// callbacks arrive on this thread's message queue rather than inside another process.
    /// </summary>
    public static void Start(DispatcherQueue dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (_aside)
        {
            return;
        }

        _dispatcher = dispatcher;
        _started = true;

        // Own windows are skipped where our own writes would only echo back: our SetWindowPos calls
        // reorder the stack, and the surfaces never minimise, show or take the foreground from Windows.
        Hook(ref _foregroundHook, Win32.EventSystemForeground, Win32.EventSystemForeground, skipOwnProcess: true, "foreground changes");
        Hook(ref _minimizeHook, Win32.EventSystemMinimizeStart, Win32.EventSystemMinimizeEnd, skipOwnProcess: true, "windows being minimised");
        Hook(ref _reorderHook, Win32.EventObjectReorder, Win32.EventObjectReorder, skipOwnProcess: true, "z-order changes");

        // Not skipping our own process: a cloak of our own surface is exactly the event that matters,
        // and which process Windows charges it to is not documented.
        Hook(ref _cloakHook, Win32.EventObjectCloaked, Win32.EventObjectUncloaked, skipOwnProcess: false, "cloaking");

        if (_pinnedTopmost)
        {
            Hook(ref _showHook, Win32.EventObjectShow, Win32.EventObjectShow, skipOwnProcess: true, "windows being shown");
        }

        // Whatever changed while the hooks were out is caught up on here.
        Refresh();
    }

    public static void Stop()
    {
        _started = false;
        Unhook(ref _foregroundHook);
        Unhook(ref _minimizeHook);
        Unhook(ref _reorderHook);
        Unhook(ref _cloakHook);
        Unhook(ref _showHook);
    }

    /// <summary>Start managing a surface. Idempotent.</summary>
    public static void Track(nint hwnd)
    {
        if (_aside || hwnd == 0 || !Win32.IsWindow(hwnd))
        {
            return;
        }

        lock (Gate)
        {
            if (OriginalProcs.ContainsKey(hwnd))
            {
                return;
            }

            var replacement = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&SubclassProc;
            var original = Win32.SetWindowLongPtr(hwnd, Win32.GwlpWndProc, replacement);

            if (original == 0)
            {
                Log.Warn(Scope, $"could not subclass a widget surface (win32 {Marshal.GetLastWin32Error()}); it may float above other windows");
                return;
            }

            OriginalProcs[hwnd] = original;
        }

        PublishOwnWindows();
        Anchor(hwnd);
    }

    /// <summary>Stop managing a surface and restore its original window procedure.</summary>
    public static void Forget(nint hwnd)
    {
        lock (Gate)
        {
            if (!OriginalProcs.Remove(hwnd, out var original))
            {
                return;
            }

            if (Win32.IsWindow(hwnd))
            {
                Win32.SetWindowLongPtr(hwnd, Win32.GwlpWndProc, original);
            }
        }

        PauseLog.Shared.Ended(PauseReason.Cloaked, $"surface 0x{hwnd:X} is no longer shown", $"0x{hwnd:X}");
        PublishOwnWindows();
    }

    /// <summary>
    /// [S-34a] Something outside the WinEvents may have moved the ground: a display change, an
    /// Explorer restart (<c>TaskbarCreated</c>), the session unlocked, the PC resumed. Queues one
    /// check with a fresh repair allowance.
    /// </summary>
    public static void Refresh()
    {
        Repairs.Refill();
        QueueCheck();
    }

    /// <summary>
    /// Decide what the surfaces' z-order should be from the shell's current state, and make it so,
    /// now. For the host's own changes (a surface shown, its activation style changed); safe to call
    /// as often as you like, every path in and out of the pinned state goes through here.
    /// </summary>
    public static void Reconcile()
    {
        if (_aside)
        {
            return;
        }

        Repairs.Refill();
        Check();
    }

    private static void QueueCheck()
    {
        if (!_started || _checkQueued || _dispatcher is not { } dispatcher)
        {
            return;
        }

        _checkQueued = true;
        if (!dispatcher.TryEnqueue(DispatcherQueuePriority.Normal, RunQueuedCheck))
        {
            _checkQueued = false;
            Log.Error(Scope, "could not queue a z-order check; the widgets keep their place until the next change");
        }
    }

    private static void RunQueuedCheck()
    {
        _checkQueued = false;

        // Queued before a Stop: a suspended desktop has nothing to look after ([S-928]).
        if (_started)
        {
            Check();
        }
    }

    private static void Check()
    {
        try
        {
            // The cloak invariant is unconditional: a cloaked surface is invisible whatever its
            // z-order, and nothing else in this app would ever notice.
            Uncloak();

            var pinned = _pinnedTopmost;

            // Cheap probe before the expensive one. A shell surface owning the foreground settles the
            // decision on its own and implies the desktop does not own it, so short-circuiting here
            // cannot change the outcome — it just keeps the two window sweeps from running for as
            // long as the Start menu stays open.
            var shellSurface = pinned && ShellSignals.ShellSurfaceIsForeground();
            var ownSurface = pinned && !shellSurface && ShellSignals.OwnSurfaceIsForeground();
            var showDesktop = !shellSurface && !ownSurface && ShellSignals.ShowDesktopIsActive();

            // [S-33e] A hold is only right while the user's windows are still away. One sweep, and
            // only while a hold is on the table (pinned, with a shell or own surface in front).
            var applicationOnScreen = (shellSurface || ownSurface) && ShellSignals.AnyOrdinaryAppVisible();

            // [S-15870] The lift lasts while the desktop window is raised, whoever has the foreground.
            var desktopRaised = !showDesktop && ShellSignals.DesktopIsRaised();

            Apply(ZOrderPolicy.Decide(showDesktop, pinned, shellSurface, ownSurface, applicationOnScreen, desktopRaised));
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "reconciling the desktop z-order threw", ex);
        }
    }

    private static void Apply(ZAction action)
    {
        switch (action)
        {
            case ZAction.PinTopmost:
                if (SetPinned(true))
                {
                    // The lift itself: every surface just above the desktop layer ([S-33f]).
                    ForEachSurface(PlaceLifted);
                }
                else
                {
                    // [S-34b] Already lifted: only a surface that is out of its place again.
                    ForEachSurface(KeepPinned);
                }

                break;

            case ZAction.DropToAnchor:
                SetPinned(false);
                ForEachSurface(Anchor);
                break;

            case ZAction.SelfHeal:
                ForEachSurface(KeepAnchored);
                break;

            case ZAction.HoldTopmost:
                // Deliberately nothing: the place the lift gave the surfaces is what keeps the
                // widgets above the still-elevated desktop layer, and Start is above them in it.
                break;

            default:
                break;
        }
    }

    /// <summary>Set the lift; true when it changed. The show hook lives exactly as long as the lift.</summary>
    private static bool SetPinned(bool pinned)
    {
        if (_pinnedTopmost == pinned)
        {
            return false;
        }

        _pinnedTopmost = pinned;

        if (pinned)
        {
            if (_started)
            {
                // A stopped controller installs it on Start instead.
                Hook(ref _showHook, Win32.EventObjectShow, Win32.EventObjectShow, skipOwnProcess: true, "windows being shown");
            }
        }
        else
        {
            Unhook(ref _showHook);
        }

        Log.Debug(Scope, pinned ? "desktop shown: lifting the widgets" : "desktop dismissed: returning the widgets to the desktop layer");
        return true;
    }

    /// <summary>[S-34c] Re-anchor a surface only when something on screen has ended up below it.</summary>
    private static void KeepAnchored(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd) || ZOrderPolicy.AnchorHolds(IsTopmost(hwnd), Stack(hwnd, Win32.GwHwndNext, StackWindow.Other)))
        {
            return;
        }

        if (MayRepair())
        {
            Log.Debug(Scope, "a window ended up below a widget surface; putting the surface back on the desktop layer");
            Anchor(hwnd);
        }
    }

    /// <summary>[S-34b] Re-place a lifted surface only when it is out of its place: the desktop layer above it, or another program's window under it.</summary>
    private static void KeepPinned(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd) || ReadLift(hwnd).Move == LiftMove.Stay)
        {
            return;
        }

        if (MayRepair())
        {
            Log.Debug(Scope, "a lifted widget surface is out of its place above the desktop layer; placing it again");
            PlaceLifted(hwnd);
        }
    }

    /// <summary>
    /// [S-33f] Put a lifted surface where it belongs: directly above the desktop layer, under every
    /// other window (<see cref="ZOrderPolicy.Lift"/>). Never "the top": a dock, an appbar or another
    /// program's always-on-top window is above the desktop too, and stays above the widgets.
    /// <para>
    /// Two rungs. Going straight under the window above the desktop layer puts the surface in that
    /// window's band without it ever being above anything else. Where that did not take ([S-33d]: the
    /// topmost bit is not always granted), the surface is forced into the topmost band the old way
    /// and then brought down to its place.
    /// </para>
    /// </summary>
    private static void PlaceLifted(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd) || !Put(hwnd, ReadLift(hwnd)))
        {
            return;
        }

        if (ReadLift(hwnd).Move == LiftMove.Stay)
        {
            return;
        }

        Log.Debug(Scope, "placing a lifted surface above the desktop layer did not take; forcing it into the topmost band first");
        Placing(hwnd, PinToTopOfTopmost);
        Put(hwnd, ReadLift(hwnd));

        if (ReadLift(hwnd).Move != LiftMove.Stay)
        {
            Log.Warn(Scope, "a lifted widget surface could not be put just above the desktop layer; it may cover a dock until Show Desktop ends");
        }
    }

    /// <summary>Carry out one <see cref="LiftPlace"/> read by <see cref="ReadLift"/> just before; false when there was nothing to do.</summary>
    private static bool Put(nint hwnd, LiftPlace place)
    {
        switch (place.Move)
        {
            case LiftMove.Top:
                Placing(hwnd, PinToTopOfTopmost);
                return true;

            case LiftMove.Under when place.After < WalkHandles.Count:
                var after = WalkHandles[place.After];
                Placing(hwnd, surface =>
                {
                    if (!Win32.SetWindowPos(surface, after, 0, 0, 0, 0, Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate | Win32.SwpNoOwnerZOrder))
                    {
                        Log.Debug(Scope, $"SetWindowPos under the window above the desktop layer failed (win32 {Marshal.GetLastWin32Error()})");
                    }
                });
                return true;

            default:
                return false;
        }
    }

    /// <summary>[S-33g] Run one of the controller's own placements: the only z-order move a lifted surface accepts.</summary>
    private static void Placing(nint hwnd, Action<nint> placement)
    {
        _placing = true;
        try
        {
            placement(hwnd);
        }
        finally
        {
            _placing = false;
        }
    }

    /// <summary>
    /// The whole top-level z-order, top first, as <see cref="ZOrderPolicy.Lift"/> sees it, and what it
    /// says of <paramref name="hwnd"/>. Leaves the windows in <see cref="WalkHandles"/>.
    /// </summary>
    private static LiftPlace ReadLift(nint hwnd)
    {
        Walk.Clear();
        WalkHandles.Clear();
        var self = -1;
        var next = Win32.GetWindow(hwnd, Win32.GwHwndFirst);

        for (var hops = 0; next != 0 && hops < WalkLimit; hops++)
        {
            if (next == hwnd)
            {
                self = Walk.Count;
            }

            Walk.Add(Describe(next));
            WalkHandles.Add(next);
            next = Win32.GetWindow(next, Win32.GwHwndNext);
        }

        // The z-order moved under the walk and the surface was missed: the event of that move asks again.
        return self < 0 ? new LiftPlace(LiftMove.Stay, -1) : ZOrderPolicy.Lift(CollectionsMarshal.AsSpan(Walk), self);
    }

    /// <summary>
    /// [S-34f] Whether the surface <paramref name="hwnd"/> may take the foreground: no full-screen app
    /// covers <paramref name="display"/> from above it (<see cref="ZOrderPolicy.MayTakeForeground"/>).
    /// Walks up from the surface; the windows are read as they are now.
    /// </summary>
    public static bool MayTakeForeground(nint hwnd, Win32.Rect display)
    {
        if (!Win32.IsWindow(hwnd))
        {
            return false;
        }

        var above = new List<AboveWindow>();
        var next = Win32.GetWindow(hwnd, Win32.GwHwndPrev);
        for (var hops = 0; next != 0 && hops < WalkLimit; hops++)
        {
            if (Win32.GetWindowRect(next, out var rect))
            {
                bool own;
                lock (Gate)
                {
                    own = OriginalProcs.ContainsKey(next);
                }

                var style = (uint)Win32.GetWindowLongPtr(next, Win32.GwlStyle);
                var ex = (uint)Win32.GetWindowLongPtr(next, Win32.GwlExStyle);
                above.Add(new AboveWindow(
                    DeviceRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom),
                    OnScreen: Win32.IsWindowVisible(next) && !Win32.IsIconic(next) && !ShellSignals.IsCloaked(next)
                        && (ex & Win32.WsExTransparent) == 0,
                    Own: own || (Win32.GetWindowThreadProcessId(next, out var process) != 0 && process == (uint)Environment.ProcessId),
                    MaximizedWithCaption: Win32.IsZoomed(next) && (style & Win32.WsCaption) == Win32.WsCaption));
            }

            next = Win32.GetWindow(next, Win32.GwHwndPrev);
        }

        var allowed = ZOrderPolicy.MayTakeForeground(DeviceRect.FromEdges(display.Left, display.Top, display.Right, display.Bottom), CollectionsMarshal.AsSpan(above));
        if (!allowed)
        {
            Log.Debug(Scope, "a full-screen app covers this display: the surface leaves it the foreground");
        }

        return allowed;
    }

    /// <summary>[S-34d] One repair from the allowance; the first refusal is logged.</summary>
    private static bool MayRepair()
    {
        switch (Repairs.TrySpend())
        {
            case RepairGrant.Granted:
                return true;

            case RepairGrant.Refused:
                Log.Warn(Scope, $"{ZOrderRepairs.Allowance} z-order repairs since the last user action were all undone; " +
                    "another program may be fighting for the same place, so standing down until the next foreground change");
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// The windows on one side of a surface, nearest first, as the stack rules see them: below it down
    /// to the desktop window (or the bottom), or above it up to the top. Stops at the first window of
    /// <paramref name="decisive"/>, which settles the answer on its own.
    /// </summary>
    private static ReadOnlySpan<StackWindow> Stack(nint hwnd, uint direction, StackWindow decisive)
    {
        Walk.Clear();
        var desktop = ShellSignals.DesktopWindow();
        var next = Win32.GetWindow(hwnd, direction);

        for (var hops = 0; next != 0 && hops < WalkLimit; hops++)
        {
            if (direction == Win32.GwHwndNext && next == desktop)
            {
                break;
            }

            var window = Describe(next);
            Walk.Add(window);
            if (window == decisive)
            {
                break;
            }

            next = Win32.GetWindow(next, direction);
        }

        return CollectionsMarshal.AsSpan(Walk);
    }

    private static StackWindow Describe(nint hwnd)
    {
        bool own;
        lock (Gate)
        {
            own = OriginalProcs.ContainsKey(hwnd);
        }

        // Asked in the order that settles it soonest: most windows of a z-order are hidden.
        var visible = own || Win32.IsWindowVisible(hwnd);
        var minimised = visible && !own && Win32.IsIconic(hwnd);
        var cloaked = visible && !own && !minimised && ShellSignals.IsCloaked(hwnd);
        var shown = visible && !minimised && !cloaked;
        return ZOrderPolicy.Seen(
            own,
            visible,
            minimised,
            cloaked,
            onADisplay: shown && !own && ShellSignals.IsOnADisplay(hwnd),
            desktopLayer: shown && !own && ShellSignals.IsDesktopLayerWindow(hwnd));
    }

    private static bool IsTopmost(nint hwnd)
        => ((uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlExStyle) & Win32.WsExTopmost) != 0;

    /// <summary>
    /// Park a surface at its resting place: just above the desktop window, below every application.
    /// <para>
    /// Anchored to the desktop window rather than to <c>HWND_BOTTOM</c> so the surface travels with
    /// it. Falls back to the bottom only when the desktop window cannot be found, which in practice
    /// means Explorer is not up yet.
    /// </para>
    /// </summary>
    private static void Anchor(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd))
        {
            return;
        }

        // Clear the topmost bit first; SetWindowPos alone will not demote a window out of the
        // topmost band once it is in it.
        if (IsTopmost(hwnd))
        {
            Win32.SetWindowPos(
                hwnd,
                Win32.HwndNoTopmost,
                0, 0, 0, 0,
                Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate | Win32.SwpNoOwnerZOrder);
        }

        var desktop = ShellSignals.DesktopWindow();
        var insertAfter = desktop != 0 ? desktop : Win32.HwndBottom;

        Win32.SetWindowPos(
            hwnd,
            insertAfter,
            0, 0, 0, 0,
            Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate | Win32.SwpNoOwnerZOrder);
    }

    /// <summary>
    /// Force a surface to the top of the topmost band: the lift's second rung ([S-33f]), and its place
    /// when the desktop layer is the top window. Only ever through <see cref="Placing"/>.
    /// <para>
    /// Two passes, because one is not enough: <c>SetWindowPos(HWND_TOPMOST)</c> frequently returns
    /// success without the <c>WS_EX_TOPMOST</c> bit actually taking, and a window that merely thinks
    /// it is topmost stays under the elevated desktop layer. When the bit is missing it is set
    /// directly and the position re-applied with <c>SWP_FRAMECHANGED</c> so the new style is honoured.
    /// </para>
    /// </summary>
    private static void PinToTopOfTopmost(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd))
        {
            return;
        }

        const uint Flags = Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate;

        Win32.SetWindowPos(hwnd, Win32.HwndTopmost, 0, 0, 0, 0, Flags);

        var ex = (uint)Win32.GetWindowLongPtr(hwnd, Win32.GwlExStyle);
        if ((ex & Win32.WsExTopmost) == 0)
        {
            Win32.SetWindowLongPtr(hwnd, Win32.GwlExStyle, (nint)(ex | Win32.WsExTopmost));
            Win32.SetWindowPos(hwnd, Win32.HwndTopmost, 0, 0, 0, 0, Flags | Win32.SwpFrameChanged);
        }
    }

    /// <summary>Undo any cloak applied to our own surfaces. One read per surface; a write only when broken.</summary>
    private static void Uncloak() => ForEachSurface(static hwnd =>
    {
        if (!Win32.IsWindow(hwnd) || Win32.DwmGetWindowAttribute(hwnd, Win32.DwmwaCloaked, out var cloaked, sizeof(uint)) < 0)
        {
            return;
        }

        var surface = $"0x{hwnd:X}";
        if (cloaked == 0)
        {
            PauseLog.Shared.Ended(PauseReason.Cloaked, $"surface {surface} is drawn again", surface);
            return;
        }

        // The reason says who did it (1 the app, 2 the shell, 4 an owner), which is what a live pass
        // needs to know when a surface keeps disappearing ([S-20083]).
        PauseLog.Shared.Began(PauseReason.Cloaked, $"Windows hid surface {surface} (DWM_CLOAKED 0x{cloaked:X}); uncloaking it", surface);
        if (!MayRepair())
        {
            return;
        }

        uint clear = 0;
        var hr = Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaCloak, in clear, sizeof(uint));

        if (hr < 0)
        {
            Log.Debug(Scope, $"DwmSetWindowAttribute(CLOAK) returned 0x{hr:X8}");
            return;
        }

        // The cloak is sometimes paired with a hide; showing an already-visible window is a no-op.
        Win32.ShowWindow(hwnd, Win32.SwShowNoActivate);
    });

    private static void ForEachSurface(Action<nint> action)
    {
        nint[] surfaces;
        lock (Gate)
        {
            surfaces = [.. OriginalProcs.Keys];
        }

        foreach (var hwnd in surfaces)
        {
            action(hwnd);
        }
    }

    private static void PublishOwnWindows()
    {
        lock (Gate)
        {
            ShellSignals.SetOwnWindows([.. OriginalProcs.Keys]);
        }
    }

    private static void Hook(ref nint handle, uint eventMin, uint eventMax, bool skipOwnProcess, string what)
    {
        if (handle != 0)
        {
            return;
        }

        var callback = (nint)(delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void>)&OnWinEvent;
        var flags = Win32.WinEventOutOfContext | (skipOwnProcess ? Win32.WinEventSkipOwnProcess : 0);

        handle = Win32.SetWinEventHook(eventMin, eventMax, 0, callback, 0, 0, flags);
        if (handle == 0)
        {
            Log.Warn(Scope, $"could not watch {what}; the widgets may be out of place until the next foreground change");
        }
    }

    private static void Unhook(ref nint handle)
    {
        if (handle == 0)
        {
            return;
        }

        if (!Win32.UnhookWinEvent(handle))
        {
            Log.Debug(Scope, "UnhookWinEvent failed; the hook is gone with this thread anyway");
        }

        handle = 0;
    }

    private static ShellEvent? KindOf(uint eventId) => eventId switch
    {
        Win32.EventSystemForeground => ShellEvent.Foreground,
        Win32.EventSystemMinimizeStart or Win32.EventSystemMinimizeEnd => ShellEvent.Minimize,
        Win32.EventObjectReorder => ShellEvent.Reorder,
        Win32.EventObjectShow => ShellEvent.Show,
        Win32.EventObjectCloaked or Win32.EventObjectUncloaked => ShellEvent.Cloak,
        _ => null,
    };

    private static EventSource SourceOf(nint hwnd)
    {
        if (hwnd == 0)
        {
            return EventSource.Other;
        }

        var desktop = Win32.GetDesktopWindow();
        if (hwnd == desktop)
        {
            return EventSource.DesktopWindow;
        }

        return Win32.GetAncestor(hwnd, Win32.GaParent) == desktop ? EventSource.TopLevelWindow : EventSource.Other;
    }

    [UnmanagedCallersOnly]
    private static void OnWinEvent(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint time)
    {
        // A system hook callback runs on Windows' own call stack: letting a managed exception unwind
        // out of here is undefined behaviour.
        try
        {
            if (KindOf(eventId) is not { } kind)
            {
                return;
            }

            var wholeWindow = objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf;
            switch (ZOrderEvents.Classify(kind, wholeWindow, SourceOf(hwnd)))
            {
                case ZTrigger.CheckAfresh:
                    Repairs.Refill();
                    QueueCheck();
                    break;

                case ZTrigger.Check:
                    QueueCheck();
                    break;

                default:
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the shell hook threw", ex);
        }
    }

    [UnmanagedCallersOnly]
    private static nint SubclassProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        nint original;

        // A window procedure runs on Windows' own call stack: a managed exception unwinding out of
        // here is undefined behaviour, so every path is guarded and falls through to the original.
        try
        {
            lock (Gate)
            {
                if (!OriginalProcs.TryGetValue(hwnd, out original))
                {
                    return Win32.DefWindowProc(hwnd, msg, wParam, lParam);
                }
            }

            // At rest every requested z-order becomes the anchor, which is what stops a click on an
            // activatable surface from raising it over the user's windows. While lifted the surface
            // keeps the place the controller gave it ([S-33g]): an activation would raise it to the
            // top of its band, over every dock.
            if (msg == WmWindowPosChanging && lParam != 0)
            {
                var position = (WindowPos*)lParam;

                switch (ZOrderPolicy.Move(_pinnedTopmost, _placing))
                {
                    case ZMove.ToAnchor:
                        var desktop = ShellSignals.DesktopWindow();
                        position->HwndInsertAfter = desktop != 0 ? desktop : Win32.HwndBottom;
                        position->Flags &= ~Win32.SwpNoZOrder;
                        break;

                    case ZMove.KeepOrder:
                        position->Flags |= Win32.SwpNoZOrder;
                        break;

                    default:
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"window procedure threw handling message 0x{msg:X}", ex);
            return Win32.DefWindowProc(hwnd, msg, wParam, lParam);
        }

        return Win32.CallWindowProc(original, hwnd, msg, wParam, lParam);
    }
}
