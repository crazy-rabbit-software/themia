using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Shell;

namespace Themia.App.Interop;

/// <summary>
/// Keeps the widget surfaces where they belong: on the desktop, under every application, and
/// <b>visible</b> — including while Windows is showing the desktop. The one exception to "under every
/// application" is asked for by the user and lasts while it is called up ([S-25087], <see cref="ShowOver"/>).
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

    /// <summary>[S-20087] The cloaks already tried. UI thread only.</summary>
    private static readonly UncloakTries Uncloaks = new();

    /// <summary>
    /// [S-20086] The full-screen apps a surface out of its place waits under, each with the hook that hears it leave
    /// full screen in place (a video's button, F11), which no other event is sure to tell. Empty nearly always.
    /// </summary>
    private static readonly Dictionary<nint, nint> WaitedFor = [];

    /// <summary>The full-screen apps this check found a repair waiting for.</summary>
    private static readonly HashSet<nint> Waiting = [];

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

    /// <summary>[S-25087] The surfaces called up over the open windows; empty nearly always. UI thread only.</summary>
    private static readonly HashSet<nint> Over = [];

    /// <summary>[S-25088] The windows on screen changed while surfaces are called up over them, as often as a check runs. UI thread.</summary>
    public static event Action? CheckedOver;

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

#if DEBUG
    /// <summary>[S-24685] A check on a Windows desktop of its own, where no other copy is: it runs the controller itself.</summary>
    public static void TakePartForCheck() => _aside = false;
#endif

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

        // [S-20085] Our own too: a click on a widget in edit mode, or one that takes the keys, is a user action like
        // any other, and no check ever changes the foreground.
        Hook(ref _foregroundHook, Win32.EventSystemForeground, Win32.EventSystemForeground, skipOwnProcess: false, "foreground changes");

        // Own windows are skipped where our own writes would only echo back: our SetWindowPos calls
        // reorder the stack, and the surfaces never minimise or show by Windows' doing.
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
        Waiting.Clear();
        SyncWaits();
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

    /// <summary>
    /// [S-25087] Put these surfaces over every window, until <see cref="ShowUnder"/>. The surfaces themselves, never a second set: what
    /// the user sees and uses there is the desktop, and nothing is built for it. It lasts only while this process says so: the
    /// always-on-top bit goes with its window.
    /// </summary>
    public static void ShowOver(IEnumerable<nint> surfaces)
    {
        foreach (var hwnd in surfaces)
        {
            bool tracked;
            lock (Gate)
            {
                tracked = OriginalProcs.ContainsKey(hwnd);
            }

            if (tracked && Over.Add(hwnd))
            {
                PlaceOver(hwnd);
            }
        }
    }

    /// <summary>[S-25087] Every surface back where it belongs: on the desktop, or just above it while Windows shows the desktop.</summary>
    public static void ShowUnder()
    {
        if (Over.Count == 0)
        {
            return;
        }

        nint[] surfaces = [.. Over];
        Over.Clear();
        foreach (var hwnd in surfaces)
        {
            if (_pinnedTopmost)
            {
                PlaceLifted(hwnd);
            }
            else
            {
                Anchor(hwnd);
            }

            if (!_pinnedTopmost && IsTopmost(hwnd))
            {
                // Never expected; the check below tries again, and the log says what the user may see.
                Log.Warn(Scope, $"a surface is still always on top after it was put back (win32 {Marshal.GetLastWin32Error()})");
            }
        }

        LowerOwned(surfaces);

        // Show Desktop may have begun or ended meanwhile.
        Reconcile();
    }

    /// <summary>
    /// [S-25089] What a surface opened as a window of its own while it was up (a note's full screen, a text's tool bar) took the
    /// always-on-top bit from it and does not lose it with it: each goes right above its surface.
    /// </summary>
    private static void LowerOwned(nint[] surfaces)
    {
        var next = Win32.GetWindow(surfaces[0], Win32.GwHwndFirst);
        for (var hops = 0; next != 0 && IsTopmost(next) && hops < WalkLimit; hops++)
        {
            var at = next;
            next = Win32.GetWindow(at, Win32.GwHwndNext);
            var owner = Win32.GetWindow(at, Win32.GwOwner);
            if (!surfaces.Contains(owner) || IsTopmost(owner) || !Win32.IsWindowVisible(at))
            {
                continue;
            }

            var above = Win32.GetWindow(owner, Win32.GwHwndPrev);
            Put(at, above == 0 || IsTopmost(above) ? Win32.HwndNoTopmost : above);
        }
    }

    /// <summary>[S-25087] The top of everything, but for a taskbar that hides itself on this display.</summary>
    private static void PlaceOver(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd))
        {
            return;
        }

        Placing(hwnd, PinToTopOfTopmost);
        if (DisplayOf(hwnd) is not { } display)
        {
            return;
        }

        var stack = new List<PeekWindow>();
        var handles = new List<nint>();
        var next = Win32.GetWindow(hwnd, Win32.GwHwndNext);
        for (var hops = 0; next != 0 && IsTopmost(next) && hops < WalkLimit; hops++)
        {
            if (Win32.IsWindowVisible(next) && Win32.GetWindowRect(next, out var rect))
            {
                stack.Add(new PeekWindow(DeviceRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom), Topmost: true, ShellSignals.IsTaskbar(next)));
                handles.Add(next);
            }

            next = Win32.GetWindow(next, Win32.GwHwndNext);
        }

        var work = display.Work;
        var under = ZOrderPolicy.PeekUnder(DeviceRect.FromEdges(work.Left, work.Top, work.Right, work.Bottom), CollectionsMarshal.AsSpan(stack));
        if (under >= 0)
        {
            Put(hwnd, handles[under]);
        }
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

        Over.Remove(hwnd);
        Uncloaks.Try(hwnd, cloaked: false);
        PauseLog.Shared.Ended(PauseReason.Cloaked, $"surface 0x{hwnd:X} is no longer shown", $"0x{hwnd:X}");
        PauseLog.Shared.Ended(PauseReason.StoodDown, $"surface 0x{hwnd:X} is no longer shown", $"0x{hwnd:X}");
        PublishOwnWindows();
    }

    /// <summary>
    /// [S-34a] Something outside the WinEvents may have moved the ground: a display change, an
    /// Explorer restart (<c>TaskbarCreated</c>), the session unlocked, the PC resumed. Queues one
    /// check with a fresh repair allowance.
    /// </summary>
    public static void Refresh()
    {
        RefillRepairs();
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

        RefillRepairs();
        Check();
    }

    /// <summary>[S-34d] [S-20087] A user action or a shell change: repairs and uncloaks are allowed afresh.</summary>
    private static void RefillRepairs()
    {
        Repairs.Refill();
        Uncloaks.Refill();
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
            Checked?.Invoke();
        }
    }

    private static void Check()
    {
        Waiting.Clear();
        try
        {
            // The cloak invariant is unconditional: a cloaked surface is invisible whatever its
            // z-order, and nothing else in this app would ever notice.
            Uncloak();

            // [S-25088] Whether it goes on is the host's to say; it may put them back from here.
            if (Over.Count > 0)
            {
                CheckedOver?.Invoke();
            }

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

        SyncWaits();
    }

    /// <summary>[S-20086] Hear exactly the full-screen apps a repair waits for: one hook on each one's thread, gone when it no longer waits.</summary>
    private static void SyncWaits()
    {
        foreach (var gone in WaitedFor.Keys.Where(app => !Waiting.Contains(app)).ToList())
        {
            WaitedFor.Remove(gone, out var hook);
            Unhook(ref hook);
        }

        foreach (var app in Waiting)
        {
            if (_started && !WaitedFor.ContainsKey(app) && Win32.GetWindowThreadProcessId(app, out var process) is var thread and not 0)
            {
                nint hook = 0;
                Hook(ref hook, Win32.EventObjectLocationChange, Win32.EventObjectLocationChange, skipOwnProcess: true, "a full-screen app leaving full screen", process, thread);
                WaitedFor[app] = hook;
            }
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
                    ForEachSurface(hwnd =>
                    {
                        if (!KeepsOver(hwnd, IsTopmost(hwnd)))
                        {
                            PlaceLifted(hwnd);
                        }
                    });
                }
                else
                {
                    // [S-34b] Already lifted: only a surface that is out of its place again.
                    ForEachSurface(KeepPinned);
                }

                break;

            case ZAction.DropToAnchor:
                SetPinned(false);
                ForEachSurface(hwnd =>
                {
                    if (!KeepsOver(hwnd, IsTopmost(hwnd)))
                    {
                        Anchor(hwnd);
                        InPlace(hwnd);
                    }
                });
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
        if (!Win32.IsWindow(hwnd))
        {
            return;
        }

        var topmost = IsTopmost(hwnd);
        if (KeepsOver(hwnd, topmost))
        {
            return;
        }

        if (ZOrderPolicy.AnchorHolds(topmost, Stack(hwnd, Win32.GwHwndNext, StackWindow.Other)))
        {
            InPlace(hwnd);
            return;
        }

        // Not topmost: the walk stopped at the window that broke the anchor.
        if (MayRepair(hwnd, topmost ? 0 : WalkHandles[^1]))
        {
            Log.Debug(Scope, "a window ended up below a widget surface; putting the surface back on the desktop layer");
            Anchor(hwnd);
        }
    }

    /// <summary>[S-34b] Re-place a lifted surface only when it is out of its place: the desktop layer above it, or another program's window under it.</summary>
    private static void KeepPinned(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd) || KeepsOver(hwnd, IsTopmost(hwnd)))
        {
            return;
        }

        if (ReadLift(hwnd).Move == LiftMove.Stay)
        {
            InPlace(hwnd);
            return;
        }

        var obstacle = ZOrderPolicy.LiftObstacle(CollectionsMarshal.AsSpan(Walk), WalkHandles.IndexOf(hwnd));
        if (MayRepair(hwnd, obstacle < 0 ? 0 : WalkHandles[obstacle]))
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
                Put(hwnd, WalkHandles[place.After]);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Put a raised surface directly under <paramref name="after"/>.</summary>
    private static void Put(nint hwnd, nint after) => Placing(hwnd, surface =>
    {
        if (!Win32.SetWindowPos(surface, after, 0, 0, 0, 0, Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate | Win32.SwpNoOwnerZOrder))
        {
            Log.Debug(Scope, $"SetWindowPos under another window failed (win32 {Marshal.GetLastWin32Error()})");
        }
    });

    /// <summary>[S-25087] A surface called up over the windows has no other place meanwhile; one that lost the always-on-top bit gets it back, within the repairs.</summary>
    private static bool KeepsOver(nint hwnd, bool topmost)
    {
        if (!Over.Contains(hwnd))
        {
            return false;
        }

        if (!topmost && MayRepair(hwnd, 0))
        {
            PlaceOver(hwnd);
        }

        return true;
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

        var (above, _) = Above(hwnd);
        var allowed = ZOrderPolicy.MayTakeForeground(DeviceRect.FromEdges(display.Left, display.Top, display.Right, display.Bottom), CollectionsMarshal.AsSpan(above));
        if (!allowed)
        {
            Log.Debug(Scope, "a full-screen app covers this display: the surface leaves it the foreground");
        }

        return allowed;
    }

    /// <summary>[S-20086] The full-screen app that covers the surface's display from above it, or 0.</summary>
    private static nint FullScreenOver(nint hwnd)
    {
        if (DisplayOf(hwnd) is not { } display)
        {
            return 0;
        }

        var (above, handles) = Above(hwnd);
        var at = ZOrderPolicy.FullScreenAbove(DeviceRect.FromEdges(display.Monitor.Left, display.Monitor.Top, display.Monitor.Right, display.Monitor.Bottom), CollectionsMarshal.AsSpan(above));
        return at < 0 ? 0 : handles[at];
    }

    /// <summary>[S-23906] The window that hides the widgets of the surface <paramref name="hwnd"/>, all over <paramref name="workArea"/>, or 0.</summary>
    public static nint HiddenBy(nint hwnd, Win32.Rect workArea)
    {
        var (above, handles) = Above(hwnd);
        var at = ZOrderPolicy.HiddenBy(DeviceRect.FromEdges(workArea.Left, workArea.Top, workArea.Right, workArea.Bottom), CollectionsMarshal.AsSpan(above));
        return at < 0 ? 0 : handles[at];
    }

    /// <summary>[S-23906] Whether <paramref name="app"/>, found to hide a surface, still does: asked several times a second, so of it alone.</summary>
    public static bool StillHides(nint app, Win32.Rect workArea)
        => !_pinnedTopmost && Win32.IsWindowVisible(app) && !Win32.IsIconic(app) && Win32.GetWindowRect(app, out var rect)
            && rect.Left <= workArea.Left && rect.Top <= workArea.Top && rect.Right >= workArea.Right && rect.Bottom >= workArea.Bottom
            && !IsSeeThrough(app, (uint)Win32.GetWindowLongPtr(app, Win32.GwlExStyle)) && !ShellSignals.IsCloaked(app);

    /// <summary>
    /// [S-23906] Whether what lies under a window may show through it. A layered one says how opaque it is (Chrome's says wholly); one
    /// that says nothing, or that composes itself with no surface of its own (a translucent terminal), may: its widgets go on.
    /// </summary>
    private static bool IsSeeThrough(nint hwnd, uint exStyle)
        => (exStyle & WsExLayered) != 0
            ? !Win32.GetLayeredWindowAttributes(hwnd, out _, out var alpha, out var flags) || flags != LwaAlpha || alpha != byte.MaxValue
            : (exStyle & WsExNoRedirectionBitmap) != 0;

    /// <summary>
    /// [S-24261] Whether a full-screen app says that one sees through it: a layered window not wholly opaque. One that only composes itself
    /// says nothing of it, and most of those are players and games.
    /// </summary>
    public static bool LetsThrough(nint app)
        => (uint)Win32.GetWindowLongPtr(app, Win32.GwlExStyle) is var exStyle && (exStyle & WsExLayered) != 0 && IsSeeThrough(app, exStyle);

    private const uint LwaAlpha = 0x2;

    private const uint WsExLayered = 0x0008_0000;
    private const uint WsExNoRedirectionBitmap = 0x0020_0000;

    /// <summary>[S-23906] The windows on screen changed (the one in front, the raised desktop, one closed) and the surfaces' places are checked. UI thread.</summary>
    public static event Action? Checked;

    /// <summary>Every window above a surface, nearest first, with its handle.</summary>
    private static (List<AboveWindow> Windows, List<nint> Handles) Above(nint hwnd)
    {
        var above = new List<AboveWindow>();
        var handles = new List<nint>();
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
                    MaximizedWithCaption: Win32.IsZoomed(next) && (style & Win32.WsCaption) == Win32.WsCaption)
                {
                    DesktopLayer = ShellSignals.IsDesktopLayerWindow(next),
                    SeeThrough = IsSeeThrough(next, ex),
                });
                handles.Add(next);
            }

            next = Win32.GetWindow(next, Win32.GwHwndPrev);
        }

        return (above, handles);
    }

    /// <summary>
    /// [S-34d] Whether to put a surface right now. Not under a full-screen app ([S-20086]): nobody sees it, so it waits,
    /// spending nothing, for that app to go. Else one repair from its allowance against the window in its way
    /// (0: its own state); the first refusal is on record with that window ([S-20088]).
    /// </summary>
    private static bool MayRepair(nint hwnd, nint against)
    {
        if (FullScreenOver(hwnd) is var app and not 0)
        {
            Waiting.Add(app);
            return false;
        }

        switch (Repairs.TrySpend(hwnd, against, Environment.TickCount64, out var took))
        {
            case RepairGrant.Granted:
                return true;

            case RepairGrant.Refused:
                PauseLog.Shared.Began(
                    PauseReason.StoodDown,
                    $"{DisplayOf(hwnd)?.DeviceName ?? "no display"}: {ZOrderRepairs.Allowance} z-order repairs in {took.TotalSeconds:0.0} s were each undone by " +
                    $"{(against == 0 ? "a change of the surface itself" : ShellSignals.Describe(against))}; " +
                    $"the surface is left {(against != 0 && ShellSignals.IsDesktopLayerWindow(against) ? "under the desktop, its widgets out of sight" : "over other windows, its widgets in sight")} " +
                    $"(desktop raised {_pinnedTopmost}, topmost {IsTopmost(hwnd)}, cloaked {ShellSignals.IsCloaked(hwnd)}, in front {UserNotification.DescribeForeground()}) until the next foreground change",
                    $"0x{hwnd:X}");
                return false;

            default:
                return false;
        }
    }

    /// <summary>[S-20088] A check found the surface where it belongs: a stand-down is over.</summary>
    private static void InPlace(nint hwnd)
        => PauseLog.Shared.Ended(PauseReason.StoodDown, $"surface 0x{hwnd:X} is in its place again", $"0x{hwnd:X}");

    /// <summary>The display a surface is on, or null while there is none.</summary>
    private static Win32.MonitorInfoEx? DisplayOf(nint hwnd)
    {
        if (!Win32.GetWindowRect(hwnd, out var rect) || Win32.MonitorFromRect(in rect, Win32.MonitorDefaultToNull) is not (var monitor and not 0))
        {
            return null;
        }

        var info = new Win32.MonitorInfoEx { Size = sizeof(Win32.MonitorInfoEx) };
        return Win32.GetMonitorInfo(monitor, ref info) ? info : null;
    }

    /// <summary>
    /// The windows on one side of a surface, nearest first, as the stack rules see them: below it down
    /// to the desktop window (or the bottom), or above it up to the top. Stops at the first window of
    /// <paramref name="decisive"/>, which settles the answer on its own.
    /// </summary>
    private static ReadOnlySpan<StackWindow> Stack(nint hwnd, uint direction, StackWindow decisive)
    {
        Walk.Clear();
        WalkHandles.Clear();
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
            WalkHandles.Add(next);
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
    /// [S-25087] And never with its owned windows: a surface that once had the keyboard owns a hidden IME window, and Windows then
    /// put the surface behind that one, out of the band, whatever the call asked for.
    /// </para>
    /// </summary>
    private static void PinToTopOfTopmost(nint hwnd)
    {
        if (!Win32.IsWindow(hwnd))
        {
            return;
        }

        const uint Flags = Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoActivate | Win32.SwpNoOwnerZOrder;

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
        var tryNow = Uncloaks.Try(hwnd, cloaked != 0);
        if (cloaked == 0)
        {
            PauseLog.Shared.Ended(PauseReason.Cloaked, $"surface {surface} is drawn again", surface);
            return;
        }

        // The reason says who did it (1 the app, 2 the shell, 4 an owner), which is what a live pass
        // needs to know when a surface keeps disappearing ([S-20083]).
        PauseLog.Shared.Began(PauseReason.Cloaked, $"Windows hid surface {surface} (DWM_CLOAKED 0x{cloaked:X}); uncloaking it", surface);

        // [S-20087] Once per cloak and user action: one of the shell's stays until the shell lifts it, whatever is asked here.
        if (!tryNow || Repairs.TrySpend(hwnd, hwnd, Environment.TickCount64, out _) != RepairGrant.Granted)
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

    private static void Hook(ref nint handle, uint eventMin, uint eventMax, bool skipOwnProcess, string what, uint process = 0, uint thread = 0)
    {
        if (handle != 0)
        {
            return;
        }

        var callback = (nint)(delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void>)&OnWinEvent;
        var flags = Win32.WinEventOutOfContext | (skipOwnProcess ? Win32.WinEventSkipOwnProcess : 0);

        handle = Win32.SetWinEventHook(eventMin, eventMax, 0, callback, process, thread, flags);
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
        Win32.EventObjectLocationChange => ShellEvent.Moved,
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
            // [S-20086] A location change is heard of the whole thread of an app waited for; only the app's own window says it left.
            if (KindOf(eventId) is not { } kind || (kind == ShellEvent.Moved && !WaitedFor.ContainsKey(hwnd)))
            {
                return;
            }

            var wholeWindow = objectId == Win32.ObjIdWindow && childId == Win32.ChildIdSelf;
            switch (ZOrderEvents.Classify(kind, wholeWindow, SourceOf(hwnd)))
            {
                case ZTrigger.CheckAfresh:
                    RefillRepairs();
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

                switch (ZOrderPolicy.Move(_pinnedTopmost || Over.Contains(hwnd), _placing))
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
