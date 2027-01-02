# The desktop

The desktop layer, its icons, fences, drops. How the tags work: [SPEC.md](../../SPEC.md).

## Window layering

- **[S-20]** The widget surface is **never above another application**, in any mode but one the user calls up and ends ([S-25085]). It is a desktop
  layer: widgets belong under the user's windows, and editing them does not change that. Outside
  edit mode it also carries `WS_EX_NOACTIVATE`, so clicking a widget neither focuses it nor raises it
  over the user's work. `WS_EX_TOOLWINDOW` keeps it out of the taskbar and Alt-Tab. [S-33] lifts it
  past the desktop window only, and under everything else ([S-33f]). The one exception is the desktop over
  the windows ([S-25085]), and only while it is called up.
- **[S-20a]** Edit mode drops `WS_EX_NOACTIVATE` so the surface can take keyboard focus for the
  shortcuts ([S-70]) — and an activatable window is raised when clicked, so the window procedure is
  subclassed and every `WM_WINDOWPOSCHANGING` is rewritten back to the anchor. Event-driven, so there
  is no timer re-asserting the z-order and no window in which the surface is visibly on top.
  - A consequence the user chose: **edit mode is only reachable where the desktop is visible.** If
    another window covers a widget, that widget cannot be clicked.
- **[S-20b]** The frame is stripped at the **Win32** level (`WS_POPUP`, clearing `WS_CAPTION` /
  `WS_THICKFRAME` / `WS_SYSMENU`), and re-applied whenever the styles are touched.
  `OverlappedPresenter.SetBorderAndTitleBar(false, false)` does **not** clear `WS_CAPTION`: the
  surface kept a caption and a 3px border the whole time, which the widget-tracing region of the time
  happened to clip away, so the title bar appeared the moment edit mode dropped that region.
- **[S-21]** The surface is clipped with `SetWindowRgn` to **one rectangle, its display's work area**
  ([S-851]), always: Themia draws the whole desktop ([S-5501]), so no click on it falls through to
  Explorer's. The region is in **physical** pixels relative to the **window**, set when the window is
  made and again when the display's bounds or work area change (`DesktopWindow.ApplyHitRegion`, from
  `ConfigureWindow`, `UpdateMonitor` and `EnsurePlacement`); nothing on the surface (a layout pass, a
  card, the view bar, a notice, an intro) changes it. *(Retired 2026-11-14, the owner's decision that
  Themia always owns the desktop: the region as the union of the widget rects, rebuilt on every layout
  pass, so that clicks beside a widget reached Explorer's desktop.)*
- **[S-22]** Only a genuine style change passes `SWP_FRAMECHANGED`. Sending it on an ordinary
  z-order reassert forces a non-client recalculation, which hands the borderless window its frame
  back.
- **[S-23]** The window is placed with `AppWindow.MoveAndResize` over the monitor's **physical**
  bounds — the whole monitor, not the work area ([S-840]). Display scale only applies inside the window, where XAML lays out in DIPs ([S-05]).
- **[S-23a]** The resting anchor is the **desktop window** (`Progman`), not `HWND_BOTTOM`: the
  surface is inserted against it so it travels with it, and falls back to the bottom only when
  Explorer is not up yet.
- **[S-33]** While Windows is genuinely showing the desktop, the surface is lifted to **just above the
  desktop layer** ([S-33f]) and dropped back the moment it is not. Show Desktop raises the desktop
  window *past* normal z-order, above anything anchored below it, so the widgets would otherwise
  vanish at the one moment the user asked to see their desktop. *(Until 2026-11-14 the lift was "the
  top of the topmost band", on the reasoning that nothing else is on screen then. A dock is: [S-33f].)*
  The lift lasts while the desktop window is raised, not while it has the foreground ([S-15870]).
  Verified live (2026-11-22, two displays, Karpo running, the z-order read every 10 ms): [S-15874].
- **[S-33a]** "Genuinely" is two signals: the desktop layer owns the foreground, **and** no ordinary
  application window is still on screen. Foreground alone is also true of a plain click on the
  wallpaper, and acting on it would throw the widgets in front of the user's work every time they
  clicked the desktop. There is deliberately no third "and something got hidden" signal: it would
  only matter when nothing was on screen to begin with, where lifting the widgets covers nothing,
  and both candidate signals measured unreliable — Show Desktop **minimises** on this build rather
  than cloaking, and the cloak count is permanently non-zero anyway because suspended UWP frames sit
  cloaked in the background all the time.
- **[S-33b]** A **topmost** window does not count as an application still on screen. Show Desktop
  cannot hide one, so its presence says nothing about whether Show Desktop is in effect. This is not
  hypothetical: a consent prompt from another program is exactly such a window, and on its own it kept
  the lift from ever firing.
- **[S-33c]** A transient shell surface (Start, Search, Task View, the taskbar) taking the foreground
  while the lift is held changes **nothing** — not even a re-raise. Dropping the lift there would
  bury the widgets under the still-elevated desktop layer, and dismissing Start hands the foreground
  to the taskbar rather than to the desktop, so they would never come back. Not re-raising is what
  lets Start, activated after us in the same band, stay on top. The decision is a pure function
  (`ZOrderPolicy.Decide`) so it can be tested without a window manager.
- **[S-33d]** `SetWindowPos(HWND_TOPMOST)` often reports success without `WS_EX_TOPMOST` actually
  taking, and a window that only thinks it is topmost stays under the elevated desktop layer. The
  lift therefore checks the bit and, when it is missing, sets it directly and re-applies the position
  with `SWP_FRAMECHANGED`.
  - Verified on two displays: during a real Show Desktop both surfaces read topmost and above the
    desktop window, and both return to the desktop layer when it ends. The original app documents a
    wry/WebView2 limitation where only the first window in a process can be promoted; that does not
    apply here.
- **[S-33e]** Both holds ([S-33c], [S-28]) last only while the user's windows are still away. Once an
  ordinary application window is on screen again (same test as [S-33a]) the pin drops, whoever has
  the foreground. Show Desktop can end with the taskbar, Task View or a widget still in front (the
  taskbar's Show Desktop button, a second Win+D, a three-finger swipe up): the windows came back,
  nothing handed them the foreground, and the held pin drew the widgets over them until a click
  (original issues #132, #167). `ZOrderPolicy.Decide(..., applicationOnScreen)`.
- **[S-33f]** **A lifted surface is directly above the desktop layer and under every other window on
  screen**, never at the top (`ZOrderPolicy.Lift`, pure, over the whole z-order top first: the highest
  `Progman`/`WorkerW` on screen decides; the surface goes under the window just above it, to the top
  only when the desktop is the top window; nothing is written while it is there, or with no desktop on
  screen). The bug (the owner, 2026-11-14: "themia sometimes clips over karpo"): Show Desktop is "the
  desktop has the foreground and no ordinary application window is on screen" ([S-33a]), and a
  topmost window does not count as one ([S-33b]), so with a dock, an appbar or any always-on-top
  window on screen (after Win+D, or simply with every window closed or minimised and the desktop
  clicked) the surfaces went to the top of the topmost band, above it: the widgets were drawn over a
  dock that floats over the work area, over a dock's flyouts, previews and tooltips wherever those
  reach into the work area, and took their clicks, until the dock next re-stacked its own windows or
  Show Desktop ended. Now the dock, Start, the taskbar and every other program's topmost window stay
  above the widgets by where the surface is put, not by anyone re-raising ([S-33c]). The write is two
  rungs (`DesktopZOrder.PlaceLifted`): under the window above the desktop layer directly, which never
  passes above anything; and only where that did not take ([S-33d]), the topmost band forced first and
  the surface brought down at once (logged; a warning when even that fails). The region ([S-21]) is
  the second guard: whatever the z-order, a strip a dock reserved is outside the work area.
  Tests `ZOrderPolicyTests.S33f_` (the regression, and the invariant over every stack of up to six
  windows), `DockGuardTests`.
- **[S-33g]** **While lifted, only the controller moves a surface in the z-order**
  (`ZOrderPolicy.Move`: at rest every `WM_WINDOWPOSCHANGING` becomes the anchor, [S-20a]; while lifted
  the controller's own placement passes and every other one keeps the order it had). It used to pass
  everything through while lifted, so an activation (a click in edit mode, the surface taking the keys
  on a click on empty desktop, [S-5550], a card taking the keyboard lease) raised the surface to the top
  of its band, over a dock, for the rest of the lift. Tests `ZOrderPolicyTests.S33g_`, `S20a_`.
- **[S-34]** The surface is kept **uncloaked**. A fullscreen exclusive application hides windows by
  asking DWM to cloak them — a path that goes through neither `SC_MINIMIZE` nor `WM_SHOWWINDOW`, so
  no window procedure sees it. A cloaked window is still `IsWindowVisible`, still not iconic, still
  at whatever z-order it was put at, and simply never composited: no amount of z-order work recovers
  it. `DWMWA_CLOAKED` is read on every check and `DWMWA_CLOAK` cleared when it is set (logged with
  the cloak's reason). Note this is **not** what fixes Show Desktop on this build of Windows, which
  minimises instead ([S-33a]); it is the guard for the fullscreen case.
- **[S-34a]** The controller is **event-driven, with no timer** (it had a 1 s backstop and a 100 ms
  burst cadence). Every input of the decision changes only through a window-manager operation that
  announces itself once it is done, and each announcement only queues one coalesced check on the UI
  thread (`DesktopZOrder`); the check reads everything fresh ([S-33a]), so a burst costs one check
  and an event that lands mid-transition is followed by the one that ends it. Which events count is
  pure (`ZOrderEvents.Classify`):
  - `EVENT_SYSTEM_FOREGROUND` (every process): Show Desktop starting or ending, a game quitting,
    Start opening. The one WinEvent that refills the repairs ([S-34d], [S-20085]).
  - `EVENT_SYSTEM_MINIMIZESTART`/`END` (other processes, top-level windows): the user's windows
    leaving or coming back, which decides the lift ([S-33a]) and its end ([S-33e]).
  - `EVENT_OBJECT_REORDER` on the desktop window (other processes): any change to the top-level
    z-order — the desktop raised by Show Desktop, a late `WorkerW` raise ([S-34b]), an application
    sent to the bottom ([S-34c]). The same event from a list view or toolbar is ignored.
  - `EVENT_OBJECT_CLOAKED`/`UNCLOAKED` (every process, our own included, top-level windows): our
    surface cloaked ([S-34]), or the windows hidden or brought back by cloaking on builds that cloak.
  - `EVENT_OBJECT_SHOW` (other processes, top-level windows), **only while lifted**: an application
    shown without taking the foreground is back on screen ([S-33e]). It also fires for carets and
    cursors, so it is not heard the rest of the time.
  - From the command window, not WinEvents: `WM_DISPLAYCHANGE`, the work area, `WM_DPICHANGED`,
    `TaskbarCreated` (an Explorer restart), the session unlock and resume from sleep
    (`DesktopZOrder.Refresh`, which also refills). The host's own changes (a surface shown, edit mode
    switching its activation) check at once.
  - Out-of-context WinEvents are documented as queued to the hooking thread and delivered in order;
    the old claim that one is silently dropped under load (a fullscreen game) was never measured (the
    original's own test calls that path impossible to simulate); the timeout Windows documents is the
    low-level input hooks'. Should one be lost anyway, nothing is decided from it alone: the next
    event of any kind repeats the whole check, uncloak included.
- **[S-34b]** A secondary monitor's `WorkerW` can rise into the topmost band *after* the surfaces are
  lifted. That raise is a top-level z-order change, heard as a reorder ([S-34a]); while lifted, a
  check places a surface again only when it is out of its place ([S-33f]): a desktop-layer window
  (`Progman`, a `WorkerW`) on screen is above it, or another program's window on screen is between it
  and the desktop layer (`ZOrderPolicy.Lift` says anything but Stay). Start, the taskbar, a dock or
  another program's topmost window above it is not a reason ([S-33c]).
- **[S-34c]** At rest a surface is re-anchored only when its place is broken: it is topmost, or a
  window on screen that is not one of ours or the desktop layer sits between it and the desktop window
  (`ZOrderPolicy.AnchorHolds`). A write that always happened would be heard back as a reorder and
  checked again, so the controller would never go quiet; our own writes are also skipped at the hook
  (`WINEVENT_SKIPOWNPROCESS`). A surface's own moves never need a check: [S-20a] rewrites each one.
- **[S-34d]** Repairs (a re-anchor, a re-raise, an uncloak) are bounded: 16 of one surface against one window
  ([S-20085]) between two user actions (`ZOrderRepairs`), refilled by a foreground change, a display change, an Explorer restart, an
  unlock or a resume. Another program that insists on the same place (a second desktop-widget app, the
  shell re-raising its layer) answers every write with its own, and with no clock nothing else ends
  that exchange. The first refusal is logged as a warning ([S-20088]); the lift and its drop are transitions, not
  repairs, and are never refused.
- **[S-34e]** What no event covers, and needs a live pass: a cloak or a window under a surface that
  arrives with no window-manager event at all after it (not seen; the next foreground change repairs
  it); a display powering on without a mode change (`GUID_CONSOLE_DISPLAY_STATE`) is not heard, only a
  mode or monitor change is ([S-848]). Verified live on two displays with Karpo running ([S-15874]):
  Win+D and back, Win+M and back, Karpo's Show desktop control, the widgets seen during Show Desktop
  just above the raised desktop window (the first rung taking) and under Karpo's bars. Still verified
  only by reasoning and the pure tests: Explorer's own Show Desktop corner (its taskbar is hidden on
  the PC of the live pass), a fullscreen exclusive game, an Explorer restart, sleep/resume,
  lock/unlock, a display unplugged and replugged, one display alone, clicking widgets in edit mode
  during Show Desktop, a flyout and a tooltip opened from Karpo's bar during Win+D.
- **[S-20085]** **Only the same window in the way again is a repair undone** (the owner's log, 2026-12-21, three times:
  "16 z-order repairs since the last user action were all undone"). There was one count of 16 for every surface, every
  window and every kind of repair, and nothing checked that any was undone: sixteen unrelated repairs that all held, in one
  long foreground (a film, a game), ended the repairs of every display until the next foreground change. Now each surface
  has its 16 against each window it is put right against (the surface itself for a cloak). A real fight ends as before,
  without a clock, and touches no other display. The foreground going to one of Themia's own windows gives them back too.
  Tests `ZOrderEventsTests.S20085_`.
- **[S-20086]** **No repair under a full-screen app.** While another program's window covers the surface's whole display
  from above it ([S-34f]'s test; the desktop window raised over the surface is no app), a surface out of its place waits and
  spends nothing. The app going is heard: the foreground, a window minimised, cloaked or closed ([S-34a]), and, for the app
  waited for only, its own location change (a video leaving full screen in place), hooked on its thread for as long as the
  wait lasts. The check that follows puts the surface back once. This is the z-order alone: the widgets go on running, and
  the full-screen switch ([S-921]) has no part in it. Test `ZOrderPolicyTests.S20086_`.
- **[S-20087]** **A cloak is tried once**, and again at the next user action (`UncloakTries`). Themia can lift only a cloak
  of its own; one of the shell's stays until the shell lifts it, and every event meanwhile spent a repair. The retry is for a
  cloak a full-screen game left behind ([S-34]). Tests `ZOrderEventsTests.S20087_`.
- **[S-20088]** **A stand-down names what undid the repairs**: `pause began: StoodDown` ([S-20083]), once, with the display,
  how long the 16 repairs took, the class and process of the window in the way (never its title), whether the widgets are
  left in sight or under the desktop, and the surface's state and the window in front; `pause ended: StoodDown` when a check
  finds the surface in its place. Test `ZOrderPolicyTests.S20088_`.
- **[S-24685]** **The desktop is the window the shell registered** (`GetShellWindow`; a user of the old app, passed on by the owner
  2026-12-27: *"Themia kept being permanent on top of the desktop and over my other applications ... Mostly this behaviour came up when i
  closed the notebook for a short time"*). The anchor ([S-23a]) was the first window of the class `Progman`, and the desktop layer any
  window of the class `Progman` or `WorkerW`. Any program may have one: over an app, it had the surfaces rest over that app, and every
  repair put them back there. Now a window of these classes counts only when it is of the shell's own process; the class alone decides only
  while no shell runs. `python scripts/own-desktop.py <log> 90 Themia.exe --check stay-behind <out.txt>` runs the real controller on a
  desktop of its own: an app over two displays while the PC wakes, a display goes and comes, Explorer restarts, the desktop was shown
  meanwhile and such a window comes and goes; after each the app is over every surface and none is topmost. What it cannot show: a real
  sleep, a lid closed, Windows' own lock screen.
- **[S-34f]** **A surface never takes the foreground under a full-screen app** (the owner, 2026-11-19: "in
  fullscreen mode when clicking themia sometimes karpo comes to front"). Every way a surface takes the
  foreground goes through `DesktopWindow.TakeForeground` (the keyboard lease, the empty desktop's keys, the add
  page from Ctrl+Alt+Shift+W, the settings on a second start), and edit mode's focus asks the same: not while
  a window above the surface covers its whole display (`ZOrderPolicy.MayTakeForeground` over
  `DesktopZOrder.MayTakeForeground`'s walk up the z-order; on screen, another program's, not click-through,
  not maximised with a caption). Under that app the surface stays unseen whatever it does, and the foreground only told the shell
  and Karpo (its §702, §705) that the full-screen app was no longer its display's front: Karpo's bars came
  back over the video. A click on a surface never meets it (what was clicked was on screen). Karpo's side of
  the same report (appbar.log 2026-11-18: Explorer's desktop window, spanning both displays, read as the
  video's display's front after a click on the other display's desktop) is fixed in Karpo, §705. Tests
  `ZOrderPolicyTests.S34f_`. Live pass: a video full screen on one display; Ctrl+Alt+W and
  Ctrl+Alt+Shift+W with the pointer over it, a click on a widget, an icon, a flyout and empty desktop on the
  other display: Karpo's bars stay away over the video.
- **[S-28]** While the surface is pinned for Show Desktop, a **widget surface taking the foreground
  holds the pin**, exactly as Start or the taskbar does. Clicking a widget makes the surface the
  foreground, so the desktop no longer owns it and Show Desktop stops reading as active — but
  nothing has been restored and the desktop is still elevated. Dropping the pin there buried the
  widgets under it on the first click after Win+D.

- **[S-15870]** **The lift lasts as long as the desktop window is raised, whoever has the foreground**
  (the owner, 2026-11-22: "when i click win +d themia actually still shows up, but when i click again there
  is weird behaviour. themia hides for some time"). Show Desktop ends by handing the foreground to the first
  window it brings back and only then restoring the others, each waiting on its own program, with the desktop
  window raised until the last is back. [S-33] dropped the lift at that foreground change: the surfaces were
  put "after `Progman`" while `Progman` was still over everything, so the widgets were under the desktop for
  as long as the restore took (read live: `Progman`, then both surfaces, 24 to 28 ms with three windows to
  bring back, longer with every window and with every program slow to answer, a check render among them),
  and each window coming back meanwhile was "a window below a surface", a repair that could not take, until
  the sixteen were gone ([S-34d]'s warning, read in the log at every Win+D and back with a handful of windows
  open). Now a check also asks whether the desktop window is raised (`ShellSignals.DesktopIsRaised`,
  `ZOrderPolicy.DesktopRaised`): at rest it is the last window of the z-order (read live: nothing below
  `Progman`, hidden windows included), and during Show Desktop the windows sent away lie below it, minimised
  (read live: 14 shown of 200 below it). A window below it that is shown or minimised, one of our own
  surfaces too, says raised; a hidden one and another desktop-layer window (a `WorkerW` under `Progman` on
  some PCs) do not. While raised the decision is the lift (`ZOrderPolicy.Decide(..., desktopRaised)`), so the
  surfaces stay directly above the desktop window and under every other window ([S-33f]) through the whole
  restore, and a surface found under a raised desktop with no lift held is lifted out. The desktop going down
  is a z-order change ([S-34a]); the check it queues drops the lift as before. Tests
  `ZOrderPolicyTests.S15870_`.
- **[S-15871]** **A window parked off every display is not on screen.** What a window in the z-order is to a
  surface's place (`ZOrderPolicy.Seen`: ours, hidden, the desktop layer, another window on screen) and whether
  an application is still on screen ([S-33a]) both ask that its rectangle meets a display
  (`ShellSignals.IsOnADisplay`, `MonitorFromRect`). It was `IsWindowVisible`, not minimised, not cloaked: a
  program's off-screen helper window, and this app's own check renders at -32000,-32000, counted as "a
  window under a surface" wherever they came to lie in the z-order, and the running app re-anchored against
  them until its repairs ran out. Tests `ZOrderPolicyTests.S15871_`.
- **[S-15872]** **A render or check takes no part in the desktop's z-order.** A start that is a render
  ([S-68], `StartRequest.Render`: every render flag, the shipped `--check add-pictures` too) tells the
  controller to stand aside before anything is built (`DesktopZOrder.StandAside`, from `App.OnLaunched`):
  no WinEvent hook, no surface subclassed or anchored, no check. A check that builds the real host
  (`--check startup`, `--check desk-select`, `--check displays`, the benches) used to run the whole controller
  beside the user's running copy: both anchored their surfaces directly above the desktop window, each read
  the other's as "a window under a surface", and they answered each other's writes until both ran out of
  repairs (the user's log, 2026-11-22: "16 z-order repairs since the last user action were all undone;
  another program may be fighting for the same place" at 16:26:36 and 16:27:14, with no key pressed, while
  another session's `--check startup` ran); during Show Desktop both lifted, for the same place.
- **[S-15873]** **Show Desktop does not see a render's window** (the owner, 2026-11-22: "the hidden themia ui
  tests appear when doing win+d"). A render draws in an ordinary window parked at -32000,-32000 and shown
  without activation. Show Desktop minimised it with the applications, and bringing them back restored it
  onto the screen: -32000,-32000 is where Windows itself parks a minimised window, so the place it was
  restored to was not one (read live: "Themia edit bar render" at -32000,-32000 1980x1470, minimised 14 ms
  after Win+D, at 0,0 1980x1470 on the primary display 44 ms after the second Win+D, and there until the
  render ended). From the start of a render process every top-level window it shows is taken out of what Show
  Desktop minimises (`OffDesktop.Enter`, from `App.OnLaunched` beside [S-15872]; one WinEvent hook on the
  process's own shown windows, so no render names it): it loses its minimise box and becomes a tool
  window that is never activated. Measured with six windows parked at -32000,-32000: Show Desktop minimised
  the two that had a minimise box, a never-activated tool window among them, and passed over the four that had
  none, as it passes over the real surfaces; the tool style is what keeps the window out of the taskbar,
  Alt+Tab and a sweep for applications on screen ([S-33a]). Its frame is not recalculated: the edit bar's
  pictures keep their sizes. Read live after it: the render's window at -32000,-32000 through Win+D and back,
  never minimised, never on a display.
- **[S-15874]** **The live pass of Show Desktop** (2026-11-22; two displays at 150 %, Karpo's bars on both,
  the build of [S-15870]..[S-15873] installed; every top-level window's place, state and rectangle read every
  10 ms while the keys were sent). Before: after Win+D both of Karpo's bars lay under
  `Progman` for the whole Show Desktop (3525 ms of 3525), and on the second Win+D both surfaces lay under it
  for 24 to 28 ms with three windows to restore; with five more windows open the log took [S-34d]'s warning
  72 ms after the second Win+D. After, over Win+D and back four times, Win+M and Win+Shift+M, and
  `Shell.Application.ToggleDesktop` twice (what Karpo's Show desktop control calls), once alone and once with
  an edit bar render and a `--check startup --twice` running: the surfaces under the desktop window 0 ms
  (they stay directly above it while the windows come back, the restored ones over them), a surface over a
  bar of Karpo's 0 ms, Karpo's bars under the desktop window 0 ms at the 10 ms reading (Karpo §714 puts them
  back within one), the render's and the check's windows never minimised and never on a display, the check
  ending "every card at rest", and no line in the log. Not driven: a pointer click on Karpo's control or on a
  widget during Show Desktop (the pass sends keys only).

### The desktop over the windows

(The owner, 2027-01-02, of Stardock's Fences: one key shows what is on the desktop over whatever is open, and puts it back.)

- **[S-25085]** **One key shows the widgets, fences and icons of every display over all open windows**, each display's view as it is, and the
  same key puts them back; no window is moved or minimised. **Show over windows** in the desktop's own menu does it too, **Back behind
  windows** in its place meanwhile. What works on the desktop works there, for it is the desktop: clicks, scrolling, typing in a note,
  search, another view, opening. The view bar has no line for it: it holds views alone. What a double-click hid ([S-24969]) is shown
  meanwhile and hidden again after. Widgets draw what is true now right after the first frame ([S-23906]). Tests
  `DesktopPeekTests.S25085_`, `--check peek`.
- **[S-25086]** **The key** is General, Desktop's **Show the desktop over windows** (`AppPreferences.PeekKey`): **Win+Shift+W** at first, or
  Win+Shift+D, Win+Ctrl+W, Win+F9, Ctrl+Alt+D, or Off. Fences' Win+Space is Windows' own for the keyboard language; Win+Shift+W is in no
  list of Microsoft's (read 2027-01-02) and stands beside Ctrl+Alt+W ([S-65]). It is registered with `RegisterHotKey`, never hooked: another
  program that has it keeps it, the settings say so under the line (and explain nothing there, [S-20313]), and it is asked for again when the settings open. **A short press** leaves
  the desktop up; **held 0.4 s or longer** it goes as the key is let go. Windows tells of no release, so the key's state is looked at every
  25 ms while it is down, and never otherwise: a release cannot be missed. Tests `DesktopPeekTests.S25086_`, `SettingsMenuTests.S25086_`.
- **[S-25087]** **The surfaces themselves are raised** (`DesktopZOrder.ShowOver`), not a second set of windows: nothing has to be built or
  kept in step, nothing is kept ready while unused, and the first frame is a z-order change away. They go to the top of the always-on-top band by
  the one placement that [S-33g] lets through, and every other order for them is refused meanwhile. Two limits stay: the surface is clipped to the
  work area ([S-21]), so the taskbar is free, and a taskbar that hides itself stays above the surface, or the pointer could not call it
  (`ZOrderPolicy.PeekUnder`). Show Desktop meanwhile changes nothing for a raised surface; put back, it goes where [S-33f] or the anchor
  wants it. **Behind the widgets lies the theme's plain ground at 80 %**, so that a transparent widget's text reads over any window, in
  the light theme and the dark. Never a blur: it would be computed again for a whole display with each frame of each window below it.
  Tests `DesktopPeekTests.S25087_`, `--check peek`.
- **[S-25088]** **What ends it**: the key, Escape (after a text box, a menu or a selected widget took it for itself), a click on the
  empty desktop beside the widgets, the menu's line, something opened from it, an app's window in front whoever brought it, and edit mode:
  the desktop is arranged where it is. The taskbar, Start, Search and Alt+Tab do not; the app chosen there does. **The keyboard goes back to the
  window that had it**, unless another window came or is coming, that window was minimised, or it stands on another virtual desktop, where
  Windows would take the user along. Where Windows refuses Themia the keyboard the desktop is shown all the same. Tests
  `DesktopPeekTests.S25088_`, `--check peek`.
- **[S-25089]** **Nothing stays on top by accident.** It ends as well when a display comes, goes, changes or goes dark, when the session is
  locked, the PC wakes, Explorer restarts, a presentation begins or every display is paused ([S-928]). Always on top is a property of
  the windows, which end with the process. Over a game that has the screen to itself (`QUERY_USER_NOTIFICATION_STATE`'s running Direct3D
  full screen) the key does nothing, nor while the session is locked, nor in edit mode. An app without a border that fills the display is a window
  as any other; with Pause during full-screen apps on, its display is paused and stays so. An elevated window in front changes
  nothing: Windows delivers a registered key over it, and with the key the right to take the keyboard. Test `--check peek`.

Needs a manual pass on the live desktop: the key itself, short and held, over an elevated window and a full-screen video; a file dragged
from the desktop to a window after the key was let go; another virtual desktop; a taskbar that hides itself; the lock screen.

## Desktop integration and suspend (WP3)

Game mode, Windows' desktop icons, the click clean-up a non-activating surface needs, and start with
Windows for both installs. Rules in `Themia.Core/Shell/{GameMode,DesktopIconRules,AutostartRules,
ShellClickRules}.cs` (tests `DesktopIntegrationTests`); Win32 in `Interop/{UserNotificationState,
FullscreenWatch,DesktopIcons,DesktopFolderView,ShellClicks}.cs`; host in `Services/AppHost.Suspend.cs`,
`Services/Autostart.cs`; surface in `Shell/DesktopWindow.Integration.cs`; lines in Core
`Settings/SettingsMenu.General.cs`.

- **[S-920]** Game mode (the settings menu's "Pause during full-screen apps", [S-3525], off by default, original
  `game_mode.rs`/`gameMode.ts`): **a display's widgets are paused while a full-screen app covers that display** (a game, exclusive
  or borderless, a video, a slide show), or while presentation settings are on, and resumed when neither holds. One pure decision
  (`GameMode.AppOver`, `GameMode.Paused`) from a fresh read of every window on screen on every check. The line says "Paused now" at
  its end while a display is paused.
- **[S-23640]** **Judged by the windows, display by display** (owner, 2026-12-25: "pause during full screen apps toggle does not
  work properly"). It was Windows' one answer about the window in front (`QUNS_BUSY`), for every display at once: a video on one
  display took the widgets off the other, a click on the other display brought all of them back under the video still playing, and
  the answer, asked at the very event the shell itself was still working on, had no second event when it came late. Now the
  windows are walked from the top (`FullScreenApps.Read`): the first app window that reaches every edge of a display covers it,
  whether it is in front or not and whatever ordinary window lies over it. No full-screen app: a window minimised, hidden or cloaked
  (another virtual desktop's), one of this process's, the shell's (Start, Search, Task View, Alt+Tab, the lock screen; File Explorer's
  own windows are apps), a click-through, tool or never-active overlay, and a **maximised window with a title bar** even where it
  covers the whole display (no taskbar there, or one that hides itself). Tests `DesktopIntegrationTests.S23640_`, `S920_`.
- **[S-24871]** **A screenshot is no full-screen app** (issue 120: "taking a screenshot triggers the fullscreen game mode and hides the UI"): the picker of a
  screenshot tool lies over the whole display, so its windows never count, told by their program (`GameMode.IsCaptureProgram`: Windows' Snipping Tool,
  ShareX, Greenshot, Lightshot, Flameshot, PicPick, PixPin, Snagit). Tests `DesktopIntegrationTests.S24871_`. By hand: Win+Shift+S with the switch on.
- **[S-921]** Switching it off resumes at once; off, no hook, window or check exists at all.
- **[S-24773]** The switch changes the state as every line of the page does, so the page shows it at once (owner, 2026-12-29: "it hangs and the toggle button does not get pressed": a way of
  its own changed the setting and drew nothing). Test `SettingsMenuTests.S24773_`.
- **[S-922]** Themia's own windows never pause anything: an edit-mode surface spans its display.
- **[S-923]** Fail open: windows that could not be read, or an unknown state, pause nothing.
- **[S-924]** Start, Search, the taskbar, Alt+Tab or a window opened over a game change nothing: the game still covers the display, so
  opening Start over it does not rebuild every widget.
- **[S-925]** Presentation settings (`SHQueryUserNotificationState`, asked for that alone) pause every display, whatever is on it; the
  lock screen hides the answer, so what held before holds (`GameMode.Presenting`).
- **[S-926]** The desktop raised over a full-screen app (Show Desktop) resumes: the walk ends at a desktop window that covers the display.
- **[S-927]** Event-driven, no polling (the original polled every 2 s): out-of-context WinEvents for the foreground, windows minimised and
  restored, a window shown over a display, the top-level z-order, and cloaking; a hidden top-level window hears the shell hook
  (`HSHELL_WINDOWCREATED`/`WINDOWDESTROYED`/`WINDOWACTIVATED`/`RUDEAPPACTIVATED`/`MONITORCHANGED`); the host adds the end of a display
  pass, the session unlocked and the PC resumed. Each event only queues one coalesced low-priority
  check. A surface is judged before it is first shown, so an autostart under
  a running game never flashes the widgets.
- **[S-23642]** **Full screen where it stands is heard of the window itself**: `EVENT_OBJECT_LOCATIONCHANGE` on the threads of the window in
  front, the topmost app on each display and the full-screen apps (`FullscreenWatch.Follow`), and only a move that covers a display, or
  of a window that did, asks for a check; dragging any other window asks for none. The same threads tell of a full-screen app's end
  (`EVENT_OBJECT_DESTROY`, `HIDE`: closed or crashed while another window has the foreground), and of the raised desktop going away over one ([S-926]).
- **[S-24261]** **A paused display says so where one can see it** (owner, 2026-12-26: "when themia is paused during fullscreen apps it should
  show something for that on the screen, otherwise it looks to people as if themia crashed or is bugging out"). A pause is a display's own
  ([S-23640]), so a paused one is nearly always behind the app that paused it, and nothing is drawn there. In two cases its empty desktop is in
  sight: Windows' presentation settings, which pause displays nothing covers ([S-925]), and a full-screen app one sees through (a layered window
  that is not opaque: a drawing tool, an overlay; `DesktopZOrder.LetsThrough`). There a small pill stands at the top of the display (`PausePill`: the
  pause mark and "Widgets are paused while you present" or "… while an app is full screen"), on the desktop, under every app, and goes with the pause. The rule is
  `GameMode.Sign`. The surface is cut to the pill, takes no press and draws nothing after it; the widgets are taken down as in any pause ([S-928]) and
  the ticker rests. Tests `DesktopIntegrationTests.S24261_`; `--check full-screen` shows both and writes `<out>.paused-<why>.png`.
- **[S-928]** Pausing = leave edit mode, then the surface of that display detaches its widgets (each widget
  already stops its timers, samplers, feeds and watchers on detach, and the shared services go idle
  with their last subscriber), leaves the z-order controller and hides. With every display paused the controller's hooks come
  out (it catches up on resume, [S-34a]) and the shared ticker rests. A surface the display pass
  builds under a full-screen app starts paused. Screen time keeps recording on purpose ([S-459]: the game
  is what it counts), and alarms ring ([S-4623], a service of their own).
- **[S-23641]** **A timer the user has running runs on** (`IWidgetKeepsTime`): the pomodoro counts in its view ([S-150]), so a pause used to
  end it without a sound, back at its first phase afterwards. While it runs its card alone stays attached on the hidden surface, its phases still ring, and the
  ticker does not rest. The stopwatch, a focus session and an alarm keep their time outside their view and need nothing.
- **[S-929]** Resuming re-tracks and shows the surface, rebuilds its widgets from the state (each
  fires at once, so nothing shows pre-game data), wakes the ticker and requests a display pass for
  any mode or monitor change the game made.
- **[S-23644]** `python scripts/own-desktop.py <log> 180 Themia.exe --check full-screen <out.txt>` drives all of it on a desktop of its own: a real
  host, two stand-in displays and another process's windows that go full screen, leave it, minimise, close and crash; it refuses to run
  on the user's desktop. What it cannot show: a real exclusive Direct3D game, the shell's own windows, real virtual desktops.
- **[S-20082]** One surface that throws while it is paused or resumed is logged and the others follow: a resume cut
  short left the rest hidden for good, not even switching off brought them back.
- **[S-20083]** **Every pause names itself in the log** (the owner, 2026-12-22: "pause during full screen apps is off
  but sometimes themia pauses regardless"): `PauseLog` (Core `Shell/PauseLog.cs`), scope `pause`, writes one line when a
  reason begins ("pause began: <reason>: <what was judged>") and one when it ends ("pause ended: …"), however often it
  is reported in between: `FullScreen` (per display: the covering window's size and whether it is always on top, or presentation settings;
  never its title, class or program, which are private), `SafeMode` ([S-890]), `Cloaked` ([S-34], per surface, with DWM's reason) and `DisplayGone`
  ([S-844], per display) and `StoodDown` ([S-20088], per surface). Warnings, because the installed build records nothing lower ([S-981]). With the switch off
  `FullScreen` cannot begin ([S-921]). Test `DesktopIntegrationTests.S20083_`.
- **[S-20084]** The shared ticker says when it woke 5 s or more after it was due (`TickSchedule.Late`, scope `ticker`):
  every widget stood still for that long with no reason of Themia's own (the PC slept, or the UI thread was busy or got
  no time). Measured on the milliseconds since the PC started, so a clock set by hand is no pause; a ticker game mode
  holds is not late. Test `TickScheduleTests.S20084_`.
- **[S-930]** Explorer's desktop view is found for the session hide ([S-5503]) by looking it up on every use, never
  cached. Themia never sends the shell's "Show desktop icons" command (`WM_COMMAND 0x7402`) and never writes Windows' setting ([S-5505]).
- **[S-931]** Whether the desktop's icons show is the icon list's own `WS_VISIBLE` bit, not `IsWindowVisible` ([S-5503]).
- **[S-933]** Start with Windows, picked by package identity: unpackaged → `HKCU\…\Run\Themia`;
  packaged (MSIX) → the manifest's startup task, id `ThemiaStartup` (`Package.appxmanifest` declares
  `desktop:StartupTask TaskId="ThemiaStartup" Enabled="true"`: on from a new install, owner, 2026-12-29: "autostart by default"; an install that has the task already keeps what Windows holds for it). One switch, same states and advice.
- **[S-934]** The Run value is `"<exe>" --autostart`; a startup-task activation counts the same.
  `Autostart.LaunchSource` tells a sign-in launch from a manual one (read once in `App.OnLaunched`).
- **[S-935]** A change that did not take says what to do (original AS-04/05): a note under the
  settings menu's Start with Windows line ([S-3525]; Windows switched it off → Settings › Apps › Startup; policy; access denied; other), with the
  raw error in small print under the advice, never alone. The switch stays clickable and shows what
  was reached.
- **[S-936]** "On" means it will actually run (original AS-07): the Run value must launch this
  executable (a stale path is off) and Windows' own switch (`Explorer\StartupApproved\Run`, low bit
  of the first byte = disabled) must allow it. Turning it on from Themia removes that record, the
  user's newest choice winning. Read fresh each time the settings menu opens; `Preferences.RunAtStartup` is a first-paint cache.
- **[S-937]** Packaged states map from `StartupTaskState`; "disabled by user" can only be undone in
  Windows (advice says where), policy states are reported as such, unknown values read as unknown.
- **[S-938]** Click clean-up (original `dismiss_start_menu_if_open`, `dismiss_context_menu_if_open`,
  `clear_desktop_selection`): every press on a surface (handled or not), outside edit mode, sends one
  Escape when Start/Search (a `CoreWindow` of StartMenuExperienceHost/SearchHost/SearchApp) has the
  foreground or a shell context menu (`#32768`, or the Windows 11 menu's popup owned by
  explorer.exe) is open; in edit mode the press activates the surface and Windows closes them itself.
  Every press also clears the desktop's icon selection, off the UI thread and single-flight: a
  bounded `LVM_GETSELECTEDCOUNT` first, then — only if something is selected — the desktop's
  `IShellView::SelectItem(null, SVSI_DESELECTOTHERS)` through `IShellWindows` (not the original's
  `WriteProcessMemory` into Explorer, which security software flags as injection).

Not ported: the original's corner "paused" pill (the surfaces are hidden while suspended; the
General row shows "Paused now"); the Scheduled-Task autostart and its probe (AS-01/06: by decision
the unpackaged build keeps the Run entry, the packaged build uses its startup task); the pre-0.15
desktop-icon repair (DI-06, no backwards compatibility); suspending on session lock (not game mode).

## Shell hooks (PA)

The card hooks widgets use. Rules in Core `LeaseKeyRouting`, `WidgetClipboard`/`WidgetTransfer`; carried out by
`WidgetCard` and `DesktopWindow.Layout.cs` / `.Input.cs`.

- **[S-860]** Lease keys reach the holder **first**: the surface listens to the tunnelling
  `PreviewKeyDown` and offers the key to the leased view before any control inside its card. A
  `ScrollViewer` handles arrows, Page Up/Down and Home/End in the bubbling pass, so the old
  bubble-only handler never saw them and list navigation was dead in every scrolling list. A key the
  view does not use carries on to the focused control. While a text editor has focus every key but
  Escape is still the box's ([S-804]); Escape ends the lease in the bubble, after a box that clears
  on Escape had it.
- **[S-873]** `IWidgetSurface.SetHidden(bool)`: the card stops drawing its fill, border and content,
  so the wallpaper shows there; the view stays attached so it can show itself again. Edit mode always
  draws it, as it is when it shows (owner, 2026-11-21, of the now-playing parts hidden while nothing plays: "in edit
  mode they should appear normally though"; it was drawn at half opacity before). Not persisted. (For Music's
  hide-when-idle.)
- **[S-874]** Bring to front / Send to back on every widget's card menu (disabled when it already
  is). The order is the view's widget list, persisted with it, and it is the paint order, applied
  through `Canvas.ZIndex` — nothing is removed and re-inserted in the tree.

Not live-verified: lease key routing in the real surface.

## Folder: the file browser (FOLDER)

The widget is a module of its own (`src/Widgets/Themia.Widget.Folder`, its SPEC.md). Here: the file
services it reads through `IWidgetHost` (`FileIcons`, `FileClipboard`, `Folders`, `FileOps`, `ExplorerMenus`;
`Services/Files/{DragDropInterop,FileClipboard,ShellFileOps,ShellContextMenu,ShellNewTemplates,FolderWatch,
FileIcons,GitStatus,ZipFiles,OpenWithApps,HostFileServices}.cs`, `Services/FolderListing.cs`), reusable by
the desktop icon, Recent files and the shell, and the shared rules (the SDK's `FolderBadges`, `FolderFormatting`,
`FolderPath`, `Files/{FileDrops,FileNames}`; Core's `Files/{DropFiles,FileDescriptors}`). Tests:
`FolderBrowserTests` (+ `FolderFormattingTests`, `FolderPathTests`); the module host's `FolderHostTests`.

- [S-1320], [S-1323], [S-6411], [S-1326], [S-1993], [S-1328], [S-6412], [S-6413], [S-6414], [S-6415], [S-6416], [S-6417], [S-6418], [S-6419], [S-1334], [S-1335], [S-1339], [S-4120], [S-4121], [S-4122], [S-4123]: moved with the Folder widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Folder/`).
- **[S-1321]** The header search (orig. S-21, S-50): comma-separated keywords, OR, case-insensitive substring; it is the
  only filter (the stored keyword filter is gone, [S-4121]). Names hide the extension unless `ShowExtensions` (folders and
  dot-files keep theirs). Folders always come first, as in Explorer. Sort and search re-draw what is in hand; only the
  path re-reads the disk.
- **[S-1322]** Details columns: Size, Modified, Type (shell type name, `SHGetFileInfo`, cached per extension), Cloud, Git,
  Items (folder entry count, counted off-thread up to 1000, shown "999+"). Shown in the user's order while each fits beside
  a 120 DIP name; the first that does not fit ends the row. The cells are the Row block's ([S-6711], `RowBlock.Cells`):
  Body, secondary, 12 apart, at widths for their worst case in Body (Size 72, Modified 96, Type 120, Items 80, Git 24,
  Cloud one 16 glyph); the titles a Caption line over them. Header click sorts Name/Size/Modified (again = reverse, saved);
  the columns are chosen in the settings only ([S-1746]; the header has no menu of its own).
- **[S-1324]** Real shell icons (`IShellItemImageFactory`, shared per extension except exe/lnk/ico/url…, customised folders
  per path) and image thumbnails in Grid/Icons (`SIIGBF_THUMBNAILONLY`; never for cloud placeholders), at the family's
  icon sizes (16 in a row, 32 or 48 in a cell, [S-6704]). Caches bounded and shared; extraction serialised (orig. S-64).
  The cloud state from attributes (cloud-only / always kept / available) is the Cloud column's 16 glyph (secondary) and a
  line of the item's tooltip; no badge over the icon (it would be under the family's 16 and in the accent or a success
  green, [S-6706]; group G6 2026-10-29). "Always keep on this device" / "Free up space" set the pin bits.
- **[S-5175]** Icon and thumbnail caches (`LoadCache`) keep only what a load found: one load per key in flight, and a
  load that found nothing is asked again on the next render, never kept as "no icon" (orig. #4/#16: a transient
  extraction failure left a type's items as glyphs until restart).
- **[S-1325]** Git: only when a `.git` exists up the tree; `git --no-optional-locks status --porcelain=v1 --branch -z`
  off-thread, single-flight per repository; no git = no badge. The header's informing label "main ~2 ?3" (Caption,
  secondary; List/Details; the first part to give way, [S-6710]) and the Git column (file code; "•" for a folder with
  changes beneath).
- **[S-1327]** Selection is the desktop's, through the one item selection ([S-6620]..[S-6629]): click, Ctrl, Shift,
  a press on a selected item narrowing on release (a multi-item drag keeps it), background click clears, right-click,
  the band, the selection keys (Ctrl+arrows, Space/Ctrl+Space, Ctrl+A among them) and the look; the selection ends
  when the user goes elsewhere ([S-24250]). The widget's own keys via the lease (`IWidgetKeys`): Enter opens,
  Delete, F2, Menu, Ctrl+C/X/V (`WidgetKey.Copy/Cut/Paste`, Ctrl alone) and Explorer's other chords ([S-23743]; any other never
  reaches a widget),
  Backspace (`WidgetKey.Back`); Escape clears selection and focus. One click or two open by [S-24973]
  (Ctrl/Shift only select).
- **[S-1329]** The file clipboard is the real Windows one: the shell's data object (CF_HDROP, shell ID lists) plus
  `Preferred DropEffect` (Move for cut), `OleSetClipboard` + `OleFlushClipboard`. Paste reads CF_HDROP and the effect from any
  source (Explorer, other widgets); a cut-paste moves, then empties the clipboard. Cut items are dimmed while the clipboard
  sequence number is still the cut's.
- **[S-1330]** Shell operations through `IFileOperation` on one STA worker (undoable in Explorer; the shell's progress and
  conflict UI): copy, move, rename, and delete = **Recycle Bin only** (`FOFX_RECYCLEONDELETE|FOF_ALLOWUNDO|FOF_WANTNUKEWARNING`)
  after a confirmation flyout at the widget. The item menu is [S-6416]'s; Show more options is the shell's own
  `IContextMenu` (the owner window is subclassed for the menu's life so Send to / Open with fill in).
- **[S-1331]** Background menu ([S-6418]): New > Folder + ShellNew templates (NullFile/FileName/Data;
  Command entries skipped). New items get the next free
  "New folder (2)" name and start an in-place rename; rename edits the stem when extensions are hidden, validates Windows
  name rules and keeps the item selected.
- **[S-1332]** Drag out: XAML's own drag (`UIElement.StartDragAsync`), started inside the pointer handler with that
  event's pointer through the SDK's one helper (`ItemDrag.StartAsync`, [S-5549]) from the pressed row or tile; what
  follows the pointer is Explorer's ghost of the dragged items ([S-5564]: the pressed item's icon, up to two more stacked
  behind it, the count in a badge; the row or tile itself only while its icon is still a glyph); the paths are offered as storage items, handed out when a target asks, with copy, move
  and link allowed. A release before the start cancels it (`FolderGesture`'s generation). *(Until 2026-11-14 an OLE drag,
  `SHDoDragDrop`, posted after the pointer handler: a WinUI island keeps the pressed pointer, so that loop saw no mouse
  until the button was let go and the drag began at the release.)* Drop in: through the surface's OLE target ([S-1020]..[S-1024], `IWidgetDropTarget`): plain drop moves,
  Ctrl copies, into the folder row under the pointer (marked as a drop target, [S-6627]) or the folder on screen, carried out by that folder's
  shell drop target; a drag whose every item is already there or is the destination's ancestor is refused
  (`FileDrops.Pastable`, orig. `dropTarget.ts`). Virtual files (`FileGroupDescriptorW`, SDK layout 592 bytes / name at 72)
  are saved on paste, and on drop by the shell's target.
- **[S-1333]** `FolderWatch`: a `FileSystemWatcher` plus every in-app file operation's notice; events coalesce into one posted
  reload (no timers); a reload in flight is marked dirty and followed by exactly one more. No watcher (some shares): 5 s
  timer, else the 30 s backstop. Disposed exactly once (orig. S-63).
- **[S-1336]** Tests use made-up paths and byte buffers only; no test touches a real file.

Needs live verification: drag in/out with
Explorer and Outlook, Show more options submenus, clipboard interop both ways, Recycle Bin and the nuke warning on a share,
OneDrive pin states, lease delivery of Ctrl chords, multi-monitor.

## Desktop surface drops (WP10-SURFACE)

Original: `src-tauri/src/drag_drop/drop_target.rs` (one OLE target per window, drops off any widget
zone copied or moved to the Desktop folder), `src/nativeDragDrop.ts` (zone router), folder S-13/S-53/S-54,
shortcut S-28..S-34.

- **[S-1020]** Who takes a drop (`SurfaceDrops.Route`): over a widget whose view implements
  `IWidgetDropTarget` (Folder, a desktop icon), that view, **outside edit mode only**; over any other widget or
  the surface's own controls (toolbar, view bar, notices), nobody: the no-drop cursor, never a hand-on
  to the desktop behind the widget. Bare surface is the desktop. What the drag carries decides nothing here: the folder's
  own target is asked ([S-23740]). The view hit is the card under
  the pointer. One case goes before every route: the desktop's own drag of its icons over empty desktop,
  or over one of the dragged icons themselves, moves the icons, whatever it carries ([S-5546],
  `DesktopCommands.MovesIcons`).
- **[S-1021]** Where a drop can land follows the hit region ([S-851]): the surface is its display's
  whole work area, in edit mode and outside it, so a drag anywhere over the desktop is the surface's.
  Between widgets it is over bare desktop and goes to the user's Desktop folder through the shell's
  own drop target ([S-1020], [S-1022]), with the desktop's icons shown or not ([S-5506]). One OLE drop target
  per surface, registered on the window **and every child window** (WinUI's content bridge and input
  site), replacing any target already there, so XAML's drag events never compete: it is the one drop
  path. Revoked before the window closes; a drag in flight is left first. Tests `SurfaceDropTests.S1021_`.
- **[S-1022]** Drops into a folder go through **that folder's own shell drop target**
  (`IShellItem::BindToHandler(BHID_SFUIObject)`), entered afresh whenever the folder under the pointer
  changes: the shell copies, moves or links with Explorer's conflict and progress UI, the source's
  optimized-move handshake (so Explorer never deletes what was moved), virtual files (Outlook
  attachments), links (`.url`), Start-menu apps, and a right-button drag's Move here / Copy here menu.
  Bare surface forwards to the Desktop folder (wherever it is redirected) with the user's own keys, so
  it does exactly what dropping on the desktop would (move on one volume, copy across; what is on the desktop already is only
  placed, [S-24490]) — deliberately
  not the original's always-move, so edit mode and normal mode agree. The drag (`WidgetDrag`) holds
  the data object for its life and reads it once on entry: paths, virtual-file names, links (only
  when no file came with it), shell items. **A drag one of our own views started** ([S-5549], [S-1332];
  `ItemDrag.Running`) is never read from its data object: that object hands out its files only when
  asked, by the UI thread, which is the thread waiting inside the drop target. What it carries is its
  offer (`ItemDragOffer.Paths`), and what a folder's shell target is handed is the shell's own data
  object for those paths, made when first forwarded; the source's object only takes the caption.
- **[S-1023]** A view can force an effect: `SurfaceDrops.KeysFor` turns Move/Copy/Link into Explorer's
  Shift / Ctrl / Ctrl+Shift for the shell target, keeping the mouse buttons and dropping Alt. Folder
  forces its own rule ([S-1332]: plain drop moves, Ctrl copies, virtual files copy) and answers None
  when every item is already there or is the destination's ancestor (`FileDrops.Pastable`).
- **[S-24783]** A shell target is hovered with the button the drag is held by, also in the hover right before the drop, when OLE
  reports none any more (`SurfaceDrops.Hovering`): Windows 10's folder target takes a last hover without a button for a right drag
  and opened its "Copy here / Move here" menu on a plain drop; Windows 11's does not mind (found by `--check desk-files` on build
  20348, 2026-12-29).
- **[S-1024]** Feedback: the effect the taker answers is the cursor (a set shows its strongest:
  Move, Copy, Link); the shell's drag-image helper (`IDropTargetHelper`) keeps the source's thumbnail
  drawn over the surface; the caption beside it is a `DropDescription` in the shell's words — "Move
  to %1", "Copy to %1", "Create link in %1" with the place inserted (`WidgetDrag.Place`, set by the
  view; the Desktop's name on bare surface). Cleared when the drag leaves, is refused or drops, so it
  never lingers over another app. Folder rows also mark the folder a drop enters as a drop target ([S-6627]).
  A taker can answer with no mark at all (`DropFeedback.Plain`: `Bare`, the image `DROPIMAGE_NOIMAGE`, no
  caption): the desktop's own icons where they would only move ([S-5546]).
- **[S-1025]** Untrusted text payloads: a Chromium app's `file:///` lines (VS Code offers CF_HDROP
  and fails to render it) become paths with percent escapes decoded as UTF-8 bytes; only absolute
  local or UNC paths, each once. Wide text stops at its NUL.
- **[S-1026]** Debug: `Themia.exe --check drop <outDir>` exercises the plumbing off-screen with no
  input: the target on every window of a WinUI window, a shell data object read back as a drag, a
  forwarded hover, a folder switch and a drop into a scratch folder under `outDir` (the copy must
  arrive), the drag-image helper and the caption, and a drag of our own short of starting it: what its
  package offers (the marker; a file and a folder as storage items when asked; with no file the marker
  alone) and the surface's reading of it from its offer, forwarded as the shell's own data object.

Not ported: the original's own copy/rename to the Desktop folder (replaced by the shell's target,
above); the original's "copy/move" effect over widgets without drops (it showed a move cursor and did
nothing; now refused). Needs live verification: real drags from Explorer, Outlook, a browser, VS Code
and the Start menu onto Folder, a desktop icon of either source and bare edit-mode surface; the drag image and caption;
a right-button drag's menu; Escape mid-drag; multi-monitor and mixed DPI hit-testing.

## The desktop layer (DESKTOP)

Themia draws the whole desktop while it runs: Explorer's icons hidden for the session, and each of
the desktop's files, folders, shortcuts and shell items a widget on the grid, placed, moved and
removed like any widget, each on one view ([S-24950]; the user's decisions of 2026-10-29, and of
2026-11-14: Themia always owns the desktop, so the Windows' icons and Nothing modes and the
widget-tracing window mask went). Phase
D1 built the setting, the full-display surface, the session-only hide with its restore, the items
as widgets and their placement, and click, double-click and Enter; D2 the rest of Explorer's
desktop outside edit mode ([S-5540]..[S-5550], [S-5591]); D3 Themia's own lines in the background
menu, New ›'s rename, the keyboard after Win+D, displays that come and go, mixed DPI, UI Automation
and living beside other desktop programs ([S-5551]..[S-5575]). The icon widget's own look is
its module's `SPEC.md` (`src/Widgets/Themia.Widget.DesktopItem`, [S-5600]..[S-5699], [S-9500]..[S-9514]).

**One kind, two sources** (2026-11-14): the kind `shortcut` was merged into `desktopItem`, so every
desktop icon is one widget kind. A widget of it is a **desktop item** (a file, folder, link or shell
item of the desktop, by its key, made and removed by the reconcile) or an **own icon** (no key: what
the user points it at, [S-5600]). Outside edit mode both are used alike: one selection ([S-5540]), one
set of keys, one menu rule, one drag; what a command does to a selection that may mix both is
[S-5580]..[S-5587]. Where a line below says "item" of the selection, the keys or a gesture it means a
desktop icon of either source; the namespace, the reconcile, the known set, the landings and the
stand-ins are the desktop items' alone. A stored widget of the kind `shortcut` is an unknown kind and
is dropped at load, logged: no migration ([S-1050]).

Owning files: `Themia.Core/Desktop/*`, `Themia.Core/Shell/DesktopIconRules.cs`, `Themia.App/Interop/DesktopIcons.cs`,
`Themia.App/Interop/DesktopNamespace.cs`, `Themia.App/Services/AppHost.Desktop.cs`,
`Themia.App/Services/AppHost.DesktopDesk.cs`, `Themia.App/Services/AppHost.DesktopViews.cs`,
`Themia.App/Services/Files/DragDropInterop.Icons.cs`, `Themia.App/Shell/DesktopWindow.Desktop.cs`,
`Themia.App/Shell/DesktopWindow.Drop.cs`, `Themia.App/Shell/DesktopRoot.cs`, `Themia.Sdk/Files/DesktopItem.cs`
(`DesktopItemKeys`), `Themia.Sdk/Files/DesktopCommands.cs`, `Themia.Sdk/Files/DesktopRename.cs`,
`Themia.Sdk/Files/DesktopIconPixels.cs`, `Themia.Sdk/Widgets/DesktopCell.cs`, `Themia.Sdk/Widgets/SelectionLook.cs`,
`Themia.Sdk.WinUI/Modules/IDesktopItems.cs`. Tests: `DesktopLayerTests`, `DesktopParityTests`, `DesktopEdgeTests`,
`DesktopCommandsTests`, `DragGhostTests`, `DesktopGridTests`, `DesktopSortTests`, `DesktopViewTests` (Core), the
module's own.

- **[S-5500]** **Themia draws the desktop's icons** of both sources ([S-5506]) in place of Explorer's, which it hides for the session. A new
  state shows them on every display; whether a display does is its one switch ([S-24803]), never a preference of the whole app. Test
  `DesktopDefaultTests.S5500_S5594_S5595_`.
- **[S-5501]** **The surface covers the display**, always: every display's hit region is its whole
  work area, in edit mode and outside it ([S-21], [S-851]), so no
  click on empty desktop falls through to Explorer; empty desktop is Themia's (the press of
  [S-5502], the band, the background menu, drops, paste and F5). The taskbar stays Windows' (the
  region stops at the work area), and so does the wallpaper, drawn under the transparent surface.
- **[S-5502]** A press on empty desktop, outside edit mode, clears the item
  selection (Ctrl or Shift keep it, for the band, [S-5544]), ends a card's keyboard lease and gives
  the keys to the desktop's items ([S-5550]); a left press may become the band, the right button's
  release opens the desktop's background menu ([S-5548]).
- **[S-5503]** **Explorer's icons are hidden for the session only**, always while Themia runs,
  Themia hides the desktop's icon list window (the `SysListView32` of the shell's
  `SHELLDLL_DefView`: the shell's own `Progman`, `GetShellWindow`, else a `WorkerW` in between, a
  child of Progman on 24H2+ and top-level before, and only a view of the shell's process that has its
  icon list, `DesktopIconRules.ChooseView`; looked up on every use, never cached) with
  `ShowWindowAsync(SW_HIDE)`, never with the shell's
  toggle command, so Explorer's own setting (its desktop menu's View › Show desktop icons,
  `Explorer\Advanced\HideIcons`) and its check mark stay as the user left them, and an Explorer
  restart builds a list that shows the icons by itself. The hide is kept,
  event-driven: the list's own show event (`EVENT_OBJECT_SHOW/HIDE`, a WinEvent hook scoped to that
  one Explorer thread; the live state is the list's own `WS_VISIBLE` bit, not `IsWindowVisible`) hides
  it again, and on
  `TaskbarCreated` (Explorer restarted) the new list is found, hooked and hidden. A list shown again
  more than `DesktopIconRules.MaxRehides` (8) times since the hold began (at start, and anew for each
  new Explorer) is left
  shown, logged once: Themia never fights Explorer in a loop ([S-5575]). The hook answers the show of any
  icon list of that thread (by its class), not only the window found when it was installed: a list
  Explorer builds anew is looked up and hidden as the first was.
- **[S-5577]** **Back on the desktop, Themia's icons are back** (owner, 2026-12-11: "sometimes when moving
  the desktop icons around it looses focus of our application and then they look like the file explorer
  native items, this is somewhat alright, but if i go back onto the desktop it never changes back to the
  themia native look"): a press on Themia's desktop looks at the held list
  (`DesktopIcons.Look`, from `ShellClicks.OnSurfacePressed`); found shown, it is hidden again and hooked
  anew, the re-hide cap starting over (`DesktopIconRules.HideOnReturn`: the user came back, no loop),
  and a warning says so in the log with the list and the re-hides spent. Not reproduced when written:
  the cause of the show is not known, the log line is how the next one is told.
- **[S-5576]** To UI Automation the surface's root outside edit mode is the desktop's list: its children are
  the items in the desktop's order (each by its place in the set), then the rest as the tree has them
  (`DesktopAutomation.Order`), reordered in the list XAML hands over. A managed list handed back instead
  cannot cross to XAML (CsWinRT has no WinRT vector for it): every UI Automation client saw the list with
  no children at all, the cards, icons and their text gone from the tree (seen live 2026-11-15).
- **[S-5504]** **Restore.** Themia shows the list again (`ShowWindowAsync(SW_SHOWNA)`) on quit
  (the hook removed first, so the show is not answered with a hide) and from the last-chance
  handlers (an
  exception nothing caught off the UI thread, and process exit): one non-blocking call with no COM
  and no reply awaited, safe while the process goes down. It shows the list only when the list is
  hidden and Windows' own setting says shown (`HideIcons` not 1, no `NoDesktop` policy): it never
  shows icons the user hid in Windows (`DesktopIconRules.Restore`). A process killed outright
  cannot restore: the icons stay hidden until Themia quits after its next start, Explorer restarts or the user
  signs out, and nothing persisted has changed.
- **[S-5505]** **Themia never writes Windows' setting**: it never sends the shell's "Show desktop
  icons" command and never touches `HideIcons`. *(Retired 2026-11-14: the one send, on the pick of
  Windows' icons while Windows hid them, went with that mode; with it [S-930], [S-931], [S-939].)*
- **[S-5506]** **Every icon, of both sources** (they are one kind), has its card on its view, drawn or not ([S-24803]);
  the namespace is read and watched from the start ([S-5510], [S-5511]), and what arrives on the desktop
  (a drop, a paste, New ›) is laid out where it was expected ([S-5591]).
- **[S-5510]** **The items are the shell's desktop namespace**: the desktop root's own
  `IShellFolder` enumeration (`SHGetDesktopFolder`, `EnumObjects` with folders and non-folders),
  which merges the user's and the Public desktop and lists the shell items Windows' desktop-icon
  settings show (This PC, the Recycle Bin, the user's folder, Network, Control Panel): exactly what
  Explorer's desktop lists, nothing Themia decides. Each is a `DesktopItem`: its **key**, the
  shell's parsing name relative to the desktop (a full path for a file, `::{CLSID}` for a shell
  item, `DesktopItemKeys`), its name as Explorer shows it (`SHGDN_NORMAL`: no `.lnk`, extensions as
  Explorer's setting says) and its kind (file, folder, shortcut, shell item). Hidden items are listed
  as Explorer's own settings say ([S-5547]). Read off the UI thread (a COM worker); a failed read keeps the last listing, is
  logged, and is never taken as "every item gone".
- **[S-5511]** **Kept current by the shell's change notifications**, never a poll:
  `SHChangeNotifyRegister` (shell and interrupt level, new delivery) on the desktop root and on both
  desktop folders (one registration per folder: a call naming more crashes in windows.storage on
  build 26300), for items created, deleted, renamed, updated, their attributes and the shell's
  icons, posted to the command window. A burst is coalesced without a timer (one re-read queued
  while one is pending, as [S-1333]); a rename's old and new keys are kept for [S-5520]. Registered
  at start, dropped on quit.
- **[S-5512]** An item's icon is the shell's as Explorer's list draws it: the system image list's
  image (the extra-large list at up to 48 pixels, the jumbo list above; a file's thumbnail in its place, [S-23741]) with the item's overlay
  (a share, a sync engine's state) composed by the image list itself, extracted off the UI thread
  one at a time with every other icon ([S-1324]) and cached per item and size. **Never the shortcut
  arrow** (owner, 2026-12-17, WR-104: "dont show the shortcut icon on the bottom left in any of the
  views"): in every icon layout and wherever a desktop icon is drawn (the desktop, a fence, the
  Add icon's page, a move's or a drag's picture, all of them this one image). The overlay the
  shell gives is composed unless it is the system's link overlay (`SHGetIconOverlayIndex` with
  `IDO_SHGIOI_LINK`, the shell's own 2 if it does not answer; the rule `DesktopIconOverlay`); no
  overlay is made up for an item. A key the shell cannot parse any more (a moment before its
  removal, a preview) gets its type's icon from its name, with no overlay. Tests
  `DesktopEdgeTests.S5512_`.
- **[S-5520]** **Reconcile** (`DesktopReconcile.Plan`, pure): after each read, the listing, the
  known set ([S-5522]) and every view's widgets of desktop items (a config with a key; **an own icon,
  which has none, is never created, rewritten or removed by it**) give the changes, applied as one mutation that
  is not an undo step (the history is rebased: the disk changed, not the arrangement). In order:
  (1) a rename heard from the notifications rewrites the item's key where its icon is, keeping its place (a save that renames files
  about: [S-24956]); (2) an item no longer listed (deleted, moved or renamed away) loses its icon; (3) an item not in the known set is
  new and gets one icon, on one view ([S-24952]), at its next free cell ([S-5521]) or at the drop
  point ([S-5591]); (4) a known item no view has gets its icon back ([S-24954]); (5) the known set becomes the listing. It runs after
  each read and after an undo or redo (which may bring back a widget whose item has gone), only
  while a listing is held. A rename made while Themia was not running reads as a removal and an
  arrival. Nothing in the reconcile touches a file.
- **[S-5521]** **The first free spot** (`DesktopGrid.FirstFree`, through `DesktopGrid.Arrive`, [S-11876]): an icon's
  box ([S-11875]) on the widget grid from the work area's top-left corner one grid cell in ([S-11888]), **in reading
  order** (each grid row from the top, along it from the left), the box whole inside the work area, overlapping no
  widget and no icon of the view. A view with no free spot takes it at the last one ([S-24801]). With the view's icon grid on it is
  the first free cell, down the columns ([S-25102]).
  New items of one read take spots in `DesktopItemOrder` (shell items first, then folders, then files, each by name
  ignoring case), never two in one.
- **[S-5522]** The known set is `desktop.known` in the state document: the keys of every item the
  reconcile has seen. Load keeps it a list of distinct (case-insensitive), non-empty keys of at
  most `DesktopItemKeys.MaxLength` characters, dropping the rest loudly. In a new state
  it is empty, so every item arrives.
- **[S-5523]** **An icon of one's own** is offered in Add icon: the **Shortcut**, which waits for its target ([S-9511]), and the things of this PC
  ([S-23460]). The desktop's files are not: each has its icon already, on one view ([S-24950]), and Find icon goes to it ([S-24959]).
- **[S-24950]** **An icon is on one view** (owner, 2027-01-02: "right now we show every icon on every view and then you can only hide all icons from
  the view or none. i think it would be better if we add as rule that an icon can only appear in one view"; until then, from 2026-12-29,
  every view showed every item). Every item of the desktop has one icon, on one view, free or in a fence of that view; a view that two
  displays show has it on both, for it is the same view. Where an item is at home is where its icon is: nothing else is stored.
  `DesktopHomes` compares the icons before and after every change, as `EveryView` does ([S-24620]), so no command has to keep the rule. A display that goes,
  comes back or becomes the main one moves no icon. An own icon ([S-5600]) is a widget of the view it was placed on, as ever. Tests `DesktopHomesTests.S24950_`,
  `DesktopLayerTests.S24950_`; `--check editmode` (a display gone twice and back).
- **[S-24951]** **Moving**: an icon that joins a view in a change, however, leaves the one it was on and its fence there, in the same undo step
  (`DesktopHomes.Follow`): dragged to another display, several at once, moved or pasted in edit mode, dropped from Explorer's desktop folder, put into a fence. It
  moves as itself, with what was set on it (`DesktopViews.Take`). Copied and pasted on another view it moves too, for it cannot be on both. **A fence moved to
  another view takes its icons with it** (`DesktopFences.Carried`). An undo that brings an icon back to a view takes it off the one it went to since. Tests `DesktopHomesTests.S24951_`, `WidgetTransferTests.S24951_`,
  `OneViewTests.S24951_`.
- **[S-24952]** **Where a new file appears**: on the view open on the main display (the owner's rule), whether it came while Themia ran or while it was closed. With
  Themia off there, or its icons switched off ([S-24803]), on the next display that shows icons, so a new file is never put where nobody sees it; where none shows them, on the main display's view after all
  (`DesktopViews.ForArrivals`). A drop, a paste and New › say their own place ([S-5591]). Tests `DesktopHomesTests.S24952_`.
- **[S-24953]** **A fence takes by its rules from every view**: a new file goes to the first fence whose rules match it ([S-13004]), those of the view it appears on first, then those of
  the other views in their order (`DesktopFences.Route`). A collecting fence ([S-13022]) takes the free icons its rules name from other views too, never one that
  a fence there holds: **fences own their icons**, so where two views have a fence that wants the same file, the one that has it keeps it, and only what none
  has goes to the first in the views' order. A fence of all items ([S-24808]) takes from its own view alone: it would empty every other. Tests `DesktopHomesTests.S24953_`.
- **[S-24954]** **Deleting a view never hides an icon**: in the change that deletes it, its icons, free ones and its fences', go to the view that takes its place on the display
  that showed it (the main one first; shown on none: the view new files appear on), into a fence there that takes them by its rules, else where
  they stood or at the free spot nearest. They are the same icons, and Ctrl+Z gives the view back with them. The view's other widgets go with it, own icons too. The same for any item no view has any more: back where it was while its view
  is there. In the very change that left it out (`DesktopReconcile.Fill`, `AppHost.FillViews`); nothing before the desktop was read, or while a display's metrics have not
  settled ([S-854]). Tests `DesktopHomesTests.S24954_`, `OneViewTests.S24954_`.
- **[S-24955]** **A copy has no file**: a duplicated view ([S-900]) and a fence pasted as a copy come with their widgets, own icons, looks and rules, and none of the desktop's files, whose one
  icon stays where it is (`ViewOps.Duplicate`, `DesktopFences.Rekey`). A view just added starts without them ([S-24394]). Tests `DesktopHomesTests.S24955_`, `NewViewsTests.S24394_`.
- **[S-24956]** **A file that is saved keeps its icon's place.** Many programs save by writing another file and renaming it into the old one's place, and the desktop may be read at any moment of it. A file gone in one read and back in a later one gets its icon back
  on its view, at its place, in its fence at the same point of the order, with what was set on it (`DesktopReturns`); a rename of a file that is still there under
  its name, or onto one whose icon is there or waited for, renames no icon. What waits ends at the user's next press on the desktop, never by a clock, and a file deleted here is not waited for. Tests `DesktopHomesTests.S24956_`.
- **[S-24957]** **A layout of before** (every icon on every view) is brought over once, when the displays have settled and the desktop was read: an icon stays in its fence, the
  one on the main display's view before others in the views' order; one in no fence stays on the main display's view. **The layout is kept first**, as
  a backup "Before an update" ([S-24985]) that General, Data restores; where that cannot be written nothing is changed and it is tried again at the next read of the desktop. No undo step; a
  notice says it. Nothing marks it done: it is done when no item is on two views, so one cut short is done again. An imported layout is brought over in the
  import, a restored backup in the restore, which keep the one of before themselves ([S-497], [S-24988]). Tests `DesktopHomesTests.S24957_`, `OneViewTests.S24957_`, against a file 2.5.0 wrote.
- **[S-24958]** **Move to view ›** in the icon menu ([S-5582]), before Edit mode, for one icon or several, files and own icons, while there is another view: the views by name and
  icon, without the one that has all of them already. Each leaves its fence and goes to where it stood, or the free spot nearest it; one a fence held to
  the first free spot; into a fence there that collects it ([S-13022]). One undo step, with a notice that takes it back ("Moved to Work"). A display that shows that view with its icons switched off, and no other does,
  shows them again ([S-24804]). In edit mode an icon is moved as every widget is: dragged, or cut and pasted. Tests `DesktopCommandsTests.S24958_`, `OneViewTests.S24958_`; `--check desk-files --part views`.
- **[S-24959]** **Find icon**: the search over every view's icons, own ones too, that goes to the one chosen. In the desktop's background menu, before Refresh, while there are several views; by **Ctrl+F** on the
  desktop; and by typing ([S-5542]): letters no icon in sight starts with open it with them where an icon of a view out of sight does. It is the menu with a search box
  ([S-24561]), one component: the icons by name, each with its picture and its view; every word typed is in the name ([S-18804]); Enter takes the first, and a line says when there is none. Chosen, a display
  that shows the view is used, this one first, else the view comes up on this one; icons switched off there are on again, a rolled-up fence opens, a fence scrolls to it, and the icon is
  selected with the keys on the desktop. Rules `DesktopFind`. Tests `DesktopFindTests`, `DesktopEdgeTests.S24959_`; `--check desk-files --part views`.
- **[S-24960]** **A fence that takes from every view keeps its own from every view**: an icon such a fence would take straight back ([S-24953]) can't be let go on the free desktop of another view either, and that is said with
  the same words as on its own ([S-25127]..[S-25130]; `DesktopFences.TakesBack` asks the fences of the other views too). Move to view changes nothing then and says it in a notice, for
  none of several; into a fence there that collects it, it moves. A fence of all items holds on to nothing on another view. Tests `FenceSourceTests.S24960_`; `--check desk-files --part views`.
- **[S-25075]** **A fence can stand on every view** (owner's Fences list, 2027-01-02, number 8: the same fence on every view), as the View switcher does ([S-24620]): **Show on every view** on its page,
  and in its card's menu where there are several views, which says **Show on this view only** once it is on (the owner's own word; else no line repeats a setting, [S-23694]). Off for a new fence and
  for one stored before. Its box, its look, its settings and its icons are one and the same on every view. To the licence it is one widget, and each icon in it one icon. Fences only: a widget
  that runs something (an alarm, a timer, a web page) would run it once for every view. Tests `EveryViewFenceTests.S25075_`.
- **[S-25076]** **What stands in its place on another view**: free icons step to the nearest free spot (`DesktopFences.StepAside`), whenever it is put or moved there by what was done on another
  view; a widget stays, and the new fence stands over it as any widget may ([S-24620]). Test `EveryViewFenceTests.S25076_`.
- **[S-25077]** **An icon in it still has one place, this fence** ([S-24950]), which is shown wherever the fence is. Each view has its own widget of the icon under the one key, an own icon's
  ([S-5540]) too, and `DesktopHome.Place` counts them as one. Put in on one view it is in on all, at that place of the order; taken out on one it is out on all and stands where
  it was let go; dragged from the fence on one display to the same fence on another it moves within the fence. Changes on two views in one step are both kept: the lists are merged against the
  one of before, never one taken for the other (`EveryView.ShareItems`). An icon's own name, picture and look are the same on each. Tests `EveryViewFenceTests.S25077_`.
- **[S-25078]** **Switched off, it stays where that was done**, with its icons; the other views' own of it go with theirs. **Removed** ([S-13009]) on a view, its icons stay free on that
  view. Both are one undo step that brings it back on every view with them. What is no longer on every view goes first in a change, before anything asks where an icon is (`EveryView.LetGo`).
  Undone, it is back as it is set now: settings are no undo step, so what the one that stayed was told since is every one's, the View switcher's too
  (`EveryView.CameBack`). Tests `EveryViewFenceTests.S25078_`, `EveryViewTests.S24620_`.
- **[S-25079]** **Its rules are one fence's**: a collecting one of all items ([S-24808]) takes what is free on every view, for it stands on each; what it lets go
  is free on one view, one that a display shows. The fences agree on rules and items before any collects (`EveryView.Agree`). Test `EveryViewFenceTests.S25079_`.
- **[S-25080]** **Views**: a new view, a duplicate ([S-900]) and one arranged for another screen size have it with its icons, at the same part of the room ([S-24620]); a deleted view takes nothing of it
  along. An import and a restored copy have it on every view as they were kept. Tests `EveryViewFenceTests.S25080_`, `.S25075_`.
- **[S-25081]** **Moved** on one view it moves on all. Taken to another display or pasted on another view it is that one fence, where it was let go, on every view
  (`EveryView.Uproot`); an icon taken out of it to another display leaves it on every view. Tests `EveryViewFenceTests.S25081_`.
- **[S-25082]** **Find icon** ([S-24959]) lists its icons once and goes to the view this display shows. **Move to view** ([S-24958]) is not offered for them, as they are on each already. Test `EveryViewFenceTests.S25082_`. All of it through the real host on two displays: `--check desk-files --part fences`.
- **[S-25050]** **Several fences stand in one frame, as tabs** (owner's Fences list, 2027-01-02, number 2, over [S-1902], which took the old containers away). The frame is one
  widget; each tab is a whole fence config with its own icons, rules, sorting and icon look. The widget's config is the tab shown, and it carries the others
  (`IHoldsDesktopItems.Tabs`, `TabAt`). A fence without tabs is a frame of one: there is no second path. The box, the title bar's place and roll-up, the title's look, Background and
  standing on every view are the frame's and go with the tab shown; name, icon and colour are the tab's. No widget has a parent, and nothing but the fence lays its icons. Tabs that are not
  shown collect by their rules as any fence. Only fences are tabs: a folder widget is a kind of its own, drawn by its own view. Rules `DesktopFences.Tabs.cs`; tests `FenceTabsTests`; all of it through the real host: `--check desk-files --part tabs`.
- **[S-25051]** **Showing a tab**: a click, the mouse wheel over the tabs, Ctrl+Tab ([S-25060]), the list of them; in edit mode a click too. A rolled-up frame opens for it. It is a
  look: remembered, no undo step. Icons of the others are drawn by no card.
- **[S-25052]** **Making a frame**: in edit mode a fence held over another's title bar shows its name there as a tab, the bar is lit and the moving fence fades; let go, it is that tab, and shown. Several
  selected fences move there together; a move with anything else in it joins nothing. **Combine as tabs** in the menu of several selected fences puts them in the frame of the one it was opened on, which stays the
  one shown. A frame that joins another brings all its tabs. One undo step each.
- **[S-25053]** **Add tab** in the fence's menu and a tab's: a new, empty fence after the one shown, its icons drawn as that one's, and shown.
- **[S-25054]** **Order**: a tab is dragged along the bar, in edit mode and outside it, a mark showing where it will stand; Move earlier and Move later in its menu do the same. Names are changed from its menu or with a double-click on the one shown.
- **[S-25055]** **Out of the frame**: in edit mode a tab dragged off the bar is a fence on its own where it is let go (its outline shows where), or a tab of the frame whose bar it is let go on; Escape gives it up. **Separate tab** puts it beside the
  frame, at the nearest free place of its size, a step off it where there is none. It keeps icons, rules and sorting.
- **[S-25056]** **Remove tab** never deletes a file: with icons it asks as Remove fence does, and they go to the free desktop round the frame. A frame removed puts back the icons of all its tabs.
- **[S-25066]** **The title's own look is the tabs'**: every name is in the title font ([S-25025]) and measured in it, and in the title colour ([S-25026]), as are a tab's own icon and the shown one's
  line where it has no colour; one the search finds nothing in stays stepped back. Show buttons on hover ([S-25027]) hides the button that lists the tabs with the others. `--check titles`.
- **[S-25057]** **The bar** (`HeadTabs`, `HeadTabFit`): tabs in the title's place, the shown one in the title's type with a line under it, a tab's own colour as its line (**Tab color** on its page). Short of room long names give way first; then the ones round the shown one
  stand beside a button that lists them all. Tests `HeadTabFitTests.S25057_`.
- **[S-25058]** **Icons and files on a tab** go into that fence, at its end or into its standing order; the tab lights. Held there for 0.6 s it is shown, so a place in it can be chosen; a rolled-up frame takes the drop and stays rolled up. A tab of found files takes nothing.
- **[S-25059]** **The search of the title bar looks through every tab**: each says how many it holds, one that holds none steps back, Enter goes to the first that has one when the shown one has none. A tab of found files that is not shown says no number. Find icon ([S-24959]) opens the tab that holds the icon.
- **[S-25060]** **Ctrl+Tab and Ctrl+Shift+Tab** show the next tab and the one before, round the end, while the fence or one of its icons has the keyboard, and in edit mode for the one selected fence.
- **[S-25061]** **To a screen reader** the bar is a tab list with its tabs, the shown one selected; one without room is still on it. A copied frame holds copies of every tab.
- **[S-25062]** **Undo** takes each of these back whole in one step; the tab shown is no part of it.
- **[S-25063]** **Loading**: a fence from before tabs is a frame of one and is written as it was. Tabs within a tab, two with one id or a wrong place among them are put right and said in the log.
- **[S-25064]** **With [S-25075]**: a fence on every view that joins a frame stands on this view alone first, and follows the frame from then on; a tab taken out of a frame on every view stands on this view alone. Held at the display's edge ([S-25039]) a frame goes on to the next view with its tabs, and one on every view is there once as before: `--check switch 1 <out.txt> --hold`.
- **[S-25065]** **To the licence** ([S-1065]) a tab is the fence it was: combining and separating change nothing, Add tab counts as adding a widget.
- **[S-24801]** **No room left**: an icon with no free spot stands at the last one, at the work area's bottom right, over what is there
  (`DesktopGrid.LastSpot`); several stand over one another. The settle ([S-5562], [S-11887]) lays them free once there is room. Test
  `DesktopLayerTests.S24801_`.
- **[S-24802]** **Delete deletes, in edit mode too** (owner, 2026-12-29: "if you delete one it gets deleted from the desktop folder as well"): a
  desktop item's file goes to the Recycle Bin by the shell's own delete, with its prompt ([S-5545]), from the key, the card's menu, the
  selection's page and an icon's menu alike; its icon leaves every view with it and Ctrl+Z brings it back ([S-5597]). The other widgets of an
  edit mode selection are removed beside it. **This PC, the Recycle Bin and their like are no files**: selected alone, Delete opens Windows'
  own Desktop Icon Settings (`ShellFileOps.OpenDesktopIconSettings`), where they are switched off. One table, `DesktopDelete.Of` ([S-14320]).
  Tests `DesktopDeleteTests.S24802_`.
- **[S-24803]** **Show desktop icons, a switch of each display** (owner, 2026-12-29: "you should have the option per screen to hide all or
  none"): in the display's card ([S-2314]) and, checked, in the desktop's View › ([S-5557]), on by default
  (`AppState.DisplaysWithoutIcons`, `DesktopViews.ShowIcons`). Off, the display draws none of its view's icons, own ones included, nor the
  fences that hold them (`DesktopViews.IsOfIcons`; a search fence, [S-13023], holds none and stays), in edit mode too: their cards are there and
  collapsed, so nothing selects, joins or drops on them, and every place is kept for when it is on again. It is part of the display's
  settings: it follows the display to another connector and goes with its reset. Tests `DesktopLayerTests.S24803_`,
  `DisplayMenuTests.S24803_`, `DesktopEdgeTests.S24803_`.
- **[S-24804]** **What is put on a display is seen there**: an icon or a fence placed on, or a fence made on, a display whose icons are off
  turns them on in the same step (`DesktopViews.ShowFor`). Test `DesktopLayerTests.S24804_`.
- **[S-13015]** **One icon per item on a view** (the owner's report, 2026-11-19: "in one of my views some items are
  duplicated and move together"): a view never holds two icons of one desktop item, free or in a fence. Two item widgets of
  one key are one item to the one selection, the drag and every command (they share the key, [S-5540]), so a second icon
  is a copy that moves with the first. A copy pasted or Duplicated onto a view that shows the item moves its icon to where
  the copy was put and adds none; one in a fence stays in its fence
  (`WidgetTransfer.ApplyPlacement`). Items laid free (`DesktopFences.LayFree`), and arrivals
  ([S-5520]) skip an item that has its icon; a rename onto a key that is shown leaves that one. Load keeps the first icon of an
  item shown twice (the view's order: the one that stood there first) and says so (`DesktopViews.Dedupe`, in
  `DesktopViews.Repair`). Tests `DesktopLayerTests.S13015_`.
- **[S-13016]** **Every icon at the desktop's icon size** (the same report: "some other items show only a very small
  icon"): the extra-large system image list is the process's, 48 pixels at 100 % but 72 in Themia's per-monitor aware
  process on a display at 150 %, and an item with no image above that (the jumbo list holds it in its corner) was measured
  against 48, so its jumbo image, a 72-pixel picture in an empty 256 square, was drawn into the icon's box: a tiny icon
  over a gap. The side is measured from the extra-large image the shell gives (`DesktopIconPixels.ListFor`,
  `HoldsOnlySmallImage`, [S-5563]): up to it the extra-large image is the icon, above it the jumbo one unless that holds
  only the extra-large in its corner. Tests `DesktopEdgeTests.S13016_`.
- **[S-5530]** **Opening** outside edit mode: a double-click on an item ([S-24770]; a single one where that is set, [S-24971]), or Enter with the keys
  ([S-5550]), opens the selection (the double-clicked item alone when it is not selected), at most 15
  items at once (the rest logged), through the launcher (a path as it is, a shell item as
  `shell:::{CLSID}`, `DesktopItemKeys.LaunchTarget`); a double-click on an item never toggles edit
  mode, and a right-click on one never opens the card's menu. An own icon in the selection opens by
  [S-5581], and one set to Single click opens on a plain click ([S-9505]).
- **[S-24770]** **A double-click is two presses** (a user, 2026-12-29: nine of ten double-clicks on an icon did nothing, right-click › Open always worked): the
  second press on the same icon within Windows' double-click time and 8 DIPs of the first (24 by touch), by the presses' own times (`DoublePress`), opens as it goes
  down. Never by the framework's gestures, which end when the pressed picture leaves the tree or the window is activated between press and release: every
  press does both. A press repaints the icons and builds none of them anew unless its item or look changed. Tests `DoublePressTests`.
- **[S-24772]** **Opening never holds up the desktop**: a target is looked for and handed to Windows away from the UI thread, so a sleeping disk or a network folder
  that does not answer freezes nothing; an icon being opened is not opened a second time meanwhile. One that does not open says so in a notice, by its name and
  why (not there, nothing to open it with, a target Themia refuses); saying no to Windows' own prompt says nothing.
- **[S-5540]** **One selection** of the desktop, **icons of both sources and every other widget alike**, across every
  display ([S-11877]), as Explorer's desktop keeps its icons' (`DesktopSelection`, Core, over the SDK's
  `ItemSelection`, [S-6620]..[S-6626]; the host's `AppHost.DesktopDesk`, read by the widgets through
  `IDesktopItems.IsSelected`, `ShowsFocus`, `Active`, and by the cards through `DeskSelects`). Each is in it under its
  **selection key** (`DesktopPicks.KeyOf`): a desktop item under its own key while the listing holds it, an own icon
  under `*icon:<ItemId>` (`DesktopItemKeys.Own`), any other widget under `*widget:<id>` (`DesktopItemKeys.Widget`); an
  asterisk is in no path and no shell name, so they never collide. No widget keeps a selection of its own. A press on
  an icon selects it alone, Ctrl toggles it, Shift selects the range from the anchor, a press on a selected item
  narrows only on release (a move cancels that, so the selection moves whole), a right press keeps a selection it
  lands in. The order a range, the arrows and Home/End run in is the desktop's (`DesktopNav.Order`): display by display
  from the left, down each column, then the next; an item shown on two displays (the same view on both, [S-24950]) holds one place: its place
  on the display the last gesture was on (a press, the band, the keys, a menu: `AppHost` tells `DesktopNav.Order` that
  display) when that display shows it, else its first, so a Shift range and the arrows run where the user is, and it is
  drawn selected on every display that shows it (the owner, 2026-11-20: "there are two quartus desktop icons and i cannot
  select them together"; the user's Quartus was on Home's display, left of Today's, and Today's copy of it held Home's
  place: a range on Today ran through Home and the band on Today could not catch it). By the same place a key finds
  "its" widget (`DesktopSelection.PlaceOf`, each box naming the widget that shows it; `AppHost.DeskPlace`, the one
  lookup): F2's box, Properties, the menu from the keys and its anchor, Hide from this view, a layout opened on its
  display and a drag's source act on the copy where the user is, and every command acts on the key once (the
  selection holds it once). Tests `DeskTwinSelectionTests`; `--check desk-files --part rename` (one view on two displays). An item
  no longer shown (a card that draws nothing, [S-873]) leaves the selection; an icon's look is the SDK's one
  ([S-6627]), inactive while another window has the keyboard ([S-6626]); a card's is its corners ([S-11877]).
- **[S-5541]** **Arrows by place** (`DesktopNav.Step`): the nearest item that way in the same column
  (Up, Down; Page Up and Down the same) or row (Left, Right), the boxes overlapping across the
  arrow; with none there the nearest within 45 degrees (the next display, a column that does not
  line up); with none the focus stays, as at the end of Explorer's column. Shift extends from the
  anchor, Ctrl moves the focus only (its cue drawn, [S-6628]), Ctrl+Space and Space toggle, Home and
  End go to the first and last in the order, Ctrl+A selects every item shown on every display.
- **[S-5542]** **Type to find**: letters typed with the keys select the next item whose name starts
  with them ([S-1980]'s `TypeAhead`, the desktop's order, a pause starting over); an own icon's name
  is the one drawn under it (`IDesktopItemConfig.OwnName`). Where none in sight does, Find icon ([S-24959]).
- **[S-5543]** **F2 renames in place** (`DesktopRename`, SDK): the focused item's name becomes a box on
  its widget (the one the keys came from, else the one holding the keyboard, else its widget on the display of the
  last gesture, [S-5540]), holding
  the name as shown with the part before a shown extension selected (a folder's and an
  extension-hidden name whole); Enter, Tab or a click elsewhere commits, Escape reverts ([S-23201]..[S-23209]). The full name
  puts back a hidden extension and a shortcut's `.lnk`; a name Windows refuses (`FileNames`) or one
  another item in the same folder has (case aside) keeps the box open with a tip saying why; an
  unchanged one closes it. The rename is the shell's own (`IShellFileOps.RenameAsync`: its prompts,
  Explorer's undo); the read of the desktop after it rewrites the key ([S-5520], [S-23208]) and the item stays selected
  under it. The shell menu's Rename opens the same box. Shell items (This PC, the Recycle Bin) are not
  renamed in place. All of this is a desktop item's; F2 on an own icon opens the same box and sets its
  label, never a file ([S-5584]).
- **[S-5544]** **The band** on empty desktop: a left press there past the 5-DIP dead zone
  ([S-6624]) starts the SDK's band (`SelectionChrome.PaintBand`), **one rectangle in screen space
  across every display** (the owner, 2026-11-14: "lasso select over multiple screens should also be
  possible"; `DesktopBand`, Core, pure): the surface the press landed on holds the pointer and reports
  it in its own DIPs, past its edges too (`ToScreen`: the display's corner plus DIPs times its scale,
  so it lands on the neighbour whatever that display's scale is); the host makes the band of the
  press and the pointer, each kept inside the work areas, taken together, of the displays Themia is
  on (`Of`, `Into`: the nearest point of any of them, so it stops at what the taskbar or a dock
  reserved, at the outer edges, and in a gap between displays that do not touch at the nearer one),
  and hands it to **every surface it reaches**, each drawing it on its ghost layer in its own DIPs and
  scale (`On`; the window's region cuts it to that display's part, [S-21], so there is no edge where
  it runs on). It selects, live, the widgets it touches **on any display**, desktop icons of both sources
  and cards alike ([S-11877]), by their boxes in screen pixels (`Hits` over every box the displays show,
  `DesktopSelection.Boxes`: an item two displays show is caught where either shows it, [S-5540], [S-5563]): alone, added to
  the earlier selection with Shift, toggled with Ctrl ([S-6625]). What it selected stays when the
  button comes up; the band ends on every display with the button, the capture or the surface that
  held it. A display Themia is switched off on ([S-845]) has no surface: the band does not go there.
  *(Until 2026-11-14 the band was clamped to the surface it started on and selected that display's
  icons only.)* Tests `DesktopBandTests.S5544_`, `DeskTwinSelectionTests` (one item on two displays), `--check desk-select --twice` (host-level). Live pass still needed: two displays, mixed scale,
  a display left of and above the primary.
- **[S-25156]** **A move of the band costs what it changes** (owner, 2027-01-02: "i feel like the lasso select just feels a little sluggish in
  comparison to the file explorer ones"): every move of the pointer told the whole desktop to draw again, so every icon was painted and asked
  for its picture anew, every fence drawn and the layout read, 9 ms with 300 icons, whether the band touched anything new or not. A move now
  draws the rectangle and asks the boxes of the last layout (`DesktopSelection.Boxes`) which it covers; covering what it did, it ends there and
  allocates nothing of the desktop's. Otherwise the icons it took or let go, and the two the focus went from and to, paint at once, and no other
  (`DesktopSelection.Band` names them, `IDesktopItems.Picked` tells them). The press before it repaints what was selected alone. No part of it
  waits, fades or is put off to a later frame. The edit mode's lasso ([S-1581]) likewise: a move over the same widgets asks no card, one that
  changes the selection draws the cards it took or let go and the frame, and the bar, which is away ([S-24884]), hears of the selection when the
  lasso is let go. So do the bands of the widget gallery and of Add icon: they paint when they took or let go something. Tests `BandCostTests`.
- **[S-25155]** **What a band costs is measured**: `--check lasso-bench <out.txt>` (Debug) draws one over 10, 100 and 300 icons, on one display
  and across two, at 2 and 16 moves a frame, and in edit mode, on real surfaces off-screen. It says the time and the processor's time per move,
  the layout, the allocations and the late frames, and fails on counts alone: a whole repaint of the desktop under a band, an icon drawn otherwise than it is picked, or a move that touches
  nothing new and allocates all the same.
- **[S-5545]** **Commands** with the keys: Delete is the shell's own "delete" verb on the selected
  files (`IContextMenu`, as Explorer invokes it), with the shell's own prompt as the user set it up
  (to the Recycle Bin); Shift+Delete the same verb with Shift down, so the shell deletes for good
  after its own prompt (shell items are never deleted). Ctrl+C and Ctrl+X put the selected files on
  the clipboard as Explorer does ([S-1329]; a cut item is faded while the cut is pending); Ctrl+V
  pastes the clipboard's files (or virtual files) into the user's desktop folder through the shell's
  copy or move, landing per [S-5591]. Alt+Enter opens the shell's Properties of the selected desktop
  items (with an own icon focused, that icon's page instead, [S-5582]; with a widget card focused, its settings, [S-15832]), Ctrl+F finds an icon on any view ([S-24959]), F5 reads the desktop
  again. **The Menu key opens the Windows 11 menu** for the selection ([S-5548], [S-5582]) at the focused item
  (else the background menu); **Shift+F10 opens the shell's classic menu directly**, as Explorer, and so does a
  right-click with Shift held (where the selection has no classic menu, an own icon on no path or a selection
  of both sources, they open the Windows 11 one). *(Until 2026-11-14 both keys opened the classic menu.)* What Delete and the clipboard do with an own icon in the selection is
  [S-5583] and [S-5585]. **Ctrl+Z and Ctrl+Y** step the one history: Explorer's undo lives in Explorer's own
  process and no API reaches it from outside, so the desktop's undo log carries its own file steps (a delete, [S-5597];
  a copy, a move, a new folder or file, a shortcut, a rename, [S-13102]). Ctrl+Shift+N makes a new folder ([S-13101]),
  Ctrl+Shift+C copies the paths ([S-13104]). *(Until 2026-11-19: "Ctrl+Z is not offered … no undo of file operations".)*
- **[S-11875]** **An icon is whole grid cells** (owner, 2026-11-15: "the desktop icons should follow the same
  behaviour, they dont have to follow how windows does it anymore"): an icon's box is Explorer's cell at the icon size
  in force (`DesktopCell.Grid`, [S-5593]) plus the gap round every card, rounded **up** to whole cells of the one widget
  grid on each axis (`DesktopGrid.IconSize`, the same `SizeFit.Limits` every widget's size goes through; an icon is
  drawn at scale 1, [S-6532]): 80 × 100 at medium on a 10-DIP grid. Its card paints there as any widget's ([S-2446]).
  Tests `DesktopGridTests.S11875_` (every icon size at 100, 125, 150 and 200 %).
- **[S-11876]** **Icons are placed by the widget grid's rules** (`DesktopGrid`, Core): an icon that arrives with no
  point (a new file, a stand-in, a paste with no press) takes **the first free spot in reading order** ([S-5521]);
  with a point (a drop from Explorer, a paste at a press, New › at the click) its box is **centred on the point on the
  grid**, or the free spot nearest to it when that one is taken (fewest cells away; among equals further up, then
  further left); one pass's arrivals share one picture of the room, so no two take one spot. Auto arrange ([S-5594])
  and Sort by ([S-5556]) pack in the same reading order round the other widgets. A drag on the desktop is the move
  ([S-5546]): no room is looked for. All of it is with the view's icon grid off; with it on an icon stands in a cell of its own, however it
  came there ([S-25103]). Tests `DesktopGridTests.S11876_`, `DesktopLayerTests.S5520_`, `S5591_`.
- **[S-11887]** **Icons keep their arrangement and never overlap** (owner's desktop, 2026-11-15: a clean column of
  seven icons at 48 × 64 came out of the first start on the widget grid at 80 × 100 boxes 70 apart, overlapping, at
  the work area's edge, one thrown to the clock's side: each icon had been fitted at its own corner, none looking
  at the others). One collision rule (`DesktopGrid.Lay`) lays icons that must move: in reading order, each on its
  anchor's grid spot inside the inset area ([S-11888]), **pushed down its column (or along its row) past the icons
  in the way**, the way the first one in the way says, as long as no widget is in the way; else **the nearest free
  spot** ([S-11876]). Never on a widget, never across the screen while a near spot is free. **The settle pass**
  (`DesktopGrid.Settle` through `DesktopDisplays.Plan`, at start on settled metrics [S-854], after a read of the desktop and
  after an icon-size change; on the screen the view was made on, so no display or taskbar that changes moves a stored icon, [S-20896]): an icon is valid when its rect is the icon's box ([S-11875]),
  whole inside the view's visible area on the grid ([S-19624]), and overlaps no icon before it in reading order; **valid icons
  are never written** (an icon the user dropped on a widget or against the edge stays); an icon off the grid is judged
  at its nearest cell and goes there when it is valid there ([S-19624], once, logged as any icon the settle moves; until
  2026-12-16 an icon off the grid stayed, the owner's three Home icons at 39.33, 119.33 and 199.33 DIPs among them); the rest (another box, a stored size of an
  older build, under the taskbar, the later of two that overlap) are laid round them by the rule. **An icon-size
  change** (`DesktopGrid.Rescale`, [S-5593]): icons within half a box of each other are one arrangement, whose
  distances from its own top-left corner scale with the box, then all are laid by the rule, so a column stays a
  column in its order and a size and back puts them where they were. No sizing refits an icon one by
  one. No migration: an overlap in a stored state is invalid
  geometry the settle resolves. Tests `DesktopSettleTests.S11887_` (the owner's Home column and widgets at 2560 ×
  1440 with a 42-DIP appbar, rows, mixed obstacles, his current overlapping state), `S5593_S11887_` (Small, Medium,
  Large and back).
- **[S-11888]** **A rule's placement keeps one grid cell off the work area's edges** (`DesktopGrid.EdgeInset`):
  the first free spot, the nearest free spot, Auto arrange, Sort by, the settle and an icon-size change start one
  cell in from the work area's corner and end one cell before its far edges, as Explorer keeps its icons off the
  screen's edge (a work area too small for that uses its edges). A user's own move may still go to the edge, as a
  widget's does. Widgets are only placed by the user, so this is the one placement margin. Tests
  `DesktopSettleTests.S11888_`, `DesktopGridTests.S11876_`.
- **[S-5593]** **The desktop's icon size** (2026-11-14; View › complete as Explorer's): **Large icons, Medium icons,
  Small icons**, Explorer's 96, 48 and 32 DIPs, **one setting a view** ([S-24430]; until 2026-12-26 one for the whole desktop: `ViewState.IconSize`, a
  `DesktopIconSize`, Medium by default; stored by name, a number that names none repaired to Medium, logged), never an
  icon's own (a fence's icons follow the fence's own, [S-19950]): the background menu's View › ([S-5557], Explorer's order, Large first)
  and the view's card. **The cell follows the
  size** (`DesktopCell`, [S-5601]): 76 × 100 at medium is Explorer's, measured; **124 × 148 at large and 60 × 84 at
  small are derived** from how Explorer spaces its icon view (the cell grows by what the icon grows, the name stays
  9-point text on two 16-DIP lines, every inset the same: icon + 28 across, icon + 52 down), **not measured**; a
  capture of Explorer at those sizes should confirm them. **Inside the very change that set it**, whoever made it, the icons of that view follow ([S-24431]): every one keeps its place in the arrangement, which grows or shrinks with the icon's box
  (`DesktopGrid.Rescale`, [S-11887]: each arrangement's distances from its own corner scale with the box, then the one
  collision rule lays them, no two overlapping, none on a widget, inside the work area) at its new size in whole cells
  ([S-11875]). One undo step. Each icon draws its icon's square and highlight at the size and asks the shell for the icon at
  the display's own pixels for it (`DesktopIconPixels.For`, [S-5563]: a large icon 96 at 100 %, 144 at 150 %, 192 at
  200 %; a small one 32, 48, 64). **Ctrl + mouse wheel** over empty desktop or a desktop icon, outside edit mode, steps the size of the view in sight one up or down and
  stops at the ends (`DesktopCell.Step`, `DesktopWindow.OnDesktopWheel`; Explorer steps through more sizes, these are
  the menu's three); over any other widget the wheel is that widget's. The surface hears the wheel where it hears a
  press (Windows sends it to the window under the pointer, active or not): **not confirmed on a live desktop**. Tests
  `DesktopViewTests.S5593_`, `DesktopGridTests.S5593_`, `DesktopSortTests.S5593_`.
- **[S-13970]** **The desktop's icon layout** (owner, 2026-11-19: "desktop icons should not only have the size settings as
  they have now, they should also have different types, e.g. right now the text is below the icon, they should also have
  an option where the text shows to the right of it or where the text only shows when hovering. the sizes and aspect ratios
  of course may change for all of these different layout types. the layout type is the same for all widgets on the whole
  deskop, the fences should respect it too."; the fences no longer do since 2026-12-22, [S-19950]): **Text below icons** (Explorer's, a new state's), **Text beside icons**
  ([S-13973]) and **Icons only** ([S-13974]), **one setting a view** since 2026-12-26 ([S-24430]: `ViewState.IconLayout`, a `DesktopIconLayout`, never an icon's own; stored by name, a
  number that names none repaired to Text below, logged), beside the icon size and as it is ([S-5593]), set where it is.
  Add icon's page shows the layout of its own switch ([S-24040]). Tests `DesktopIconLayoutTests.S13970_`.
- **[S-24430]** **How desktop icons are drawn is the view's** (owner, 2026-12-26: "the desktop icon style/size/etc should be scoped per
  view and not global"): their size ([S-5593]) and their layout ([S-13970]) are two fields of the view (`ViewState.IconLook`), left out of the
  file where they are Explorer's. What else there is of an icon's look is the icon's own (its name lines, [S-11204]) or the design's; the grid of
  tiles is every widget's, and whether the icons stand in cells of several is the view's again ([S-25100]). **Set** by the desktop's right-click View › and Ctrl + wheel for the view in sight on that display, and in the view's card on the
  Views page (**Desktop icon size**, **Desktop icon layout**) for any view. Two displays with different views each draw their own; switching the
  view switches the look with it. A fence keeps its own item size and style ([S-19950]) and Add icon its own preview ([S-24041]). A new view starts
  with the look of the view the user is on (`NewViewDesk.Look`), a duplicate with its original's. **No value in force anywhere**: the host writes the
  view's look on every icon standing on it (`IDesktopItemConfig.ViewLook`, never stored, beside `HeldLook`; `DesktopFences.Dress`), and the sizing, the
  drawing and the grid read it there (`DesktopLook.Of`). An icon moved to a view of another look takes that view's box
  (`AppHost.OnDeskStateChanged` → the settle of [S-5595]). Tests `DesktopViewTests.S24430_`, `ViewsMenuTests.S24430_`, `NewViewsTests.S24394_`.
- **[S-24431]** **The icons follow the look in the change that set it**, one undo step: `DesktopViews.FollowLook`, run on every view after every change
  (`AppHost.FollowIconLooks`), compares the look with the one the free icons were last laid in (`ViewState.LaidIn`, never stored) and re-lays them by
  [S-13972] on the display that shows the view, or, shown on none, on the screen it was made on. A view that arrives with its look (a load, an import,
  a new view, an undo) is as it was laid: nothing is laid twice. A display not settled yet ([S-854]) writes nothing; it follows at the next change.
  Its icon grid and the space that keeps are followed the same way ([S-25104]). Tests `DesktopViewTests.S24431_`.
- **[S-24432]** **A file from before keeps its look**: 1.0.1 and every build until 2026-12-26 wrote one size and one layout for the whole app
  (`preferences.desktopIconSize`, `desktopIconLayout`). A file that names them gives them to every view that names none of its own, then drops them, said
  in the log (`StateUpgrade.GiveViewsTheIconLook`; the schema number did not change with the keys, so it runs on any file this build reads).
  Tests `StateUpgradeTests.S24432_` (the released file and one of today's schema).
- **[S-13971]** **Each layout and size has its own cell** (`DesktopCell.Size(size, layout, lines)`, `Grid`): text below is
  Explorer's ([S-5601]: 60 × 84, 76 × 100, 124 × 148 at small, medium, large); **text beside** is the icon, its name's room
  (112, 136, 160) and the insets (4 round, 8 between): **160 × 40, 200 × 56, 272 × 104**, as tall as the icon or two
  Caption lines, whichever is taller; **icons only** is the icon and 8 round it: **48 × 48, 64 × 64, 112 × 112**. Each is
  rounded up to whole grid cells as every icon's box ([S-11875]): at medium on a 10-DIP grid 80 × 100, 200 × 60, 70 × 70.
  Not measured from Explorer (its desktop has no such views): the family's steps and the name's two lines. Tests
  `DesktopIconLayoutTests.S13971_` (every layout and size, 100 % to 200 %).
- **[S-13972]** **A layout change re-lays the desktop as a size change does, by its one path**: a change of the icon size,
  the layout or both is one change of the cell (`DesktopViews.FollowLook`, [S-24431] → `DesktopGrid.Rebox`: the view's free
  icons keep their arrangement at the new box by `DesktopGrid.Rescale`, [S-11887], round the other widgets and round each
  fence where it stands): no second engine. A column stays a column in its order, a row a
  row, no two overlap, none lands on a widget or a fence, and a layout and back puts them where they were. A fence and
  the icons it holds do not change with it at all ([S-19950]).
  Selection, the band, a move, a drop, the rename box and the hover all work on the cells of whatever layout the view has:
  they are the grid's. Tests `DesktopIconLayoutTests.S13972_`.
- **[S-13973]** **Text beside**: the icon at the cell's start and its name after it, from its start, on its 1 or 2 lines
  (the icon's Name lines, [S-11204]), wrapped on whole words and cut with an ellipsis, the two centred top to bottom
  (`DesktopCellLayout.Arrange`, the one placing of a cell's icon and name, SDK); the rename box stands where the name
  was, as wide as its room. Tests `DesktopIconLayoutTests.S13973_`.
- **[S-13974]** **Icons only**: the icon alone, centred in its square cell; **its name shows while the icon is pointed
  at, has the keyboard's focus (after keyboard use) or is being renamed** (`DesktopCell.ShowsName`), on a plate under the
  icon (the name's shadow colour at `SelectionLook.NamePlate` under its light text, so it reads over the icons it covers),
  wrapped at text beside's width on up to four lines, **drawn over the neighbours above every icon**, as Windows' expanded
  label (`DesktopCell.NameOverhangs`; [S-13975]). F2's box stands there too, so a rename works as in the other layouts. The
  tip always leads with the name (`DesktopCell.TipNames`, [S-5610]) and a screen reader always has it ([S-5608]). Tests
  `DesktopIconLayoutTests.S13974_`.
- **[S-13975]** **What a view draws past its card** (`IWidgetOverhang`, SDK): a card clips its view to its box, so the
  view's overhang part is lifted onto the card's overhang plate (`WidgetCard.OverhangPlate`, a `CardOverhang`), which stands
  where the card stands, shows and fades with it and goes with it; the surface draws every plate over every card and under
  the edit marks (`EditMarkerLayer.Overhangs`). Its empty room takes no press; a press on what it holds is the card's
  (`WidgetPress.Locate`), so the rename box there keeps the card's keyboard lease. A picture with no plate shows no
  overhang. Renders `--render desktop --icon-layout icononly`, `--render drag --icon-layout icononly`.
- **[S-13976]** **A fence's shape follows its own item style** ([S-19950]; until 2026-12-22 the desktop's layout): a fence's
  cells are the icon boxes of its item size and style, its icons laid by `DesktopFences.Lay`; a fence made for n items (`FenceGrid.Around`) is as near square as the boxes allow,
  with fewer columns for text beside's wide boxes by their proportion (a list of a column or two), and a fence of them is at
  least one box across (`FenceGrid.MinAcross`; two otherwise). The cells a fence draws itself (a search's files, a
  picture's items) take the same style (`DesktopCellLayout`); in icons only their names are their tips. Tests
  `DesktopIconLayoutTests.S13972_S19950_`, `S13976_`.
- **[S-5594]** **Auto arrange icons is a one-shot** (2026-11-15, the owner: "auto arrange icons should not be
  a toggle but is a context menu action"): the background menu's View › line **Auto arrange icons** (no check
  mark) packs the desktop icons of every shown view once, now, on the widget grid **from the work area's top-left
  corner (one cell in, [S-11888]) in reading order** round the other widgets (`DesktopGrid.Pack`, [S-11876]; `AppHost.AutoArrangeDesktopIcons`),
  each view for the first settled display showing it ([S-854]); their order is the reading order of where they stood.
  One undo step (`UndoAction.Move`). Nothing stays packed. No setting, no General row. In a view with its icon grid on it fills the
  cells down the columns ([S-25102]). Tests
  `DesktopGridTests.S11876_`, `SettledMetricsTests.S854_`. *(Retired 2026-11-15: the setting
  `Preferences.DesktopAutoArrange`; Explorer's column order.)*
- **[S-25100]** **The icon grid** (owner, 2027-01-02: "you should have the option to enable a grid that is layed over ontop of our existing grid
  (same base tiling) and with that it should place and move the icons like windows natively does it. this is something that can be switched on or
  off"): with it on, the free desktop icons of a view stand in cells of several tiles, one icon a cell. **Align icons to grid** in the desktop's
  View › ([S-5557]) switches the view in sight on that display, the same row in the view's card on the Views page any view. **It is the view's**
  (`ViewState.AlignIcons`, `IconSpacing`, `IconsFromRight`), as the size and the layout its cells are made of ([S-24430]) and by the same owner's words;
  so it has no line under General ([S-23643]). **Off by default**, left out of the file then: a file from before loads with it off and no icon
  moves. A new view takes the grid of the view the user is on, a duplicate its original's. An unknown space in a file is repaired to Normal, logged. In both
  editions. Tests `IconGridTests.S25100_`, `ViewsMenuTests.S25100_`.
- **[S-25101]** **A cell is an icon's box and the space to the next** (`IconCells`, Core): the box is the one icons always have, whole tiles that hold the icon
  with its name at the view's icon size and layout ([S-11875]), and the space is **Compact** 0, **Normal** 1 (the default) or **Wide** 3 tiles, the
  same across and down. Compact is as near as Explorer has its icons. One choice for both directions: Windows' own two numbers are two because its
  cell is a number of pixels; here the cell already follows the icon. The first cell stands one tile in from the work area's top corner ([S-11888]), and the
  last is the last that fits whole. The space is a choice only while the grid is on, and is kept while it is off. Tests `IconGridTests.S25101_` (every size,
  layout and space at 100, 125, 150 and 200 %).
- **[S-25102]** **Icons fill the cells down the first column, then the next**, as Explorer's do: a new icon, a paste with no point, Sort by and Auto arrange
  (`DesktopGrid.Arrive`, `Pack`, `DesktopSort.Arrange`, given the cells). The first column is the left one; in a right-to-left language the right one. The side is
  stored when the grid is switched on, so changing the language turns no desktop over. With the grid off all of them fill row by row as
  before ([S-5521]). Tests `IconGridTests.S25102_`.
- **[S-25103]** **One icon a cell, whatever put it there**: at the end of every change (`AppHost.KeepIconCells` → `DesktopIconGrid.Keep`) an icon that was moved goes to the cell
  under it, or, where that is taken, to the free one nearest to it; the icon that stood there stays. Several let go together keep their arrangement: those
  whose cell is free take it first, and only the others look for one. A cell that a widget or a fence touches is taken (a rolled-up fence by its title
  rows). A widget put over an icon later moves nothing: the icon stays under it, as with the grid off. What stands right is never written.
  Tests `IconGridTests.S25103_`.
- **[S-25104]** **Another size, layout or space keeps the order** (`IconCells.Flow`): the icons take the new cells in the order they had, columns that stood together
  stay together, and an icon whose cell is gone goes on to the next. **Going back gives the old places** (`ViewState.Before`, held while Themia
  runs, never stored): an icon nobody moved in between returns to its own cell, one that was moved keeps its new one. The cells are laid on the
  view's own arrangement, whichever display shows it (`ScaledArrangements.OnDesign`). Tests `IconGridTests.S25104_`, `IconGridHostTests.S25104_`.
- **[S-25105]** **On is one undo step, off moves nothing**: switched on, every free icon goes to its nearest free cell; the undo brings back the switch and every
  place. Switched off, the icons stay where they are and move freely from there; on a display that shows the view scaled they are then scaled as any
  view's icons are, which may be some tiles from the cell they had there ([S-25106]). Tests `IconGridTests.S25105_`, `IconGridHostTests.S25105_`.
- **[S-25106]** **On a display of another size or scaling** the view is scaled as ever ([S-20891]), and its icons stand in that display's own cells in the same order; nothing of
  it is stored, so coming back gives the old places. Columns that stand together move as one, and so do icons below each other, by their share of the room
  beside them (`IconCells.Wanted`), so an arrangement is about where it was. An icon moved there lands in the cell it was let go over there, and in a cell of the view's
  own arrangement (`Settling`, which begins at the cell beside the same neighbour); the run it left or joined may shift by a cell. On an upright display with
  more rows than the view's own screen, a few cells have none in the arrangement: the icon stands in the one next to it. Tests `IconGridHostTests.S25106_`.
- **[S-25107]** **More icons than cells**: those without one stand on the last cells, from the end backwards, a tile further in than the icon under them, so a strip of both
  is in sight and takes a click. Each goes to a cell as soon as one is free. Nothing leaves the screen and nothing is hidden. Tests `IconGridTests.S25107_`.
- **[S-25108]** **A fence's icons are the fence's** to lay, grid on or off ([S-19950]). A fence made from selected icons ([S-13008]) or sorting some in ([S-25006]) moves
  none of the others out of its cell. Tests `IconGridTests.S25108_`.
- **[S-25109]** **The cells are outlined while icons are held** (`IconCellsOverlay`): a quiet accent outline for each, in place of the tile grid round a move ([S-11890]), at the
  cell the drop will take (`DesktopIconGrid.Landing`, the same rule). In and out of edit mode, for icons dragged from another view or display and
  for icons being placed. Over a fence none is outlined, on another view or display either: the fence takes them ([S-25040]). The icons themselves follow the pointer in tiles as ever. A widget held with them keeps the tile grid. **In edit mode an arrow moves by a
  cell** ([S-1970]) when a free icon is among the selected, all of them together. Tests `IconGridTests.S25109_`; `--check desk-files --part grid` runs all of it on the real desktop window and draws it; `--check switch 1 <out> --hold` onto another view and another display, beside a fence and over it.
- **[S-5596]** **The sort is remembered** (`Desktop.Sort` in the state document, a `DesktopSortBy`, Name in
  a new state: the order new items are laid out in; a number that names none repaired to Name, logged):
  a Sort by line stores it in the change that arranges the icons, and **Sort by › marks it with
  Explorer's dot** (one of a set, `DesktopMenuEntry.Chosen`), as View › marks the icon size. It is the
  last sort, not a standing order: a drop afterwards moves an icon and the dot stays, as on Explorer's
  desktop. It is the desktop's state, not a
  preference: an import does not replace it. Tests `DesktopSortTests.S5596_`. **The dot is drawn** in the
  live menu (fixed 2026-11-14: Medium icons showed none): `ItemMenu` set a `RadioMenuFlyoutItem`'s
  `IsChecked` before its `GroupName`, so the checked line joined the nameless group for a moment and the
  next one checked there (Sort by's, built after View's) cleared it; the group is set first now.
  Render: `--render menu`, `desk-live-view-1.png` and `desk-live-sortby.png` (each submenu opened in place).
- **[S-5546]** **Moving icons on the desktop** is the widgets' move ([S-2008], [S-11879]): an icon pressed and moved
  moves with the selected icons it is among, snapped to the widget grid, the local grid round where it lands
  ([S-11874]); nothing is pushed aside and icons may overlap widgets, as widgets may. Only when the move becomes the
  shell's drag ([S-11878]) and is let go back over empty desktop of any display, or over one of the dragged icons
  themselves, does the surface move them (`DesktopCommands.MovesIcons`, asked before every other route, [S-1020];
  `AppHost.MoveDeskDrag`): the dragged widgets of the display it started on as one block, the held icon where its
  picture is, snapped as a move is (`DesktopGrid.Drop`); onto another display's view the widgets go there (one widget
  per desktop item in a view: one already there gives way; an own icon stands for no item and displaces none). Never a
  file. While the drag hovers where its icons would move, the desktop answers with **no copy, move or link mark and no
  caption** beside the picture (`DropFeedback.Plain`, [S-1024]). The effect the desktop answers is a move where the drag
  allows one, else a link, else a copy (`DesktopCommands.MoveEffect`); it is no file operation whichever it is. One undo
  step of the arrangement. Tests `DesktopGridTests.S11879_`.
- **[S-5547]** **Explorer's view settings followed**: "Hidden items" and "Hide protected operating
  system files" (`SHGetSetSettings`) choose the namespace's enumeration flags
  (`DesktopViewSettings.EnumFlags`), a hidden item drawn faded; "File name extensions" through the
  shell's display names. A settings change (`WM_SETTINGCHANGE`, Explorer's folder options among them)
  reads the desktop again.
- **[S-5564]** **The drag's ghost, as Explorer's** (owner's report 2026-11-14; `DragGhost.Plan`, the SDK's
  Files/, tested): **one item** is its icon alone, its full-size picture at 0.65 (`SelectionLook.DragOpacity`),
  no name, held under the pointer where it was grabbed (a press beside the icon, on its name, holds the
  nearest point of it); **several** are one stack: the grabbed item's icon in front, at most two more
  (`DragGhost.MaxShown` 3) behind it, each 6 up and to the left of the one before, and the number of
  dragged items in a badge at the stack's lower right (20 tall, at least 20 wide, 5 either side of its
  number, radius 4, hanging 4 out of the front icon's corner), "99+" past 99. Never every icon in its
  place. Over the desktop where the icons only move no tip shows (the glyph and caption hidden,
  [S-5546]); over a target that would copy, move or link its caption shows ("Move to Desktop", "Copy to
  …"; [S-1024]). The folder widget's drag out ([S-1332]) shows the same ghost of its pressed item's icon
  (its thumbnail where it shows one) and up to two more of the dragged items shown in its list; a search fence's
  files the same ([S-13023]). **A move of the desktop's own icons shows no picture under the pointer while it stays on the
  desktop** ([S-16460]: the icons themselves move); the shell's drag it becomes carries one item's picture whatever the
  number moving, the held icon alone, never the stack nor the badge ([S-13048]).
  *Sure*: one item without its name and translucent; several stacked with a count badge; the tip only
  over a target that changes something. *Best knowledge of Explorer's look* (not measured against a
  capture): the stack's step and how many it shows, the badge's size, radius and place, its accent fill
  with white numerals, the cap "99+". Tests `DragGhostTests.S5564_`.
- **[S-5565]** **The ghost's pixels** (`DragGhost.Compose`, tested): at the display's scale, each icon fitted
  into its square (its shape kept, centred; drawn smaller by averaging, larger by blending, premultiplied
  so no colour bleeds from transparent pixels), the ones behind first, then the stack faded as one to the
  drag's opacity (the icons behind never show through the front one); the badge
  opaque in Windows' accent with its number in white, the number drawn as real text at once by the host
  (`Interop/TextInk`: GDI, Segoe UI semibold 12 DIP, grey smoothing, every handle released on every path);
  a badge whose text cannot be drawn is still a badge. An icon's picture is what its view keeps
  (`ItemDrag.IconOf`: the pixels of the shell's writeable bitmap the icon shows; for a glyph, an emoji, a
  picture file, a site's or a layout's icon a render made when the icon changes, never at the drag's
  start). Debug: `--render desktop` writes `desktop-ghost-<theme>-<wall>.png`, the ghost of 1, 2, 3 and 12
  icons with a red dot where the pointer holds it. Tests `DragGhostTests.S5565_`.
- **[S-5559]** **New ›'s lines have their own icons**, as Explorer's (owner's report 2026-11-14): Folder the
  folder's icon, Shortcut a shortcut's (the blank page under the shell's arrow), each template its
  registered type's icon by its extension alone (the Word document's, the text document's, the ZIP
  folder's), at menu size (16 DIP, read at 24 pixels). A line carries the kind as its icon file
  (`TypeIconName`: "type:folder", "type:.docx", never a path), the host reads it through the shell's
  `SHGetFileInfo` with `SHGFI_USEFILEATTRIBUTES` (no file touched; `AppIcons.LoadTypeAsync`, cached per
  type and size in `FileIcons`). The menu never waits: an icon already read is drawn at once, one still
  being read shows the line's glyph until it arrives (`ItemMenu.IconFor`). The folder widget's New › is
  the same submenu. **Open in Terminal** shows Windows Terminal's own app icon (its Apps-folder item);
  View › and Sort by › have Explorer's two-tone pictures ([S-1754]). Left as they are: Refresh, Display
  settings, Personalise, Paste and Paste shortcut keep the glyph pictures Themia has ([S-1754]); Explorer
  draws them from its own resources. Tests `TypeIconNameTests.S5559_`; the render `--render menu`
  (`desk-live-new*.png`).
- **[S-5548]** **Menus** (user standard 2026-11-14: no difference to Windows' desktop, "context menus too"): a
  right-click on an icon (a right press keeps a selection it lands in, [S-5540]) or on empty desktop opens
  **Windows 11's menu**, the rounded flyout with the icon row and the short list ending in **Show more
  options**. Explorer draws its own inside its process and no other program can open that one, so Themia
  draws it: the one `ItemMenu` every Themia menu is ([S-1740]: `CommandBarFlyout`, Explorer's two-tone
  pictures, [S-1754], keys right-aligned, [S-1753]), opened as its own popup window at the pointer and kept
  inside the display's work area by the framework ([S-1748], [S-1500]), always through the surface's menu anchor
  (`DesktopWindow.OpenMenuAt`), a widget card's menu too ([S-14321]). What an icon's menu holds is
  [S-5582]; a widget card's outside edit mode is the widget's lines and then this whole menu ([S-14321]). **Empty
  desktop's menu** (`DesktopBackground.Menu`, tested; worded by `AppHost.DesktopMenuLines`, the one builder for it and a
  card's): **View ›** ([S-5557]), **Sort by ›**
  and, while there are several views, **Find icon** ([S-24959]), **Refresh** ([S-5554]); then **Paste** and **Paste shortcut** while the clipboard holds files (Paste is
  Ctrl+V's own paste, [S-5545]; Paste shortcut [S-23883]) and
  **New ›**: Folder, Shortcut (Windows' Create Shortcut wizard, the shell's `NewLink`), then the shell's New
  file types (`ShellNewTemplates`, the folder widget's, [S-1331]; made through `IShellFileOps`); then
  **Display settings** and **Personalise** (Windows Settings' pages) and, where Windows Terminal's `wt.exe`
  alias is there, **Open in Terminal** (in the desktop folder); then Themia's own lines ([S-5551], the first of them [S-25085]); then
  **Show more options**. One separator between the groups, never two in a row and none at an end. **Undo …**
  after Paste shortcut while Ctrl+Z would take back a desktop file step ([S-13103]); no **Group by**. *(Until
  2026-11-19: "Undo is not offered".)* View › is complete as Explorer's ([S-5557]). What a command brings (a paste, a new folder or file) lands where the click was ([S-5591]).
  **Show more options** (and Shift+F10, and Shift held at the right-click, [S-5545]) opens **the shell's
  classic menu**: for icons the `IContextMenu` of the selected desktop items (`ShellContextMenu.ShowForItems`,
  every extension's lines, Send to and Open with filling themselves through `IContextMenu2/3`'s messages; its
  Rename is the desktop's box, [S-5543]); for empty desktop the desktop root's
  `IShellFolder::CreateViewObject` menu (`ShowForDesktop`), New ›'s owner-drawn lines forwarded, **with
  nothing of Themia's in it** (its View, Sort by, Refresh and Themia's lines are on the Windows 11 menu;
  until 2026-11-14 they were put into the classic popup, which was the only menu). Debug: `--render menu`
  draws the Windows 11 menus ([S-1747]); `--check desktop-menu <out.txt>` writes the background menu's lines,
  the Windows 11 menu's and then the classic one's, never showing a menu or running a command. Not
  exercised on a live desktop in this change: the keyboard reaching the flyout over the surface (which
  does not activate outside edit mode), the flyout turning round at a screen's edge (the icon row below the
  list when it opens upward, the framework's), each shell command (Share, the pins, `pastelink`, `NewLink`,
  Open in Terminal), and the classic menu opening after the Windows 11 one has closed.
- **[S-5549]** **Drags out**: a desktop icon's move that leaves the desktop or reaches a drop target on it
  ([S-11878]) drags the selection's icons (the icon alone when it is not selected). **How it starts**: as XAML's own
  drag, `UIElement.StartDragAsync` with the pointer of the very `PointerMoved` the card decided it in, called inside
  that handler after the card let the pointer go (`WidgetCard.DragOut` to `IDesktopIconView.DragOut`, through the
  SDK's one helper `ItemDrag.StartAsync`, which the folder's drag-out uses too, [S-1332]); the element's `DragStarting` fills the drag. *(Until
  2026-11-14 an OLE loop of our own, `DoDragDrop`/`SHDoDragDrop`, posted to the dispatcher: a WinUI
  island gets the mouse as pointer input and keeps the pressed pointer, so that loop saw no mouse while
  the press lasted; nothing followed the pointer, the drag began at the release and ended at the next
  click.)* **Where it lands on Themia's own surface**: XAML routes a drag of its own process to its drop
  events, never to the surface's OLE target ([S-1020]; seen live 2026-11-14: the drag ran and ended with
  nothing, the target unheard), so the surface's root allows drops and its `DragOver`, `Drop` and
  `DragLeave` feed the same routing (`DesktopWindow.AttachOwnDrags`), only while one of our drags runs
  (`ItemDrag.Running`); a drag from another program still arrives through OLE. Over the place its icons
  would only move, the drag shows its picture with no glyph and no caption (`DragUIOverride`). The host
  owns the drag's state from `IDesktopItems.BeginDrag` (the selection rule, the keys
  and widgets in it, the surface it leaves, the pointer's place, what it offers) to `EndDrag`, which the
  view calls on every way out (dropped, cancelled with Escape, a start XAML refused, anything thrown);
  a drag that never ended is replaced by the next one, never a reason to refuse it, and an old drag's
  end clears nothing of a newer one (the offer is the drag's identity). **A drag ends on three signals,
  whichever comes first** (`ItemDrag.StartAsync`; 2026-11-14: the log showed "a drag of desktop icons
  begins while an earlier one never ended" in normal use): XAML's own completion of `StartDragAsync`; the
  source element's `DropCompleted`, a second signal of the same end; and the source element leaving the
  tree while the drag runs (`Unloaded`: a drop that moved the icon to another display's view takes away the
  very view that started the drag, and an operation whose source is gone has nothing to complete on). The
  later ones are ignored. Which path left drags open could not be told from reading the code (a drag
  cancelled by a second press, a release before `DragStarting`, a picture that never arrives and the view
  detached mid-drag are the candidates; an exception and a refused start already ended it), so each step
  is traced at debug level under `item-drag` ("drag: asked of XAML", "starting", "ended by …", "never
  started"), and the host's warning stays for a real leak and now says what is known of the drag that did
  not end: how long ago it began, how many icons, whether its drop on the desktop was seen, whether its
  surface is alive. Not confirmed on a live desktop. The originals stay drawn,
  selected, while it runs. **The picture** under the pointer is the held icon's the move it came from composed ([S-13047];
  the move itself showed none on the desktop, [S-16460]): the held icon alone, never the others stacked behind it nor their number ([S-13048]; Explorer's picture of one item,
  [S-5564], [S-5565]). It is **there with the drag**:
  composed before `StartDragAsync` is asked (`ItemDrag.StartAsync` draws the bitmap first; the host's
  `DesktopWindow.DeskDragPicture` composes the pixels the held icon's view keeps, `IDesktopIconView.DragIcon`,
  rendering nothing) and handed over synchronously in `DragStarting` (`DragUI.SetContentFromSoftwareBitmap`,
  no deferral), held at the pointer's place in it (`DragPicture.Anchor`, in DIPs at the display's scale,
  the bitmap at that scale's resolution). *(Until 2026-11-14 the dragged icons were rendered with
  `RenderTargetBitmap` under the drag's deferral after it had begun, each in its desktop place with its
  name, so the drag showed nothing for a moment, then every icon spread out: "the ghost preview … only
  appears after some time … if you drag and drop multiple items it looks off".)* Measured: composing a
  ghost of 12 at 150 % takes about 8 ms on this PC (`--render desktop` prints it; 200 runs); "drag: starting"
  in the log at debug level gives the time from the drag being asked for to `DragStarting` and the
  composing time, on the live desktop. Without a picture (the held icon has none yet) the drag shows
  the pressed icon as XAML draws it.
  **What it carries** is [S-5586], put on the drag's `DataPackage` (`ItemDrag`): the files and folders
  as storage items (every OLE target reads them as `CF_HDROP` and shell items) through a deferred
  provider, each path looked up as its `StorageFile` or `StorageFolder` on the thread pool only when a
  target asks, so starting a drag reads no file (one that is gone by then is left out, logged); and
  always a marker format of ours (`Themia.ItemDrag`), the only thing a drag with no file carries, which
  every other target refuses. The allowed operations are `DesktopCommands.DragEffects`. On the desktop
  itself the drag is the surface's ([S-1022]: read from its offer, never from its data object).
  Onto Explorer, an app or the Recycle Bin the target does what it does. Over another desktop
  icon the drop is forwarded to what that icon stands for ([S-5587]: a folder, an app, a link to one,
  the Recycle Bin, a drive, of either source) through its own shell drop target (`IShellItem` bound to
  `IDropTarget`, the drag's `ForwardOver`/`ForwardDrop`), that icon drawn as the drop target while it
  answers, one at most (`IDesktopItems.SetDropTarget`); an icon without a drop target refuses (asked
  once per hover), and an icon in the drag takes no drop of itself: there the icons move ([S-5546]),
  as on empty desktop. Dropped on empty desktop, from outside, the drop goes to the user's desktop folder
  through the shell's own drop target (copy, move, link, the right-drag menu, virtual files from
  Outlook or a browser), landing per [S-5591]; dropped from outside onto an own icon that waits for its
  target, the dropped thing becomes its target ([S-9508]). *(Retired 2026-11-14: the shell's default
  drag image for every drag, and the move cursor over empty desktop; a Shortcut could not be dragged
  outside edit mode at all.)*
- **[S-5550]** **Who has the keys**: a press on an item gives its card the keyboard lease ([S-800]),
  a press on empty desktop gives it to the desktop's items on that surface (the surface takes the
  foreground and drops `WS_EX_NOACTIVATE` while it holds them, [S-800]'s rule); either way the keys
  above go to the one selection. Escape ends the hold and hands the keyboard back; a click on
  another app or a card ends it. The selection stays (drawn inactive) when the keys go elsewhere.
- **[S-5551]** **Themia's lines in the background menu**: empty desktop's Windows 11 menu ([S-5548])
  holds **Edit mode** (turning edit mode on, [S-65]: the line every right-click menu has, as Ctrl+Alt+W) and
  **Add widget** (edit mode on, then the add page under that display's bar, [S-11707], as the surface
  menu's Add widget, [S-1744]), so edit mode is reachable with no widget on screen and no shortcut known.
  One group where Windows puts an app's lines: after Display settings, Personalise and Open in Terminal,
  before Show more options, a separator on either side (`DesktopBackground.Menu`). Their words are Themia's
  ("Add widget" is the bar's own). They are not in the shell's classic menu. *(Until 2026-11-14: "Edit
  widgets", and both lines inserted into the classic popup after its paste group, `DesktopBackground.Slot`.)*
- **[S-24160]** **Add icon stands right after Add widget** (owner, 2026-12-26: "right click desktop context menu should have add icon
  as well"), with the word and the icon of the bar's button: in the background menu, where it turns edit mode on and opens the icon
  gallery on that display ([S-23460]) as Add widget opens the other, and in edit mode's menu of empty surface ([S-1744]). A widget's
  menu has it in Desktop › ([S-23692]). Tests `S5548_`, `S5551_S24160_`, `S1744_`, `S23692_`; `--render menu`.
- **[S-5552]** **New › renames what it made**, as Explorer does: a line of the Windows 11 menu's New ›
  (Folder, a file type; what it made is known by name), Compress to ZIP file ([S-5582]), and a command
  chosen in the classic menu's New › (the submenu that holds New › Folder, `DesktopBackground.IsNewCommand`)
  expect their arrival at the click ([S-5591]; the ZIP at the next free cell) with `Renames`; the first item that lands for it is selected and its rename box opens
  ([S-5543]) once the reconcile that placed it is applied. A paste, a drop or any other command renames
  nothing.
- **[S-5553]** **The keyboard after Win+D** stays where Windows puts it. Show desktop makes
  Explorer's desktop window the foreground (the z-order controller hears it and lifts the surfaces
  over it, [S-33], so the items stay visible and take clicks) and Explorer gives the keyboard to its
  own icon list, hidden. Themia cannot take the keyboard there properly: `SetForegroundWindow` is
  refused to a process that did not receive the last input (the Win+D was Explorer's), and the ways
  around the foreground lock (attaching to Explorer's input queue, a synthetic key press, a timer
  retrying) are exactly the hacks Themia does not use. So after Win+D the first click on Themia's
  desktop (an item or empty desktop) gives it the keys ([S-5550]), and from then on arrows, Enter, F2
  and the rest work as on Windows' desktop. Until that click, keys typed go to Explorer's hidden list:
  a manual pass checks what Explorer does with them.
- **[S-5554]** **Sort by and Refresh** (user request 2026-11-13: the same menu as Windows' icons):
  empty desktop's menu opens with **View ›** ([S-5557]), **Sort by ›** (Name, Size, Item type, Date modified) and **Refresh**,
  then a separator, before Paste and New › (`DesktopBackground.Menu`, [S-5548]). Refresh reads the desktop
  again, as F5 ([S-5545]). A Sort by line arranges the desktop icons, of both sources, of the view that display shows
  ([S-5555], [S-5556]): one undo step of the arrangement, never a file operation; the line last chosen
  carries Explorer's dot ([S-5596]). Their words are Themia's (English only so far).
- **[S-5557]** **View ›, complete as Explorer's** (2026-11-14): the menu's first line is **View ›**, where
  Explorer's own desktop menu has it, holding **Large icons**, **Medium icons** and **Small icons** (one of
  a set: the size in force carries Explorer's dot; choosing one sets the icon size of the view in sight there, [S-5593], [S-24430]), a separator, **Text below icons**, **Text beside
  icons** and **Icons only** (a set of their own, the layout in force with the dot, [S-13970]; as File Explorer's
  View lists its layouts after its sizes), a separator and **Auto arrange icons**, a
  one-shot with no check mark that packs the icons now ([S-5594]); then **Align icons to grid**, checked while the view in sight has its icon
  grid on ([S-25100]), and only then the space it keeps, a set of its own between separators: **Compact spacing**, **Normal spacing**, **Wide
  spacing** ([S-25101]). Last **Show desktop icons**, checked while this display
  shows them ([S-24803]). *(From 2026-11-15 until 2027-01-02 there was no Align icons to grid line: every icon stands on the tiles,
  which is still so, [S-5595].)* Sort by › is always
  there. A line is a command with its check mark or its dot, a submenu with its
  own title of such lines, or a separator (`DesktopMenuEntry`: `Checked`, `Chosen`; `DesktopMenuGroup`;
  `DesktopBackgroundFacts.Of` reads the icon size and the sort from the state). Their
  words are Themia's (English only so far). `--check desktop-menu` writes a checked line as `[x]` and the
  chosen one of a set as `(o)`. Tests `DesktopSortTests.S5593_`, `S5594_`, `S5596_`.
  ([S-1407]). An icon that opens nothing (one that waits, a refused target, a layout with no app) is
  left out. At most 15 at once, the rest logged.
- **[S-5582]** **The menu for a selection** (`DesktopCommands.Menu`, tested): Windows 11's menu ([S-5548])
  for every source, its lines a pure rule, worded and drawn by the builder the folder widget's file menu uses
  (`FileMenuEntries` in the SDK, [S-6416]: one model, one drawing). **Desktop items that are files, folders
  or links**: Explorer's file menu, the SDK's one rule (`FileMenu.Item` on the desktop). Icon row: Cut, Copy,
  Paste (one folder: into it; greyed with nothing to paste), Rename (greyed for several, [S-23695]), Share (files only, the shell's
  `Windows.ModernShare`), Delete. List: Open, Open with › (one file: the recommended apps, then Choose another
  app), Open file location (one link: its target in Explorer), Pin to Quick access (folders), Pin to Start (one
  folder, program or link), Compress to ZIP file (one ZIP in the user's desktop folder, named after the icon the
  menu was opened on, [S-6419], landing with its rename box open), Copy as path (quoted), Properties.
  **With a shell item among them** (This PC, the Recycle Bin): Open, **Empty Recycle Bin…** (the bin alone; off
  while there is nothing to empty), Properties; Cut, Copy, Rename and Delete greyed in the bar ([S-23695]), which Explorer refuses them.
  **One own icon**: Rename (its label, [S-5584]) and Delete (its widget, [S-5583]) in the icon row; Open (Open
  layout for a layout; off while it opens nothing); what its kind offers: a layout **Edit layout…**
  (off while the editor cannot open), a web address or a Settings page **Copy URL**, a path **Open file
  location** and **Copy path**, the Recycle Bin **Empty Recycle Bin…** (Windows asks first, [S-4863]) and Copy
  path, a Windows location Copy path, one that waits or is refused nothing; then **Properties…**, which enters
  edit mode with that icon's widget selected, so its page opens ([S-2340], [S-9509]), as Alt+Enter with an own
  icon focused does. **Several own icons**: Open (off when none opens), Copy path where every one has a path to
  say, Delete in the bar. **A selection of both sources**: Open
  and, where every one has a path to say, Copy path; Rename and Delete greyed. **Every menu** then holds, after a separator,
  for several icons **Create fence from selection** ([S-13008], [S-21750], [S-24966]), while there is another view **Move to view ›** ([S-24958]), then
  **Edit mode** ([S-65]), and last, after another, **Show more options** where the shell
  has a classic menu for the selection: for desktop items theirs, for one own icon whose path is there that
  path's (the shell's own lines for the target, its Rename and Delete the target's), for any other own icon
  and a selection of both sources none (`DeskMenu.Classic`). Never two separators in a row and none at an end.
  **Every command runs what its key runs** on the selection the menu was opened for ([S-5545],
  [S-5583]..[S-5585]): Cut and Copy the selection's clipboard rule, Delete the selection's delete, Rename F2's
  box, Open the selection's open, Properties Alt+Enter's; Paste into a folder icon is Ctrl+V's paste with that
  folder as its destination. The keys beside the lines are the ones the desktop answers (Enter, Ctrl+X, Ctrl+C,
  F2, Delete, Alt+Enter, Shift+F10; `FileMenu.Accelerator`). Copy path and Copy URL copy each icon's path or
  address on a line of its own. The Menu key opens the same menu at the focused icon, Shift+F10 the classic one
  ([S-5545]). Not there, though Explorer's has them: the cloud pins on a OneDrive desktop (the folder widget has
  them, [S-6416]) and app-added lines (under Show more options). "Properties…" is English only so far.
- **[S-5583]** **Delete** (`DesktopCommands.Delete`): the selected desktop items' files go to the
  shell's own delete as [S-5545] says (its prompt; Shift for good; a shell item is no file and is
  never deleted). The selected own icons' widgets are removed in one undoable step, with the undo
  notice offered as edit mode's delete offers it ([S-881]): no prompt, and nothing of their targets is
  touched. A selection of both does both. The menu's Delete ([S-5582]) is this same delete.
- **[S-14320]** **What Delete removes** is one table, `DesktopDelete.Of` (Core, tested), given edit mode. **Outside edit
  mode**, on the desktop's keys and an icon's menu, it acts on the desktop's one selection, icons alone ([S-12950]): the
  desktop items' files go to the shell's own delete as [S-5545] says; the own icons' widgets ([S-5583]) are taken off the
  desktop in **one undoable step** of the one history (`AppHost.RemoveWidgets`, the path edit mode's Delete takes too: the
  undo notice, [S-881]). Shift changes nothing for an own icon (it has no Recycle Bin; the step is the way back). The
  files' step is the shell's own, seen when they are gone ([S-5597]), so a mixed delete is two steps. **No other widget is
  ever removed there**: it is in no selection, and the table drops it if one were handed in. In edit mode the icons go the
  same way ([S-24802]) and every other selected widget is removed too (a fence's items stay where it showed them, [S-13009]).
  *(From 2026-11-20 to 2026-12-25 Delete removed selected cards outside edit mode too, while Lock widgets was off.)*
  Tests `DesktopDeleteTests.S14320_`, `S12950_`; `--check desk-select` (host-level).
- **[S-5597]** **Ctrl+Z puts a deleted item back** (owner, 2026-11-16: "when i deleted a folder from the desktop
  for example it should be possible to bring it back with ctrl z"), as Explorer's own Undo Delete: a delete of
  desktop items that sends them to the Recycle Bin (Delete, the menu's Delete; not Shift+Delete, which deletes for
  good) is one step of the undo log ([S-885], `UndoAction.DeleteDesktopItems`, "Undid delete"), recorded when a read
  of the desktop sees them gone (`AppHost.DeletedBy`: a cancelled prompt records nothing); the step's layout holds
  their icons where they stood in every view, and the step carries the record (`DesktopDeleteStep`, an
  `IUndoEffect` the log carries both ways: their keys, paths and when the delete was asked). **Undo** (Ctrl+Z in
  edit mode or on the locked desktop): each item put back from the bin to its path through the bin's own Restore
  (`RecycleBinItems.Restore`: the bin's item, its shell menu's `undelete`), the bin's item being the one this delete
  made (`DesktopDeleteUndo.Match`: deleted from that path, case aside, no earlier than the delete less 5 s, the
  earliest such; the bin's own record of it, the `$I` file beside its copy, read by `RecycleBinInfo.Parse`, both of
  its versions); an item whose copy the bin no longer holds, or whose path is taken now, is left (never put over
  something: `DesktopDeleteUndo.Plan`) and a notice says how many could not be put back. The icons come back at the
  spots they stood (the step's layout) and stay there till the items are listed again (`DesktopReconcile.Plan`'s
  `expected`), so they are no arrival. **Redo** (Ctrl+Y, Ctrl+Shift+Z): the items back at their paths recycled again
  through the shell's delete (its prompt as the user set it up); a cancelled prompt takes no step; an item it left
  gets its icon back. The step is taken even where nothing could be put back (its icons go again with the next read).
  Tests `DesktopDeleteUndoTests.S5597_` (the record, both versions and refusals; which copy; what is left; the log
  carrying the record both ways; a refused file side keeps the step; the icons waiting). Live pass: the bin's Restore
  and the shell's prompt run only on a real desktop.
- **[S-5584]** **F2** (`DesktopCommands.Rename`): on a desktop item the shell's rename of the file
  ([S-5543]); on an own icon its **label**: the same box on its widget, the name typed set as the label,
  an empty name or the one its target gives clearing it so the icon follows its target again, one undo
  step (`OwnIconNameStep`, which carries both names: no layout step restores a widget's content) and none when nothing changed, and never a refusal. On a shell item, or with nothing focused,
  nothing. The menu's Rename and a screen reader's value ([S-5570]) follow the same rule.
- **[S-5585]** **The clipboard** (`DesktopCommands.Clipboard`): Ctrl+C puts the selected desktop
  items' files on the clipboard, and with them each own icon's path target that is there, each path
  once. Ctrl+X cuts the desktop items' files only: **an own icon adds nothing to a cut**, since a cut
  would move its target away and the clipboard holds one effect for all it carries. With no path to
  put there the clipboard is left as it was.
- **[S-5586]** **What a drag carries and allows** (`DesktopCommands.Drag`, [S-5549]): to another target
  (a folder, an app, the Recycle Bin, Explorer) the dragged desktop items that are files, folders or
  links (a `.lnk` as the link file itself) and each own icon's path target that is there, as full paths
  (`ItemDragOffer.StoragePaths`: a drive's or a share's, each once). **A shell item** (This PC, the
  Recycle Bin, any `::{CLSID}` key) is no file: beside files it moves on the desktop with the rest and is offered to
  no other target (a storage item cannot stand for it, and a second, hand-built `Shell IDList Array`
  beside the one Windows makes for the storage items was not risked); by itself it is handed over as [S-23880] says. It allows copy, move and link while
  only desktop items give it files; **never a move when an own icon's path is among them** (copy or
  link: its target is never moved away); and with no file at all it carries nothing and allows nothing,
  so everything but the desktop refuses it (it is then started with a move alone, which only the
  desktop's own move answers, `DesktopCommands.DragEffects`, [S-5546]).
- **[S-5587]** **What a drop onto an icon is forwarded to** (`DesktopCommands.DropTarget`), that
  target's own shell drop target ([S-5549]): a desktop item itself (a folder takes the files, a program
  opens them, the Recycle Bin deletes them); an own icon's path target when it is a local path that may
  be looked at; an own icon on the Recycle Bin, the bin's item under the desktop
  (`::{645FF040-5081-101B-9F08-00AA002F954E}`). Every other own icon (a web address, a Settings page, a
  Windows location, an app layout, a refused target) forwards nothing and refuses the drop, but one
  that waits for its target takes the drop as its target ([S-9508]). Nothing is probed to decide it.
- **[S-5590]** *Retired*: D3's plan, now [S-5551]..[S-5575].
- **[S-5591]** **Where an arrival lands** (`DesktopLandings`, `DesktopGrid.Arrive`): a drop on empty
  desktop names the files it brings (the drag's file names and virtual file names) and the point;
  when they arrive, their widgets go to the view of the display it was dropped on, centred on the
  point on the grid or at the free spot nearest to it ([S-11876]), other views
  getting none ([S-5520]'s step 3 with its own view and point). A paste names its files and lands at
  the last press on that display's empty desktop, else at its first free spot; a background-menu
  command (New ›, Paste) expects whatever arrives next at the click. A hint that names nothing is
  dropped by the next press on the desktop, a newer hint replaces an older one, and an arrival no
  hint names lands as [S-5520] says.

Needs a manual pass: the view settings of 2026-11-14 ([S-5592]..[S-5596]) were checked by tests, renders
and the Native AOT publish only: the three icon sizes beside Explorer's own desktop (Large and Small are
derived cells), every icon refitting and keeping its place as the size changes on one and on two displays
of different sizes, Ctrl + wheel reaching the surface, Auto arrange icons packing a live desktop (2026-11-15:
not run live), the dots and check marks in the live menu, and an arrival of each kind (a new file, a
paste, New ›, a drop from outside) landing beside a widget. The merge of the two kinds (2026-11-14) was checked by tests and renders only.
The drag's start as XAML's drag (2026-11-14, [S-5549], [S-1332]) was built from the diagnosis of the
old loop and checked by build, tests, `--check drop` and the Native AOT publish only: that
`StartDragAsync` takes over the held press, that the surface's OLE target sees the drag, the picture's
place under the pointer at 100 % and at a scaled display, the missing mark and caption while icons
would move, Escape, and a drop of the storage items on Explorer, an app and the Recycle Bin all need
the live desktop.
None of the drag gestures ([S-5546], [S-5549], [S-5586], [S-5587]: the picture of the dragged icons,
the missing mark and caption while they would move, a move across displays, a drop onto a
folder, an app and a Recycle Bin icon of either source, a drag out to Explorer, a drag of own icons
with no file refused everywhere else) and nothing of the desktop icons' menu ([S-5582]: a file, a folder,
a shell item, one own icon, several, a selection of both, each line, Properties… entering edit mode, Show more
options) was exercised on a live
desktop in that change; nor Delete with its undo notice, F2 and Ctrl+C on own icons, and Narrator over both. The module's `SPEC.md` lists them.

### What the clicks do

(The owner, 2027-01-01, of Stardock's Fences: double-click the desktop to hide it, "implement single click open too".)

- **[S-24967]** **A double-click on the empty desktop** does what General, Desktop says (`AppPreferences.DesktopDoubleClick`): **Hide
  everything** (the default, [S-24969]), **Hide icons and fences** (the display's own switch, [S-24803], so it is kept over a restart and
  Show desktop icons brings them back too), **Open something** ([S-24970]) or **Do nothing**. Each is that display's alone: a second
  display keeps what one works with. Tests `SettingsMenuTests.S24967_`, `--check desk-files --part clicks`.
- **[S-24968]** **What counts as one**: two plain left presses on empty desktop outside edit mode, within Windows' double-click time and 8
  DIPs of each other (`DoublePress`, [S-24770]), carried out as the second is let go, unless it drew a band. The first has cleared the
  selection as any click there. Never on an icon, a widget or a fence, its empty body included, nor with Ctrl or Shift.
- **[S-24969]** **Everything hidden** (`HiddenDisplays`): no icon, fence or widget of the display is drawn or selected; the view bar, which
  says that Themia runs, and every place stay. It is never stored: Themia started again shows everything, for nobody remembers a click of
  last week. Back it comes with the next double-click on that display whatever the setting says by then, with **Show icons and widgets**, the first line of the
  desktop's own menu while it is hidden, with edit mode, with another view on that display, and with anything the user puts there (a paste,
  a drop, New ›, a fence, a widget, Move to view, an icon found by Ctrl+F; a file another program puts on the desktop brings nothing back). The first time since Themia started a notice says so and offers
  Show again. Tests `DesktopClicksTests.S24969_`, `--check desk-files --part clicks`.
- **[S-24970]** **It opens something**: a program, a file, a folder or any other target of an own icon ([S-9509]), typed or picked, and for
  a program the **arguments** it is started with (a user misses Directory Opus on this gesture). Opened by the one launcher, away
  from the UI thread, a notice where it does not open. Arguments are the one exception to [S-6913]'s "never a command line", and a narrow one
  (`ShellLauncher.OpenProgram`): for a path to an `.exe` alone, which no shell reads (`LaunchTargets.IsProgram`; not for a `.cmd`, a
  script or a shortcut), handed to Windows beside the file and never in one string with it, no control characters, at most 2048 letters.
  **An imported file never brings them**: what is opened stays this PC's (`SettingsTransfer.Apply`), or a settings file from elsewhere could
  name a program for the next double-click. Tests `DesktopClicksTests.S24970_`, `SettingsMenuTests.S24970_`.
- **[S-24971]** **One click or two open an item** (General, Desktop, Open items with; `AppPreferences.OpenItems`): **Windows (…)**, the
  default, File Explorer's "Single-click to open an item" as the shell keeps it (`SHGetSetSettings`, read only, read again when Explorer's
  options change; double where it says nothing), **Single click** or **Double click**. It holds for the desktop's icons, own ones, those in
  fences, a fence of a search, and the file lists. Tests `SettingsMenuTests.S24971_`.
- **[S-24972]** **Where one click opens**, it opens as the button is let go, so a press that moves is still a drag and a press on empty desktop still
  a band; with Ctrl or Shift a click only selects; the second click of a double-click opens nothing more; a slow second click on a name does
  not rename ([S-23204]), F2 and the menu do. Pointing at an item does not select it, as Explorer's own does after a while: on a desktop the
  pointer is always over something.
- **[S-24973]** **A widget or an own icon may always open with one click**: **Always open with one click** on its page;
  off, it follows the setting above. What was stored as "Double", the only other choice until 2027-01-02, is Default. Tests `DesktopCommandsTests.S24973_`.
- **[S-24981]** **Show as widget** (owner: a folder as a widget), in the menu of one folder on the desktop or in a fence: a Folder widget
  of that folder at its kind's own size on the free place nearest to the right of the icon, or of the fence that holds it (`FolderBeside`; with no
  free place over what is there, inside the screen). The icon stays, and with it the one place that says where the folder is; the folder is not touched;
  one undo step. It counts as any widget against the free plan's limit. Tests `DesktopClicksTests.S24981_`, `DesktopCommandsTests.S24981_`,
  `--check desk-files --part clicks`.

Needs a manual pass on the live desktop: the double-click itself (mouse and touch), and one click with Explorer's own option switched while Themia runs.

## Fences on the desktop (FENCES)

Stardock Fences' feature, not its look (the owner, 2026-11-19: "think about how we could integrate something like fences
... to create a group of icons with a header. it should also be build as a widget that can be created like fences does
it"): a **fence** is a widget, the kind `fence` (`src/Widgets/Themia.Widget.Fence`, its own look and gestures in its
`SPEC.md`, [S-10900]..[S-10920]), that holds real desktop items in a box with a title bar of its own. This section is the
desktop's side: which items stand where, and how they get there.

Owning files: `Themia.Core/Desktop/DesktopFences.cs`, `Themia.Core/Desktop/FenceCells.cs`, the fence parts of `DesktopReconcile.Plan.cs`, `DesktopViews.cs`,
`DesktopLanding.cs` and `Model/LayoutHistory.cs`; `Themia.Sdk/Model/Configs/IHoldsDesktopItems.cs`,
`Themia.Sdk/Files/FenceRules.cs`, `Themia.Sdk/Widgets/FenceGrid.cs`, `Themia.Sdk.WinUI/Modules/IDesktopFences.cs`;
`Themia.App/Services/AppHost.DesktopFences.cs` and the fence parts of `AppHost.DesktopDesk.cs`,
`Shell/DesktopWindow.Desktop.cs` and the fence parts of `DesktopWindow.Selection.cs` and `.Layout.cs` (the move's drop cell, the
paint order, the icons a fence does not show). Tests `DesktopFencesTests`, `FenceGridTests`, `FenceRulesTests` (Core), the
module's `FenceTests`.

- **[S-13000]** **A fence holds desktop items by their keys** (`IHoldsDesktopItems`, the SDK's config contract: `Items`,
  in the fence's order, each the desktop's key, [S-5510]; `Rules`, `RolledUp`, `Scroll`, `Sort`, `Name`; no height: the arrangement holds a fence's box, [S-19610]). The
  host's rules read and rewrite it without knowing the module, as they do `IDesktopItemConfig`. A fence asks the host through
  `IDesktopItems.Fences` (`IDesktopFences`: roll up, scroll, its cells, rename, remove, drops of files, paste, a new folder),
  never edits its own items. It is a normal widget otherwise: it moves (by its title bar, [S-10904], its icons with it,
  [S-13042]), stands on the grid, is drawn in Liquid glass and the design's looks, is moved, selected,
  copied, cut and deleted in edit mode alone, as any widget ([S-12950]; its icons are the desktop's everywhere). It
  is drawn at scale 1 whatever the display's or its own scale, as a desktop icon is (`WidgetScale.For`): its body is icon
  cells.
- **[S-13001]** **One place per view**: a fence lives on one view; on that view each item it holds is a desktop icon of
  that view (its one item widget, [S-13015]) that the fence lays on a cell of its body ([S-13040]), and **never a free icon**
  besides; an item in a fence is always shown with its fence
  (`DesktopViews.Free` is the item widgets no fence holds; `Shown` = `Free` and the fences' items, `DesktopFences.Held`).
  No other view has it ([S-24950]). Tests `DesktopFencesTests.S13001_`.
- **[S-13002]** **Load** (`DesktopFences.Repair`, after every config's own repair): in each fence an invalid key and a
  repeat go; an item in two fences of one view stays in the first (the view's order) and leaves the others; an unusable
  negative scroll or an unknown sort is dropped; its rules are made whole (`FenceRules.Repair`: unknown
  or repeated types go, an extension is made `.ext` or goes, at most 32; the name text trimmed, at most 100 characters; a further rule of an unknown kind goes, [S-25000]); a
  held item with no icon on its view gets one ([S-13044]). Each repair is said. Items no longer on the desktop are the
  reconcile's ([S-13003]): load has no listing. Tests `DesktopFencesTests.S13002_`, `FenceRulesTests.S13002_`.
- **[S-13003]** **The reconcile keeps fences current** ([S-5520]): an item renamed in Explorer keeps its place in its fence
  under the new key; an item no longer listed (deleted, moved or renamed away) leaves every fence, unless an undo is
  putting it back (`expected`, [S-5597]); the plan names those entries (`DesktopPlan.FenceGone`). Not an undo step: the
  disk changed. Tests `DesktopFencesTests.S13003_`.
- **[S-13004]** **Rules** (Fences' own, kept small; `FenceRuleSet`, `FenceRules.Matches`): **New items of type…** (Images,
  Documents, Installers, Archives, Videos, Music by their extensions, Shortcuts and Folders by the item's kind, and the
  user's own extensions) and **Name contains…** (case aside). A new desktop item with no landing spot arrives in the first fence ([S-25005]) whose rules it
  matches, of its own view and then of the others ([S-24953]); with none it lands free ([S-5521]). A drop, a paste or New › at a point of the free desktop lands
  there, never routed. A shell item matches nothing but a fence of all items ([S-24808]). Tests `DesktopFencesTests.S13004_`, `FenceRulesTests.S13004_`.
- **[S-24808]** **All items** (`FenceRuleSet.Everything`; its own view's alone, [S-24953]; owner, 2026-12-30: "the desktop icons should get placed into a fence as well in the
  default view"): the first line of a fence's rules. On, the fence takes every new desktop item, This PC and the Recycle Bin too,
  whatever the other rules say, and their lines are not there. Not for a search, which has no such line. The first-run Home has
  one, named "Desktop", so the first read of the desktop puts every icon in it. Tests `FenceRulesTests.S24808_`, `NoticesBootTests.S24808_`.
- **[S-25000]** **Further rules** (owner's Fences list, 2027-01-02: "build better sorting rules"; `FenceRuleSet.More`, `FenceRule`): beside the file types, the
  extensions and "Name contains", a fence sorts by the **name** as the desktop shows it (contains, does not contain, starts with, ends with, is exactly; case aside,
  a letter written with its accent apart the same letter), by what a **shortcut** points to (contains, starts with), by a file's **size** (larger, smaller than; at the line
  neither) and by the day it was **made** or **changed** (newer, older than a number of days). Each can be turned round ("not"). A folder and a shortcut have no size: no size
  rule matches them, and one turned round does. Windows' own icons match none of them, turned round or not. A rule with no text yet does not count. At most 16. A fence stored
  before has none and takes what it took. A search ([S-13023]) has none: it asks Windows' index. Tests `FenceRuleTests.S25000_`, `FenceTests.S25009_`.
- **[S-25001]** **Size, days and target are read with the desktop, and only while a rule asks for them** (`FenceFactsReader`, `DesktopItem.Facts`): off the UI thread, in the same
  read as the names. Not read: anything on a network path or a drive that is not in this PC (a desktop Windows keeps on a server), and the target of a shortcut that is in
  the cloud alone (reading it would download it). What is not read is **not known** (`FenceRules.Judge`: a third answer): such an item is not taken, and a fence that has it
  keeps it, unless another rule settles it. What the rules take can't be let go free either ([S-25127]). Tests `FenceRuleTests.S25001_`, `FenceSortingTests.S25001_`.
- **[S-25002]** **A shortcut's target is what its own file says** (`ShortcutTargets`): the `.lnk` is read as bytes, a `.url` as text; the target is never started, resolved or looked
  for, so one on a server that is gone costs nothing. A path with variables is spelled out; a Store app's shortcut names no path and has no target.
  Kept by the shortcut's own time and size, so it is read once. Tests `ShortcutTargetsTests.S25002_`, `FenceRuleTests.S25002_`.
- **[S-25003]** **Days are the calendar's, and change at midnight**: today is the first ("newer than 7 days": today and the six before), a date still to come is today. While a collecting
  fence asks for days, one timer waits for the next midnight; then, and when the clock or the zone is changed or the PC wakes, the desktop is read once and the fences take and let go.
  Any read of the desktop (a file came, was saved or went) does the same for sizes and targets (`DesktopFences.WouldCollect`: nothing changes, nothing is done). No step of undo: the
  desktop changed. A fence for new items judges a file once, as it arrives. Tests `FenceRuleTests.S25003_`, `FenceSortingTests.S25003_`, `FenceTests.S25009_`.
- **[S-25004]** **Any rule or all rules** (`FenceRuleSet.Combine`): asked once there are two. The chosen file types and extensions are one rule together, the name's text one, each further rule one.
  All items is above them all. Tests `FenceRuleTests.S25004_`, `FenceTests.S25009_`.
- **[S-25005]** **Which fence comes first** (`FenceRuleSet.Place`, `DesktopFences.Sorting`): the fences of a view with rules, in one list on each one's page ("If several fences match"), moved there as every list's
  rows are; a fence never placed comes after those that are, in the view's order. The first that matches takes the item, new or loose. Fences of other views come after them ([S-24953]), and
  what a fence has it keeps ([S-25126]). Tests `FenceSortingTests.S25005_`.
- **[S-25006]** **Sort the desktop now** (`DesktopFences.SortNow`): a fence for new items takes what is there already, once: the loose icons its rules match, of its view and, as for a new file, of the
  others ([S-24953]), never one another fence holds. One undo step, with a notice that takes it back and says how many came from which view. Tests `FenceSortingTests.S25006_`, `FenceTests.S25009_`.
- **[S-25007]** **How many match now** stands on the page and follows the desktop while it is open (`IFenceSorting.Count`, over the listing in memory: nothing is read for it); beside Sort the desktop now, how many
  it would take. Tests `FenceSortingTests.S25006_`.
- **[S-13005]** **Into a fence**: an icon (or several) moved onto a fence's body lands on the cell under it and is the
  fence's at the place that cell stands for ([S-13041]: the desktop's one move and drop computation; several all of them,
  by where the pointer drops, [S-16461]); `DesktopFences.MoveIn`
  puts items in by their keys for everything else (a fence made round a selection, a collecting fence, `AppHost.PlaceInFence`
  for a command or Add icon's page): each leaves the free desktop and every other fence, its icon kept
  (one on another view comes from there, [S-24951]); one already in the fence moves to the new place; cards stay
  where they were ([S-21750]: an own icon goes in as a desktop item does). One undo step. Files from outside dropped on it go into the user's desktop folder through the shell's own
  drop target, as a drop on empty desktop ([S-5549]: copy, move, link, the right-drag menu, virtual files), and arrive in the
  fence (`DesktopLandingHint.Fence`, whatever its rules say; their icons are made at its corner and laid on its cells); so do
  a paste with the fence's lease, from one of its icons or its menu's Paste, and its New folder (with the rename box,
  [S-5552]). Tests `DesktopFencesTests.S13005_`, `FenceGridTests.S13041_`.
- **[S-13006]** **Out of a fence**: its icons moved off its body (onto empty desktop of any display, another fence) land
  where the move puts them on the grid, as any icon's move ([S-13041]), and leave the fence; an icon moved to another
  display's view leaves the fence of the view it left ([S-13042]). One undo step. A fence is never a drop target of the
  desktop's own icons (`DesktopWindow.DropTargetUnder`, `DesktopCommands.MovesIcons`): over it they move, they never become
  the shell's drag. Dragged off the desktop onto Explorer, a folder, an app or the Recycle Bin the target does what it does
  ([S-11878]); the item, gone from the desktop, leaves the fence by [S-13003]. Tests `FenceGridTests.S13041_`.
- **[S-13007]** **Created as Fences does**: on the locked desktop a rectangle drawn with the right button on empty desktop
  (past the dead zone, drawn in the band's look) opens, at the release, a menu of one line, **Create fence here**; it makes
  an empty fence on that rectangle snapped out to whole grid cells and at least the kind's minimum
  (`DesktopFences.FromRect`), one undo step. A plain right-click still opens the background menu. Add widget's tile
  (Files) places one as any widget. Tests `DesktopFencesTests.S13007_`.
- **[S-13008]** **Create fence from selection**: the icon menu of several desktop icons ([S-5582], [S-24966]) makes a fence of
  the icons the menu was opened for, on the view it opened on; in edit mode a widget's menu has it too ([S-25163]). One undo step; no file is touched. Tests `DesktopFencesTests.S24965_`,
  `DesktopCommandsTests`, `--check desk-files --part clicks`.
- **[S-24965]** **Where that fence stands** (owner, 2027-01-02: "this does not work properly though": it was laid round the box of all
  the icons, so two far apart made one over most of the screen and everything on it, one of packed icons lay on their
  neighbours, and icons of another fence made one of a single box that hid the rest; `DesktopFences.RoundSelection`):
  always large enough to show them all, and **covering nothing**, on the free place nearest to where the icons were (their own
  places count as free). Icons that stand together (their box at most two and a half times what they fill) keep their shape and place, the
  title bar above them; icons far apart gather at the one the menu was opened on; icons of other fences alone at the menu. A
  narrower or wider fence is taken where that stands nearer. It holds them as they stood, row by row (`AsTheyStand`). Where no
  whole one fits, one of one row that scrolls; with no free place at all it stands where the icons were and the free icons
  under it step to the nearest free places (`StepAside`). On a display that shows the view scaled it is a cell larger each way, for its
  box may come back a cell smaller there ([S-20900]).
- **[S-24966]** **For several icons only**: one icon alone is offered no fence of its own (a folder offers its contents
  instead, [S-24981]); an empty one is drawn with the right button ([S-13007]). Test
  `DesktopCommandsTests.S24966_`.
- **[S-13009]** **Removing a fence never deletes a file**: its Remove fence asks first ("Put the 3 items back on the
  desktop?", Put back the default, [S-10911]); edit mode's Delete removes it with no question, as any widget ([S-881]); both
  leave its items on its view's free desktop where it stood (`DesktopFences.PutBack`: the icons it showed stay on their cells,
  free icons now; the ones it did not show, scrolled away or rolled up, are laid at the free spots nearest its corner; with
  none free an icon stays where the fence kept it), on the screen the view is worked on ([S-20895]), and the
  undo notice is the way back: the undo brings the fence back with its items. Tests `FenceGridTests.S13009_`,
  `FenceTests.S10919_`.
- **[S-13010]** **Membership is the arrangement**: the undo snapshot copies each fence's items (`WidgetShape.Held`), so a
  move into or out of a fence, a fence made round a selection and a removal are undone and redone with the icons' places;
  a change of membership alone is a step (`SameLayout` compares it). Tests `FenceTests.S10918_`.
- **[S-13011]** **A fence's items are in the one selection** ([S-5540]) because they are desktop icons: the band ([S-5544])
  reaches into a fence, the arrows ([S-5541]) cross between fences and the free desktop, type-to-find finds them and Ctrl+A
  selects them, every command is a desktop icon's (open, menus, delete, the clipboard, F2's box on the icon, properties). An
  icon its fence does not show now (scrolled away, rolled up) is drawn by no card and in no selection's layout
  (`DesktopFences.Hidden`).
- **[S-13012]** **Roll up** (every kind with a head, [S-20160]; `AppHost.Roll`): the widget (a fence here) stands in its title bar's rows
  ([S-13040]: whole grid rows) on every screen that shows its view; its config's head says it is rolled up (`HeadConfig.RolledUp`) and nothing else, and
  the arrangement keeps its open box ([S-19610]: a config holds no height), so unrolled it is the height it
  had. One rule says where a widget stands now (`FenceCells.Standing`: a rolled-up fence the title rows of its box,
  every other widget its box): the card is drawn there, hit there, the lasso and a move's drop see it there and it takes that
  room of the free desktop (`DesktopGrid.Occupied`). A head at the foot keeps the foot edge ([S-20292]). A gesture on a rolled-up fence works on its title rows (its card's limits
  those rows' height, `FenceCells.Standing` on the limits): a move moves its box, a resize of its frame makes it wider or
  narrower, never taller, and the open height is kept (`FenceCells.Landed`, in the one landing, `AppHost.Land`, and a move
  between views). The kind's sizing is its open box's, rolled up or not. Not an undo step: a look, as Fences' own; an undo
  after it leaves it rolled up on the box the undo restores (before 2026-12-16 the config kept an `OpenHeight` and the stored
  box was the title rows, a box inside a view-level config). Its icons are drawn by no card while it is rolled up. Tests
  `FenceGridTests.S13012_`, `FenceTests.S10912_`, `FenceTests.S10901_`.
- **[S-13013]** **A fence's sort** is a standing order (its page's Sort by, [S-10914]): the fence holds its items in the
  desktop's own Sort by order (`DesktopSort.Order`: shell items, folders, files; name, item type, date modified or size)
  while one is set, put in that order in every change (`AppHost.LayFences`); As placed keeps the order they were put in.
  Sort by on the desktop's menu sorts the free icons, never a fence's.
- **[S-13014]** **Per view**: a fence's items show only where the fence is; a fence cut and pasted on another view takes its items with it ([S-24951]),
  a copied one comes without them ([S-24955]).
- **[S-21750]** **A fence holds own icons too** (owner, 2026-12-23, of icons that stand for a drive or a device: "placeable in
  fences as well"): `Items` holds an own icon under its selection key (`DesktopItemKeys.Of`, `*icon:<id>`) beside the desktop
  items' keys, and every rule of a fence asks that one key (`FenceIndex`, `Land`, `DropCell`, `Preview`, `Lay`, `Dress`,
  `LassoArea`): moved in, inside and out, laid, scrolled, rolled up, dressed in the fence's item size and style, sorted (by its
  name as drawn, by its target's facts where that is a local file), searched by its name, made a fence of from the menu
  ([S-13008]). What a fence says and draws small of it is the host's (`IDesktopFences.ItemOf`, `IDesktopItems.IconAsync`: the
  picture its view keeps, else the shell's icon of a local target, else the file glyph). Its icon is its widget: none is made
  for a key without one, and a deleted icon leaves no key (`Lay`). It is on no list of the shell's: a fence's rules
  never fetch it (one they do not match is let go of, [S-24898]). Tests `FenceGridTests.S21750_`,
  `DesktopCommandsTests`; `--check desk-select` moves one into the fence, inside it and out.
- **[S-21751]** **A copied fence holds copies**: a copied own icon has an id of its own ([S-1411]), so a duplicated view and a
  pasted fence hold their own icons by the copies' keys, in order (`DesktopFences.Rekey`); a fence copied or cut takes its own
  icons with it (`OwnIconsOf`), as no listing makes them anew on the other view. Tests `FenceGridTests.S21751_`.
- **[S-21752]** **The reconcile never touches an own icon's key**: no listing holds it ([S-13003] is the desktop items'). Tests
  `DesktopFencesTests.S21752_`.
- **[S-21753]** **A fence taken away, or one that lets go, keeps its own icons**: they move onto the free desktop where it showed
  them ([S-13009]), also where its desktop items' icons leave the view; never removed, never made anew. Tests
  `FenceGridTests.S21753_`, `DesktopFencesTests.S21753_`.
- **[S-21760]** **An icon that stands for a live thing** (owner, 2026-12-23: "a version that is and behaves like a desktop icon,
  transparent per default, and can be moved, fenced, deleted like a desktop icon. for example for a device like headphones or
  drives"): an own icon whose config holds a `Thing` (`DeskThing`: a drive, a Bluetooth device, a device whose battery Windows
  reports) beside or in place of a target. It is the third source of the one kind `desktopItem`, so selection, the icon grid,
  drag, fences ([S-21750]), copy, paste, delete and undo are an own icon's, with no code of their own; it is never resized and
  never joins. A drive is known by its root: the drive list holds no id of the volume's own, so another stick given the same
  letter shows under the same icon. A Bluetooth device is known by its endpoint id, as the Bluetooth list keys it, found by either
  radio's entry; a battery device by its container, else its reading's id. An unknown kind of thing is refused at load as every
  unknown value of a closed set; an unusable id is no choice, and the icon waits for one. With a thing the icon has no target and
  no layout. Tests `DeskThingsTests.S21760_`.
- **[S-21761]** **A thing that is away keeps its icon**: the config remembers what the thing was last called and what it was
  (`DeskThing.Name`, `Volume`, `Device`), so it keeps its name and its picture; the icon never goes and never moves by itself.
  What a device is comes from its list's own field, never read off its name by the icon. The rules every view of a peripheral
  shares are `DeviceRules`. Tests `DeskThingsTests.S21761_`.
- **[S-21762]** **What it says** is one pure face (`DeskThings.Drive`, `Bluetooth`, `Battery` to `DeskThingFace`) over the feed its
  card reads (`IDrives`, `IBluetoothDevices`, `IDeviceBatteries`), at that card's cadence; an icon on a view that is not shown
  watches nothing. A drive says its free space and its used share, coloured as its card ([S-4653]); a battery what is left, low by
  the lists' rule ([S-3254]). Sizes, percents and why a drive has no figures are the very texts its card and its row write
  (`Formatting`, `LocaleFormat.Percent`, `DriveRules.SpaceLine`), so an icon and a card of one drive never disagree. Nothing is
  claimed before the first read, and no share is no level, never an empty one. When a read of Bluetooth or
  of the batteries fails, the last figure and level stay, a text level quieter, and the tip says why; with none before, nothing is
  said but that (`DeskThings.Kept`). A read that only counted other bytes loads no picture. The tip is a fact a line. Tests `DeskThingsTests.S21762_`.
- **[S-21763]** **What it opens and its menu**: opened as every desktop icon ([S-9505]), a drive at its root through the host's
  launcher, a device at Windows' Bluetooth & devices page; a drive that is away opens
  nothing, and a notice says why at that click. Menu: Rename (the icon's own name; empty is the thing's), Open, for a
  removable drive that is there Eject, Properties (a drive's are Windows', a device's the icon's page), Remove from desktop. That
  and Delete take the icon away and do nothing to the thing; Undo brings it back. It takes no file drops. Tests
  `DeskThingsTests.S21763_`, `DesktopCommandsTests.S21763_`.
- **[S-21765]** **The words that fit**: a face gives its fact in several wordings, the longest first, and the cell draws the longest
  that fits whole (`DeskThings.Fit`), measured, so it holds in every language; a battery is measured as if it were full, so its
  wording never changes while it runs down. An amount stands with its word ("38 GB free") but on an icon too narrow for it and in a picture ([S-24022]); where the
  shortest wording does not fit at 12 it is drawn at 9, and where not even that fits the level stands alone with the name. A name too long loses a drive's brackets, then its letter leads and is never cut; one
  with brackets of its own (a share's host) is "media (Z:)", then "Z:", never cut inside a bracket; a device's loses its maker. A name the user gave is only ever cut. The short words, where the reason does not fit (80 wide, below the
  picture): **Away** for a drive or a device that is not there, **Offline** for a share out of reach; the tip keeps the whole reason.
  Tests `DeskThingsTests.S21765_`.
- **[S-21767]** **"Show as desktop icon"** (`DeskThingLines`) in the item menu of the lists of drives, Bluetooth devices and device
  batteries, and in the menu of the card of one drive or one Bluetooth device: the thing's icon at the next free cell of the icon grid of the view that list is on, placed by the one placement
  path and undone as one step (`IDesktopItems.ShowThing`). Tests `DesktopIconKindTests.S21767_`.
- **[S-23220]** **An icon that stands for a network** (owner, 2026-12-25: "additional widgets that basically look like the desktop icons
  themselves / have the same sizes as them and show other stuff like a bluetooth device or a wifi network or a network drive"): two more
  kinds of thing ([S-21760]), a Wi-Fi network Windows has saved (known by its profile's name, matched exactly) and a network adapter (known by
  its id, so a rename is still it). A drive's icon stands for a network drive too. Both read the host's one feed (`INetworkLinks`,
  `NetworkLinkService`): read when Windows says a connection changed and every 30 s for the signal, only while such an icon is shown.
  Nothing it calls makes Windows ask for the location, so which networks are in range is not known and not claimed. Tests
  `DeskNetworksTests.S23220_`.
- **[S-23221]** **What it says**: a Wi-Fi network this PC is on "Connected", its signal as Windows' own bars (of 5) as its level and in the tip;
  "Connecting…" while Windows is at it; else, faded, why not: "Not connected", "Wi-Fi off", "No Wi-Fi", "Not saved" (Windows forgot it), in
  short "Offline". An adapter "Connected" or "Not connected", under the name Windows gives it. A failed read keeps the last. Tests
  `DeskNetworksTests.S23221_`.
- **[S-23222]** **What it opens and its menu**: opening a saved Wi-Fi network this PC is not on connects to it; opened while connected, on its
  way, with Wi-Fi off or among several it opens Windows' Wi-Fi page, an adapter Windows' network page. The menu of a Wi-Fi network has
  Connect or Disconnect, whichever can be done now, and else what a device's has ([S-21763]). A connection asked for here that does
  not come about is said in a notice; one of Windows' own attempts is not. Tests `DeskNetworksTests.S23222_`, `DesktopCommandsTests.S23222_`.
- **[S-23224]** **A network's glyph** is that of what it runs over ([S-24023]). What it last ran over is remembered, so one that is gone keeps it.
  Tests `DeskNetworksTests.S23224_`.
- **[S-21770]** **A thing's cell** (`DeskThingCell`, `IconFacts`) is a file icon's whose name takes one line and whose second line is
  the fact; box, picture, highlight and the name's first line are the file icon's own ([S-13970]), its picture a tile ([S-23770]), and nothing moves when the
  thing goes away or comes back. The fact is drawn as the name is: `WallpaperLabel` on the wallpaper, the fence's inks in one, in
  a list row right of the name or under it. While it is renamed neither the fact nor the level is drawn: the box stands there and holds the whole name. In a view of icons
  alone the fact is on the hover plate. Tests `DeskThingCellTests.S21770_`.
- **[S-21771]** **A desktop icon warns by weight and level, a list widget's cell by the value's colour** ([S-19941]): coloured text dies
  on a wallpaper, so a nearly full drive's and a low battery's words are semibold in the name's own ink. It has no
  plate on the wallpaper, as no icon has. A row's level that warns is seen at every width: its whole track is in the warning's colour,
  faint, and its fill is never under 8 long, or a third of the track where that is less. Tests `DeskThingCellTests.S21771_`.
- **[S-21772]** **The level of a List's row** is 4 high at the row's end ([S-21774]); on no ground of Themia's it brings its own, the same in
  either theme (a dark bed, a light hairline, the dark theme's accent, caution and critical). A cell's level is on its tile ([S-23770]).
  No value, no level.
- **[S-21773]** **Away**: the picture is faded as a cut icon's ([S-5605]), also where a drag draws it, the words say why and there is
  no level; the name and the words are never faded.
- **[S-21774]** **In a fence's List** the row is the list's: at 30 high the fact stands at its right end and the level from 360 wide,
  in taller rows the fact is a second line and the level stands from 240 wide, its accent quieter than a warning. The level arrives
  only where the words the narrower row said still stand whole beside it, so a wider row never says less (`DeskThingCell.Draw`). Tests
  `DeskThingCellTests.S21774_`.
- **[S-21775]** **What a device is** is its glyph's kind: headphones, mouse, keyboard, pen, controller, phone, watch, else a plain device's. The
  user can say another. A picture or an emoji the user gave stands on the tile in the glyph's place ([S-23770]).
- **[S-21776]** **An own icon's glyph over the wallpaper** (a web address, a layout, an icon with nothing chosen, a refused target) has the
  shadow its name has ([S-6733], `WallpaperGlyph`), so a white one reads on a light wallpaper; on a fence's ground it has none ([S-21750]).
- **[S-23770]** **A live thing's picture is a small live widget** (owner, 2026-12-25: "right now the "device icon" widget looks exactly like the
  normal folder icon or file icon, this does not have to be the case … the only restraint … is basically that it has to have the fixed size and that
  it needs to support the same layouts as the normal icons"): a tile as large as a file's icon, in the theme's own ground so it reads on any
  wallpaper, that is the picture ([S-24020]..[S-24025]). It stands in the icon's slot, so selection, hover, rename, drag and fences are the one
  desktop icon's; the fences' Lists keep the glyph and the level apart ([S-21774]). Tests `DeskThingCellTests.S23770_`.
- **[S-23771]** **A mark and a light**: from the medium icon on, a drive that can be taken out has the eject mark at the tile's top end, a device that
  charges the bolt. While 1 MB/s or more is read and written on a drive, a light stands there instead, as on a drive. Tests
  `DeskThingsTests.S23771_`.
- **[S-24020]** **Live tiles** (owner, 2026-12-26: "go over all the icons again. they look bad at the moment. dont do the gauge look, the general layout
  is just not good. … they dont actually have to look the same way as the other "icons", they should just behave the same way. for example you can
  show a full-icon sparkline chart."; of the designs drawn: "A, live tiles"): what a tile shows is one closed set of pictures, `DeskTile`: a glyph
  alone, a level, a course, a strength in steps, a switch, two lines (a clock), a leaf (a date), a sky, a picture. A thing's face says which
  (`DeskThingFace.Tile`); no caller draws one itself. A thing that is away is its glyph alone, faded. Tests `DeskThingTileTests.S24020_`; every
  picture in every size beside Windows' own icons: `--render tiles`.
- **[S-24021]** **The whole tile is the picture** (`DeskThingTile`, pure; drawn by `ThingTile`): a level fills it from its foot, its edge a line; a course runs
  from edge to edge; a strength's columns rise across it; a switch that is on is the accent all over. A fill is the accent at 0.4 over the ground, so the
  text on it reads at 3 to 1 or more whatever accent the user has, in both themes; a level that warns is red or orange at 0.7, and
  never under 8 % high. No level is no fill. No two parts that are read meet, at any size and level. Tests `DeskThingTileTests.S24021_`.
- **[S-24022]** **A number is said once, and never stands across the level's edge**: whole in the fill, else whole over its edge. On a large icon a thing's
  number is in the picture under its glyph and the label is the name alone; on a medium one a reading's number (a processor's load, a temperature) is the
  picture, while a thing keeps its glyph and says the number in the label; on a small one every number is the label's. A unit that would shrink
  the figure much is left out. A drive's amount in the label loses its word where only that fits ("38 GB"). Tests `DeskThingTileTests.S24022_`,
  `DeskThingCellTests.S24022_`.
- **[S-24023]** **Solid shapes**: drives, sticks, shares, discs, the devices and the networks have filled shapes of their own on the tile (`SolidGlyphs`), which
  are told apart at 32 where the icon font's lines are not; any other glyph is the font's. The user's own picture or emoji stands in the glyph's place.
  Test `DeskThingTileTests.S24023_`.
- **[S-24024]** **A sky** is the colour of the weather, by day or night, with what stands in it (`SkyArt`) at the top end, over the temperature. Test
  `DeskThingTileTests.S24024_`.
- **[S-24025]** **Counting on is light**: a reading that only changes a level, a course or a number moves the parts that stand (`ThingTile.Show` says whether it
  built anew); no part is made, the words are laid again only when they are others, and the picture a drag shows is taken when the pointer comes to
  the icon, never with each reading.
- **[S-23772]** **A network says what it moves**: a connected adapter's tile is its newest seconds from edge to edge ([S-24120]), uploads on downloads in the second
  shade; an adapter and a Wi-Fi network this PC is on say "↓ 3.4 MB/s", where there is room both ways, in place of "Connected", and the tip the
  link's speed. The wording is measured at three figures, so it does not change with the rate. All of it is the hub's own network and disk
  samples, read only while the thing is there and its icon on a view that is shown. A saved network's lock and range are not said: Windows tells
  them only with access to the location. Tests `DeskNetworksTests.S23772_`, `DeskThingTileTests.S23772_`.
- **[S-23773]** **A share out of reach** is faded as anything that is away. Tests `DeskThingsTests.S23773_`.
- **[S-23774]** **A List's row draws its level** as soon as it is laid at its real width: it was kept hidden from the first, narrower measure on.
- **[S-21777]** **A fence rolled up since Themia started** has not drawn its icons, so nothing watches their things: its title bar draws a
  drive's, a device's or a network's glyph by what the icon remembers (`DeskThings.Remembered`), never a file's and never faded, for nothing
  is known yet; so does every rolled-up fence, for a tile that small is a blur. Tests `DeskThingsTests.S21777_`, `SmallIconsTests.S21777_`.
- **[S-21778]** **A small icon is the icon the user chose**: where no card has drawn an own icon yet, its fence's title bar and marks draw
  the picture the user gave it, else the emoji, else its thing ([S-21777]) or its target's icon (`SmallIcons.Choose`). Once a card draws
  it, they draw what the card drew (`KeptIcons`), and draw it again when that picture, what it is drawn from, or the shell's icons change;
  the same picture again redraws nothing. Tests `SmallIconsTests`.
- **[S-24060]** **A kind of thing is one contract in two halves** (owner, 2026-12-26: "see what widgets / items of widgets we can make into the
  icon style as well"): its rules (`DeskThingRules` in the SDK: what its id may be, what it opens, its remembered picture, its name's
  wordings, what it wants kept read, what Add icon offers of it) and its live half (`LiveThing` in the icon's module: its watch, its face, its
  course, its menu's commands, its opening; `ThingKind`: its label, its Set up sentence, its page's lines). Nothing else asks which kind a thing
  is: the desktop's commands and its opening ask the icon itself (`IDesktopIconView.Thing`, `IDeskThingActs`). Tests `DeskThingRulesTests`.
- **[S-24061]** **An icon acts only when it is opened alone**: a saved network connects, a switch turns over, a power action runs. Of several icons
  opened together each opens its place, and one that has none but its action (`DeskThingRules.Acts`) is left alone. Test
  `DeskThingRulesTests.S24061_`. A held Enter or Space is one
  press: the key's repeats are nobody's (`LeaseKeyRoute.Drop`), so a key resting on Shut down never confirms it. Test `LeaseKeyRoutingTests.S24061_`.
- **[S-24062]** **An icon keeps its source as its widget does**: what a thing draws a history of is read on while its view is not shown
  (`DesktopItemConfig` hands on `IReadsSystem` and `IInterests` from its thing's rules), a feed's answer is drawn inside the card's fault scope and
  waits while nobody sees the card (`Ticker.Guard`), and any number of icons over one source cost its one read. Tests
  `DeskThingRulesTests.S24062_`, `ThingKindTests.S24063_`.
- **[S-24064]** **What of a thing**: a thing that has more than one keeps which beside its id (`DeskThing.Which`: the host a ping asks, a graphics or
  network adapter). Two icons are of the same thing only where that is the same too (`DeskThings.Same`, the offer's id). One stored that cannot be any
  is dropped at load, said, and the thing's own choice stands (`DeskThingRules.UsableWhich`). Tests `DeskReadingTests.S24064_`.
- **[S-24065]** **A reading of this PC is an icon** (owner, 2026-12-26: "for example you can show a full-icon sparkline chart"): CPU, Memory, GPU, Network,
  Battery, CPU temperature, GPU temperature and Ping (`DeskReading`), under System on Add icon. Add icon offers the battery and the temperatures only
  where this PC reports them: each source is asked once as the page opens and let go of at its first answer (`ReadingFactsOnce`). The page's own icons,
  and one under the pointer, show a made-up PC's figures (`DeskThings.SampleRead`), so opening the page starts no reading and sends no probe. Tests
  `DeskReadingTests.S24065_`, `IconOffersTests.S24065_`; `--render widget DesktopItem --state cpu` and the others.
- **[S-24066]** **What a reading's icon shows**: its figure, in the wording and the colour its widget has, over its newest updates ([S-24120]; a load, the traffic, a
  host's answers), or a level (memory, the charge, a temperature against 100 °C). It watches the hub's feed and series its widget watches
  (`DeskThings.ReadingWants`), so both cost one read. Without a first read it says nothing; one that failed keeps the last, dimmed; what this PC does not
  have is faded with why: "No battery", "Not reported", "Not connected", "No graphics adapter", a host that does not answer "Offline". Tests
  `DeskReadingTests.S24066_`.
- **[S-24067]** **Opening a reading** opens what its widget opens: Task Manager, Windows' network page, its battery page. Its page has the reading and, where
  there is one to choose, the host, the graphics adapter or the network adapter. Test `ThingMenuTests.S24063_`.
- **[S-24068]** **"Show as desktop icon"** stands in the card menu of the widgets of the same readings (CPU, Memory, GPU, Network, Battery, Ping, CPU
  temperature, GPU temperature), of the host or adapter the widget has (`MeterSource.Icon`, `SystemMetricPart.Icon`).
- **[S-24069]** **A quick setting is an icon**: every one the quick setting widget switches ([S-3900]), under Quick settings on Add icon. Its tile is lit
  while it is on, its label says On or Off. One that cannot be switched is faded with why ("Not on this PC", "Docked", "No device"), one Windows did not
  switch says "Not switched", and until Windows has answered nothing is claimed. It reads the one source its widget reads ([S-3907]). Add icon's page
  asks Windows for none of them: it shows a usual PC's. Tests `DeskSwitchTests.S24069_`.
- **[S-24070]** **What an icon that acts does**: a click selects, a double-click acts (or a click, by Always open with one click on its page, which only these and
  own icons have). Its menu says it in place of Open: "Turn on", "Turn off", "Shut down"; nothing while nothing can be done. A quick setting's menu has
  Open settings, its page of Windows, which a double-click opens too where it cannot be switched. Test `DeskSwitchTests.S24070_`.
- **[S-24071]** **A power action is an icon** ([S-1910]), under Power on Add icon; hibernation only where this PC can. At rest it says nothing. Shut down,
  restart, sign out and hibernate arm at the first double-click: the tile fills red and the label says "Again to shut down" for five seconds
  ([S-1913]), and a second one runs it. A run that failed says why. Tests `DeskSwitchTests.S24071_`.
- **[S-24072]** "Show as desktop icon" stands in the card menu of the quick setting and the power button widgets.
- **[S-24074]** **The weather of a place is an icon**: its tile is the sky there and the temperature, night by the sun at the place, its label the sky and the
  figure where the tile does not say it. It is known by the place's coordinates, reads what the Weather widget reads at the same place, and opens the
  place's forecast. Tests `DeskWebTests.S24074_`.
- **[S-24075]** **A stock, a coin and an exchange rate are icons**: the day of a stock or a coin, the ninety days of a rate, from edge to edge of the tile,
  green or red by the change (a rate that moved less than 0.1% has none, [S-21109]); the label says the change of a stock, the figure of a rate, and both
  where there is room. A stock is called by its symbol, a coin by its name. Each opens its page on the web. Tests `DeskWebTests.S24075_`.
- **[S-24076]** **An answer that could not be renewed** stands, quieter, its tip saying since when and why; without any the tile is faded and the label says
  "Offline", "No answer" or "No data". While the first is on its way nothing is claimed. Test `DeskWebTests.S24076_`.
- **[S-24078]** "Show as desktop icon" stands in the card menu of Weather now and of the stock and the exchange rate widget, of the same place, symbol or
  pair, of a weather widget on Use my location the weather where the PC is ([S-24100]).
- **[S-24104]** **A thing with nothing to say has its name alone** (a power action at rest): in the middle beside its tile, on two lines under it, as a file's.
  Test `DeskThingCellTests.S24104_`.
- **[S-24100]** **The weather where the PC is, is an icon too** (owner, 2026-12-26: "current location should be an option for the weather or also all other
  location based widgets"): Use my location stands first on the weather icon's page, as on every widget about a place ([S-2850]). The icon stores that it stands
  there (`DeskThings.Here`), never where: its weather is asked for and read at the position Windows gives (`DeskThings.At`), rounded as [S-2852] says, and
  followed as it moves. A config that stands there says so (`IUsesDevicePlace`), and Windows is asked while any does ([S-2851]). Without a position nothing is
  claimed while it is looked for; turned off or not found, the tile is faded and the label says so. Tests `DeskWebTests.S24100_`, `DevicePlaceTests.S24100_`.
- **[S-24079]** **Today's calendar is an icon**: a leaf with the month and the day, which needs no account. With one signed in its label says the event that
  matters now ([S-4821]) on the event's own day ("11:00 Standup", "Now Standup"), its tip says it whole and when. It reads all accounts, or one.
  A failed sync leaves the event, quieter, and the tip says why. Tests `DeskCalendarTests.S24079_`.
- **[S-24080]** **A name on a label may be cut**, an event's or a song's: a letter shorter at a time and ending in "…", never to fewer than a few letters. Figures and
  states are never cut ([S-21765]). Test `DeskCalendarTests.S24080_`.
- **[S-24081]** **Opened, the calendar's icon** opens that event in its calendar, without one the calendar's page of its account, without an account the
  Accounts page. Its menu has Join while the event is an online meeting, and Refresh. Test `DeskCalendarTests.S24081_`.
- **[S-24082]** "Show as desktop icon" stands in the card menu of the calendars, of Event and of Date: the calendar's icon, of the widget's account where it has one.
- **[S-24084]** **What is playing is an icon**: its tile is the song's cover (the note until it is read), its label the song, its tip the artist, the player and whether it is paused.
  With nothing playing it is the note alone. It is told by Windows' media session, asked nothing on a clock. "Show as desktop icon" stands in the card
  menu of Now playing. Tests `DeskPlayingTests.S24084_`.
- **[S-24085]** **Opened, it opens the player.** Its menu has Play or Pause, Next and Previous, each while the player takes it. Where opening a live icon would open nothing
  now (nothing is playing, a calendar without a page), the menu's Open is greyed. Tests `DeskPlayingTests.S24085_`, `DesktopCommandsTests.S24085_`.
- **[S-24086]** **The unread emails are an icon**: how many the inboxes of all accounts have, or of one, as each server counts them, not only those Themia has loaded. Over
  999 it says "999+", the tip the whole figure; with none unread it is the envelope alone. A count an account is missing from is quieter and the tip says
  whose and why. It reads the feed the Mail widget reads, asks for no further permission and changes no email. "Show as desktop icon" stands in the
  card menu of Mail. Tests `DeskMailTests.S24086_`.
- **[S-24087]** **Opened, the mail's icon** opens the inbox on the web, of the first account with something unread; without an account the Accounts page. An IMAP
  account has no such page: with it alone the menu's Open is greyed. Test `DeskMailTests.S24087_`.
- **[S-24161]** **A person is an icon** (owner, 2026-12-26: "contact should also be an icon, where you can select one contact to show"): one contact of any
  account, a thing as the others ([S-24060]). In Add icon it is one tile with the calendar and the mail, and asks who once it is placed. The icon keeps the
  account, the contact and their name as last read, never a photo, an address or a number. It keeps their account's address book fresh as the Contact
  widget does, on the sync's own clock. Tests `DeskContactTests.S24161_`, `IconOffersTests.S24161_`, `ThingMenuTests.S24166_`.
- **[S-24162]** **Its tile is their photo from edge to edge, else their initials** in the quiet colour the contacts' lists have them in ([S-586]); the label is their name
  alone, the tip their job, number and email. Until the photo is read the initials stand. No longer in the contacts, or signed out, the tile is faded
  and the line under the name says which; an account that did not answer is never "gone". The sample is Themia's own. Tests
  `DeskContactTests.S24162_`, `LiveContactTests.S24167_`.
- **[S-24163]** **Opened, it does what a click on the Contact widget does**: writes them an email, or calls where there is no email. Signed out it opens the
  Accounts page; with neither, or for a person who is gone, the menu's Open is greyed. Its menu has Send email, Call, Copy email and Copy phone,
  each where there is one. Tests `DeskContactTests.S24163_`, `LiveContactTests.S24167_`.
- **[S-24164]** **The photo** is asked of the person's own account with the permission the contacts already have, only by an icon whose tile is drawn, kept a day in
  memory and never written to disk. Microsoft's is Graph's; Google's is the contact's picture unless it is the letter Google draws, fetched from
  Google's own picture host alone and without the sign-in; an address book's (CardDAV) is what the card itself holds: an address in a card is never
  followed. Without one the initials stand. Tests `DeskContactTests.S24164_`, `LiveContactTests.S24168_`.
- **[S-13019]** **A fence's items stand as the free icons do** (the owner, 2026-11-19: "the fence items should also not have
  any additionaly spacing to the outside, the selection should look the same and the behaviour should be made similar to
  how the desktop icons behave"): they are desktop icons, each in the icon box of the fence's own item size and style
  ([S-19950]) on the widget grid of the fence's display ([S-13040]), box against box from the body's corner with no inset and
  no centring, so items in a fence have the selection and hover look, and at the desktop's size and layout the spacing and
  the label, of the icons beside it. A fence made round a selection is sized by a new fence's boxes. What a fence draws itself (a search's files, [S-13023]; a picture's items) is drawn in the same cells with the
  desktop icon's palette, its white wash in black on a light card (`DesktopIconOnLight`, `SelectionTone.Dark`). Tests
  `FenceRulesTests.S10902_S13019_`, `ItemSelectionTests.S13019_`.
- **[S-13020]** **The band inside a fence** ("inside the fence you should be able to select the items with the lasso in the
  same way you can do for the desktop"): a left press on empty body of a fence starts the desktop's own band from there
  (`IDesktopFences.Band`, `DesktopWindow.BeginDesktopBandFrom`): the same look, Ctrl and Shift rules and one selection; it
  selects that fence's items and whatever else it reaches (other fences' items, free icons, cards), never the fence it
  began in; a plain press there clears the selection as on empty desktop, names no place for a paste on the free desktop,
  and offers no area at its release ([S-13018]).
- **[S-13021]** *(Replaced by [S-13041], owner 2026-11-19: "there is some kind of transition when dragging an icon into the
  fence or out of it. this should not be.")* A drop into a fence had its own preview (ghosts at slots, the other items
  stepping aside, a glide into place), decided and drawn by the fence; there is no such second drag: an icon moving over a
  fence is the desktop's one move. Since 2026-12-22 the fence's other icons make room during it again, by the drop's own
  decision ([S-20220]).
- **[S-13022]** **A fence that collects** (the owner, 2026-11-19: "also allow to create fences that show items of some kind,
  also give the option to show items of some kind from anywhere from the drive. (query style)"): a fence's page chooses what
  it **Shows** (`FenceSource`, stored in its config and read through `IHoldsDesktopItems.Source`): **What I put in it**
  (Fences' own, as before), **Desktop items that match**, or **Files that match, from a folder or drive** ([S-13023]). A
  collecting fence holds every listed desktop item its rules match ([S-13004]'s kinds, extensions and name text: its
  "Which items" page), now and later: after every change of the state (`AppHost.Mutate` → `DesktopFences.Collect`, in the
  same undo step) it takes in each match that no fence holds ([S-25126]; from other views, [S-24953]) and lets go of each item its rules no longer match, which lands on the view's free desktop at the first free
  spots. An item it collects can't be let go on the free desktop ([S-25127]). Tests `FenceSourceTests.S13022_`.
- **[S-25126]** **Another fence is the way out of a fence that collects**: an item the user puts into another fence stays there, whichever
  of the two comes first on the view; a collecting fence takes free items alone. That is how one icon is kept out of it: it is seen (it stands in
  the other fence) and taken back by dragging it in again, and nothing is stored beside the fences' own items. Before, the first fence of the view
  took it back. Tests `FenceSourceTests.S25126_`.
- **[S-25127]** **What a fence would take straight back can't be let go on the free desktop** (owner, 2027-01-02: "when a fence is configured
  to show shortcuts and folders for example i can still move the items out of the fence and then they just get put back, but this is just confusing.
  dont let the user even move it out"). The one question is `DesktopFences.TakesBack`, on the rule the collecting itself reads
  (`DesktopFences.Collects`): a collecting fence whose rules match the item, the one that holds it first. A fence whose rules are for new items
  only ([S-13004]) holds on to nothing, nor does one that lets go of it. Own icons and files Windows does not list are never collected, so never
  refused. A fence of another view counts where it takes from every view ([S-24960]). Of several icons dragged at once one such is enough to refuse them all: one pointer has one answer, and a drag that left some behind would be the
  same surprise again. Tests `FenceSourceTests.S25127_`.
- **[S-25128]** **Said while it is held**: over the empty desktop, and over anything else where the icons would end up free, they stand at home as the
  drop leaves them, no cell lit; the pointer is Windows' "not allowed", the held icon's picture hangs on it, and beside it stands the reason:
  "This fence collects: Folders", or with its name the fence that would take it (`DragHintView`, the words of the fence's title bar, [S-24899],
  through `IHoldsDesktopItems.Takes`). Back over a fence that takes them it is a move as any. Drawn by `--check desk-select` (`<out>.held-back.png`).
- **[S-25129]** **Let go there nothing happens**: no jump, no change, no step of undo.
- **[S-25130]** **The same answer everywhere**: the shell's drag back from a window or a folder's icon, files of the desktop folder dragged from Explorer
  (`AppHost.DeskFilesTakenBack`); a move over another display, where a fence
  of that display's view collects the icon; the right button's menu leaves out Move here and keeps Copy here and Create shortcuts here; a cut pasted on the empty desktop and
  the arrow keys in edit mode change nothing and say the reason in a notice. What stays as it was: another order inside the fence, another fence,
  a window of Explorer, another program, a folder's icon and the Recycle Bin.
  Needs a live check: the pointer's shape, and a drag from Explorer.
- **[S-13023]** **A search fence**: shows the files its rules match in a folder or drive (empty: the user's own folder) and
  every folder under it, changed within Any time, the last day, week, month or year, at most a count (10..500, 60 new),
  the newest first; its page has Look in (a folder picker), Changed and At most under the source. The search is Windows
  Search's, as Explorer's search box makes it (`FileSearch`: the rules' Advanced Query Syntax, `FenceSearch.Aqs`, parsed
  and resolved by the shell's query parser against the system index, scoped search folder, `ISearchFolderItemFactory`,
  enumerated; the index answers indexed places at once), off the UI thread, and every answer is checked against the rules
  (`FenceSearch.Shown`). It runs when the fence is shown and when its rules or query change, and again on F5 or its menu's
  Refresh. The files are views, not desktop items: selected in the fence alone (`ItemSelection`: a press, Ctrl, Shift, the
  arrows, Space, Ctrl+A), opened by a double-click or Enter, the shell's own menu on a right-click, dragged out as a copy or
  a shortcut (never moved); nothing is dropped, pasted or made in it, its items are in no desktop selection, it holds no
  desktop item (one it held goes back to the free desktop), new items never route to it, and removing it touches no file.
  Empty, it says "Searching…", "Choose the kinds of file it shows on its page" or "No files match". Debug:
  `--check desktop-items <out.txt> --search <ext> [folder]` runs one search and writes counts by extension and the time
  (no file names). Tests `FenceSourceTests.S13023_`, the module's `FenceTests.S10900_`. Needs a manual pass: a
  search fence on a live desktop (a drag out, the menu, a non-indexed folder's slower answer).
- **[S-24102]** While a search fence looks for its files, a ring turns before "Searching…" ([S-24101]).
- **[S-13026]** **The drag's picture stays over the surface** (the owner, 2026-11-19: "when it shows the ghost preview in the
  fence it should not stop showing the drag preview"): while a drag of ours is over one of Themia's surfaces, the surface
  draws the drag's picture itself (Explorer's ghost of the dragged icons, `ItemDrag.RunningPicture`) on its ghost layer
  with the pointer at its hot spot, and XAML's copy is hidden there (`DragUIOverride.IsContentVisible`), so the picture is
  under the pointer over empty desktop, cards and a fence alike. It goes when the drag leaves the surface, drops or ends;
  over another app's window the system's picture shows as before. A drag with no picture keeps XAML's. Pure wiring:
  **needs a live check** (icons dragged off the desktop and back over a fence, on two displays).
- **[S-13028]** **Rolling up glides** (the owner, 2026-11-19: "rolling up a fence should be nicely animated"): rolled up or
  let down (its chevron, a click on the title, its search, the menu), the card of a fence or any widget with a head glides from the box it had to the
  new one over the shell's one glide (`CardGlide`: [S-2347]'s cubic ease-out over 250 ms), the edge its head stands on still; its icons go
  from the surface as it rolls up and stand on their cells as it lets down; a layout pass meanwhile draws the card where the
  glide stands; its joins come back when it lands (`DesktopWindow.GlideCard`). At once while Windows' animations are off.
  The stored rect changes at once, as before. Tests `DeskFixesTests.S13028_`.
- **[S-13040]** **A fence is a region of the desktop's grid** (the owner, 2026-11-19: "the fence right now has kind of its
  own layouting engine which is good but it does not integrate well with the normal themia layouting engine with the grid.
  there is some kind of transition when dragging an icon into the fence or out of it. this should not be. the fence should
  basically just be a helper to align the icon on the underlying engine without this transition in between."): its title
  bar is `FenceGrid.TitleCells` (3) rows of the widget grid ([S-06]) and its body under it whole icon boxes of its own item size
  and style ([S-19950]; whole cells of that grid, [S-11875]), so its frame and every cell of it stand on grid lines. `DesktopFences.Lay` (in every change of the state, `AppHost.LayFences`, and once
  the displays' metrics are real) snaps the fence's rect to the grid (`FenceCells.Snap`: whole cells, [S-20845], never held to whole icon boxes; a new one is made on whole boxes, `FenceCells.Boxed`) and stands each item's icon on its cell in the fence's order (reading order,
  as many to a row as the body holds, `FenceGrid.Layout`, the one layout). There is no layout of a fence's items of its own.
  Tests `FenceGridTests.S13040_`, `FenceRulesTests.S13040_`.
- **[S-20844]** **A small fence** (`FenceForms`, [S-20840]; its icons keep the size the user picked), the richest first: its title bar and whole
  icon boxes, one at least; the title bar and the items' small icons ([S-20849]); the icons alone in a narrow tall card, or in one line
  with the name and the count; under that the fence as one item (`ItemFace`): its glyph, name and count, an empty one its message. Icon
  boxes without a title bar stand only where the user has hidden it, so an item is never read as the card's name. Rolled up it is its title bar at every
  width. One function answers for the host, which stands the icons (`FenceCells.Form`, `FenceCells.Of`), and for the view
  (`FenceView.Forms.cs`), so they never disagree. In every form without icon boxes the desktop's icons are hidden and the fence takes an icon
  let go anywhere on it, at the end of its items, lit as a title bar is ([S-20461]). Tests `FenceFormsTests.S20844_`.
- **[S-20850]** **A fence's scroll thumb is never in a round corner of the card**: where no title bar stands at an end of its track the track
  ends the corner's radius before the edge. On a Transparent card it stands along the last column's edge, not the card's.
- **[S-20845]** **A fence takes every whole cell** ([S-14501], [S-20600]): the lay holds its box to the grid's cells, never to whole icon boxes
  (`FenceCells.Snap`), so a resize lands where it was let go. A new fence is made on whole icon boxes (`FenceCells.Boxed`). On
  another screen it is scaled as any card is ([S-20891]). Changing a fence's item size or ground no longer changes its box. Tests `FenceFormsTests.S20845_`.
- **[S-14263]** **A fence is its title bar and rows of boxes, a picture too** (owner, 2026-11-20, WR-5: "now the
  weather forecast widget always has one block space at the bottom. this should obviously not be"; 2026-11-19: "no
  this is fine if it happens, but there should not be a space at the top"; amended 2026-11-20 by [S-14501]: its box
  steps by one cell, `FenceGrid.Steps` is gone). A picture lays its cells on the card's grid as the host lays them on
  a display (`FenceGrid.OnGrid`: the title bar its rows, a box whole cells), every cell it draws is one of its items
  (`ItemMark`) and the hairline under its title bar is ink (a shape), so the item check judges a fence by its boxes:
  nothing over its first row but the title bar; the room past its last whole box is the icon grid's, left empty
  ([S-14501]). Before, it reported no item and the gap check read a fence holding fewer icons than its body has cells
  as a band under its ink (456 square: 341); a picture drew the title bar 28 and boxes 76 × 100.
- **[S-13041]** **One move, one drop computation** (the same quote): an icon moving over, into or out of a fence is the
  desktop's one move ([S-2008]: the card follows the pointer on the grid, the local grid lights where it lands; the icon's
  whole ghost where it lands, drawn over the fence, [S-13046]); crossing the fence's edge starts nothing of its own (no
  hand-off to the shell's drag, no size change of the fence); what the fence shows meanwhile is [S-20220]. Where it lands is `DesktopFences.DropCell` for the free desktop and a fence alike: the grid's landing,
  and on a fence's body the cell under the icon's centre, never past the items that stay (a fence fills its cells in order)
  nor a row its body does not show; the move's block follows the held icon there (`BlockMove`'s cell). Let go,
  `DesktopFences.Land` makes the icons the fence's whose body the held icon landed on, all of them, from the place its cell
  stands for, or free icons where they stand ([S-16461]: decided once by the held icon, never by each icon's own box); the same for a shell drag of the desktop's icons dropped back on the desktop or over a fence
  (`AppHost.MoveDeskDrag`) and for icons nudged with the keys. A fence whose head searches takes none of them. The decision is made once (`DesktopFences.Decide`)
  and written by the drop, read by the preview. Tests `FenceGridTests.S13041_`.
- **[S-20220]** **A fence makes room while an icon is held over it** (owner, 2026-12-22, WR-154: "reordering in the fences
  widget is not that nicely implemented at the moment", "reordering should be smoothly and immeadiate preview when
  dragging"; replaces "no preview, no glide" of 2026-11-19): while a move of icons is held, every fence of the view shows
  exactly what letting go there would give: `DesktopFences.Preview` runs the drop's own decision ([S-13041]) and the one
  layout (`DesktopFences.Stand`, what `Lay` writes) without writing. The items under and after the held icon step on, the
  fence it came from closes up, a scrolled fence keeps its scroll, a standing sort shows where the sort puts it, several
  icons stand on the cells they will take. An icon the fence would not show there is not drawn, except the held one, which
  stays on the cell it is over. The arrangement is right at once; the items that give way glide to it (`CardGlide`, the shell's one
  glide, 250 ms; none with Windows' animations off). The same in a Grid, a List and a Horizontal list, on a Card and
  Transparent (the boxes and item backgrounds count the held icon too, `IWidgetHoldsIcons`), for an icon from the free desktop
  or another fence, and for a shell drag of the view's icons that comes back over a fence ([S-11878]). Not shown before
  the drop: what a collecting fence takes back by its rules ([S-13022]), and an icon another display's view holds. One place in
  the app: `DesktopWindow.FencePreview.cs`. Tests `FencePreviewTests.S20220_`; `--check desk-select --fence ...`
  (`<out>.reorder-<kind>-<ground>.png`, `.glide-…`, `.style-…`). Needs a live check: the glide under a real pointer.
- **[S-20221]** **Nothing is stored before the drop**: the preview is drawn alone; membership, order and places change in the
  drop's one change of the state, one undo step. Off the fence, over a place that takes the icons elsewhere, or with the move
  given up (Escape, which before let the move run on and land), every item glides back and nothing is left of it
  (`WidgetCard.GiveUpMove`). Tests `FencePreviewTests.S20221_`; `--check desk-select` (which posts the key to its own window).
- **[S-20222]** **A held icon wears what it is over** (owner, 2026-12-22, WR-155: "when dragging an item into it it should
  properly change the style to match the one of the fence"): over a fence it is drawn in the fence's item size, item style,
  kind, item background and text and stands in the fence's box, as soon as it is over it and still held; off it again, in the
  desktop's. The move tells the view (`IDesktopIconView.PreviewLook`), its config stays as it is until the drop.
  `--check desk-select`.
- **[S-20223]** **The drop changes nothing on screen**: the look and the counts of the preview are let go only after the drop is
  written and drawn, so no frame between shows the old look or the old arrangement. `--check desk-select` (no item moves at
  the drop, the look the same before and after).
- **[S-24268]** **A fence resized lays its icons at every step** (owner, 2026-12-26: "when resizing a fence the contents dont change its size
  immediately to fit the fence again, only when i release, for example with a list fence, fix that"): the fence's icons are cards of their own,
  laid by the state alone, so only its frame followed the grip. While a resize is held (a grip, the selection's frame, the arrow keys)
  `DesktopFences.Resized` runs the one lay (`DesktopFences.Stand`) in the box the fence is drawn in, in every layout, and writes nothing: a
  List's rows are as wide as the fence at once, an icon that goes with the moved edge goes at once (`DesktopFences.Carried`), one that goes to
  another place of the body glides there, one the body has no room for is not drawn. Let go, the resize lands in one step ([S-884]) and moves none of
  them. `DesktopWindow.FollowFences`. Tests `FencePreviewTests.S24268_`; `--check editmode`.
- **[S-20460]** **The empty room of a fence's body is the list's** (owner, 2026-12-22, of the room no height is forced away from,
  [S-20191]: "worst case you have empty space which is fine"): an icon held or let go anywhere on the body lands in the fence. Under
  the line of a Horizontal list its place is the one its x gives, under the last row of a Grid or a List the end of the items,
  beside a row's last box that box's (`FenceGrid.Layout.PlaceAt`). Before, only the boxes took it, and a Horizontal list taller than its
  line let it fall on the free desktop. The title bar at the top, at the bottom or hidden changes nothing of it. Tests
  `FencePreviewTests.S20460_`; `--check desk-select --fence horizontal`.
- **[S-20461]** **A rolled-up fence takes an icon on its title bar**: held on it and let go it is the fence's, at the end of its items or
  where its standing sort puts it, by the one decision ([S-13041]) and in one undo step, nothing stored before. The pointer decides there,
  not the icon's middle (the bar is lower than an icon; with no pointer the middle does). While held the icon wears the fence's
  colours ([S-20463]) and the title bar has the drop target's light; several go in together, the held one alone drawn. A
  searched or a search fence takes none. A fence open for now takes it on its title bar still. Tests `FencePreviewTests.S20461_`; `--check desk-select`.
- **[S-20463]** **On a rolled-up title bar the held item is an icon, never a row**: the bar shows its items by their icons, so the held
  one wears the fence's colours as Icon only at the fence's icon size, whatever its list type and item style (`DesktopLook.OnTitle`;
  a List, which has no icon size, the small icon), and no name. It stands under the pointer by the part it was taken
  by, so it covers no more of the title than an icon does. On the open body it wears the full look ([S-20222]); let go on the
  bar of a fence open for now it takes that look with its place. Tests `FencePreviewTests.S20463_`; `--check desk-select`.
- **[S-20464]** **Several icons let go on a rolled-up title bar go in together**, at the end or by the fence's sort, in one undo step that
  gives every one its place and its fence back. Tests `FencePreviewTests.S20464_`, `FenceTitleUndoTests`.
- **[S-24898]** **A fence that collects takes only what it shows** (owner, 2027-01-01: "if a fence only allows items that match [...] it should also not show a
  preview of the items when they are dragged over. otherwise people are confused"): icons its rules do not all match ([S-13022]) pass over it as over any widget: no cell,
  no room made, no look of the fence's, no lit title bar; let go there they are free beside it ([S-16463]). Before, it made room, took them and put them back on the desktop.
  What it holds already it keeps and orders. Themia's own icons (a contact, a drive, a device) too: on a fence of folders a contact is refused, and one that got in
  before is let go of as a desktop item is, onto the free desktop (`DesktopFences.Collect`; owner, 2027-01-01: "a contact icon i was able to add to the fence even though
  only folders are shown in it"). Files from outside go the same way: the caption names the desktop, and they land beside the fence. Links and a paste have no
  name to judge before: [S-13022] lets go of them after. One place: `DesktopFences.Closed`, `FenceRules.Takes`. Tests `FencePreviewTests.S24898_`, `FenceSourceTests.S24898_`.
  Needs a live check: an icon and a file from Explorer held over such a fence.
- **[S-20224]** **A row of a List is carried by where it is grabbed**: taken by the pointer it is as wide as a free icon, the
  part of the row under the pointer (`DesktopFences.Grip`), so it lands under the pointer; before, a row grabbed at its right end
  landed a fence's width to the left. Tests `FencePreviewTests.S20224_`.
- **[S-13042]** **A fence's items are desktop icons**: each held item has its one item widget on the fence's view (made at
  the fence's corner when an item comes in with none there: a rule, a drop of files, a paste, `MoveIn`), drawn right over its
  fence (`DesktopFences.PaintOrder`), moved with the fence when the fence moves (the move carries them), and an item whose
  icon left the view (hidden, deleted, cut, moved to another display) leaves its fence (`Lay`). Auto arrange, Sort by, the
  icon size's rescale and the displays' settle lay the free icons (`DesktopFences.FreeIcons`); a fence's are its own. Tests
  `FenceGridTests.S13042_`.
- **[S-19950]** **A fence has its own item size and item style** (owner, 2026-12-22, WR-123: "fences themselves should not
  follow the desktop icon size or style anymore. they should have their own."): `IHoldsDesktopItems.IconSize`
  (`DesktopIconSize`, Medium in a new fence) and `IconLayout` (`DesktopIconLayout`, the name below the icon), the desktop's own
  choices and cells (`DesktopCell`, [S-13971]) but the fence's alone. Its icon box is that cell in whole cells of the grid
  (`FenceCells.Box`); its sizing, its lay (`DesktopFences.Lay`), what it hides, its scroll, the drop cell and the picture of it read that box. Another desktop icon size or layout changes nothing of a fence or of the
  icons it holds (`DesktopGrid.Rebox` lays the free icons round it); another one of the fence keeps its box
  and lays its icons again in it, in the same change. Tests `FenceItemLookTests.S19950_`, `DesktopIconLayoutTests.S13972_S19950_`;
  the widget's side is [S-19956].
- **[S-20210]** **On a Transparent fence the items stand one block apart** (owner, 2026-12-22: "the items in a fence should also have the
  1block gap as the other list widgets have as well"; WR-126, [S-20054]): one cell of the widget grid between two boxes, across and
  down, in a Grid, a List and a Horizontal list (`FenceGrid.GapOf`, `Layout.GapX`, `GapY`), each on a card of its own painted as the
  fence's would be (`FenceView.Grounds`, [S-16640]); on its Card they touch. It is the one layout's: `FenceCells` states it from what
  the fence stands on, so the lay, the drop cell, what is hidden, the scroll (whole rows, the block with each), the thumb, the rect a
  fence snaps to (n boxes and the n - 1 blocks between them, none after the last) and a preview's fit all read it. The first box
  stands right under the title bar. Tests `FenceLookTests.S20210_`.
- **[S-20211]** **A point on the block between two items is the nearer one's** (`FenceGrid.Layout.SlotAt`): a drop there lands on
  that cell, never through the fence. Tests `FenceLookTests.S20211_`.
- **[S-20214]** **A fence's item background** (owner, 2026-12-22: "as a deviation, the fence item background and text color is the same as
  the desktop ones as a default, but it should be changeable as well"): **Default** is a desktop icon's, no fill at rest, never the
  app-wide item background; a chosen colour fills each item's whole box under its highlight. The fence draws it under every
  item it shows (`FenceView.FillItems`, its card's item palette, `ItemLook.Effective`), so it stays inside the fence's round
  corners and under its thumb; the icons over it draw themselves alone and are told what they stand on (`ItemLook.OnFence` through
  `IDesktopItems.GroundOf`), a colour shown before it is kept too ([S-3731]). An icon dragged out is a free one again. Tests `FenceLookTests.S20214_`.
- **[S-20215]** **A fence's item text**: **Default** is the desktop icon's name (light with its shadow on a dark ground, the card's words
  without one on a light ground, [S-13709]), never the app-wide item text; on an item background that covers its ground (half
  opaque or more, `SelectionLook.CoversFrom`) black or white, whichever reads. A chosen colour draws the name with no shadow.
  Tests `FenceLookTests.S20215_`.
- **[S-24289]** **The files a fence finds**, which it draws itself, wear its item text as the desktop's icons in it do (2026-12-26: they stayed
  the theme's). `--check settings --kinds fence` drives it.
- **[S-20219]** **An item on a card of its own is as round as that card**: on a Transparent fence its fill, hover and selection take the
  card's corners (`FenceItemInk.Radius`, `IconSurface.Radius`, `FenceView.ApplyCorners`), no square past a round corner; so do the items of any
  Transparent list (`IGroundCorners`, which the card answers); on the
  fence's Card they keep the desktop icon's. Tests `FenceLookTests.S20219_`.
- **[S-20216]** **Hover and selection over a chosen background** are the desktop icon's wash at its strengths ([S-13019]) laid over
  the fill: white over a dark one, black over a light one, where the fill covers its ground; else by the fence's card.
- **[S-19951]** **An icon wears its fence's look while the fence holds it** (`IDesktopItemConfig.HeldLook`, `DesktopLook.Of`): its
  sizing, its icon's square and pixels and its name's place are the fence's item size and style, a free icon's the desktop's.
  Never stored: `DesktopFences.Dress` puts it on the icons from the fences at start, in every change before the sizings are
  read, and after an undo step, and an icon whose look is another repaints. An icon
  begins in its fence's look whatever the desktop's is, before it is in a window too: its view takes its name out of the panels it
  knows, never by XAML's `Parent`, which is null there (2026-12-22, two icons showed their error card at a start). Tests
  `FenceItemLookTests.S19951_`; `--check desk-select` (every look begun and changed to every other).
- **[S-19952]** **A drop cell is the same cell for an icon of any size**: a move puts the held icon's corner on the cell it will
  take, still at its own size, so a landing whose corner is on a cell's corner is that cell's, whatever its box; any other is
  the cell's under its centre ([S-13041]). Tests `FenceItemLookTests.S19952_`.
- **[S-19953]** **Out of a fence an icon takes the desktop's box again**: moved out (`DesktopFences.Land`) one icon keeps its
  corner, several keep their arrangement at the desktop's box, none over another; on the view's other layouts it takes a free
  spot at that box. A removed fence of another item size leaves its icons at the free spots nearest the cells they stood on;
  of the desktop's own, exactly where they stood ([S-13009]). Tests `FenceItemLookTests.S19953_`.
- **[S-19954]** **A fence's item size and style are undone with its boxes** ([S-13010]: `WidgetShape.HeldLook`): its box and its
  icons' are made of them, so one never comes back without the other. Tests `ArrangementUndoTests.S19954_`.
- **[S-19957]** **A fence stands its icons in a kind of list** (owner, 2026-12-22: "fences should also get this structure";
  `IHoldsDesktopItems.Style`): a **Grid** of its icon boxes, a **List** or a **Horizontal list** ([S-19958]). In a List each icon is
  one row as wide as the fence (the box the fence lays, on the surface too: until 2026-12-22 a card fitted it to the kind's least
  row, so in a wide fence only the row's left part took the pointer), at the item base's row height for the fence's density (60, 40, 30 on the default grid,
  `IHoldsDesktopItems.Density`), its icon 36, 24 or 16 by the density ([S-21590]) and its name one line of Body beside it. It is still the desktop's
  one path: the icon's own view draws the row (`DesktopLook.IsRow`, worn as [S-19951]), `FenceCells` states the cells,
  `DesktopFences` lays, drops, scrolls and puts back as in a Grid. A List takes any whole grid cells as its width. The kind and
  the density are undone with the boxes ([S-19954]). An icon dragged out is a free icon at once ([S-20222]), carried by where the row was grabbed ([S-20224]). Tests
  `FenceItemLookTests.S19957_`, `ArrangementUndoTests.S19954_`; `--check desk-select --fence list`.
- **[S-21590]** **A fence's row icons are its own sizes** (owner, 2026-12-23: "i love how the fences and list widgets look like"):
  Regular 36, Dense 24, Compact 16 (`DesktopLook.RowIcon`), no longer read from the list item's lead, which has sizes of its own:
  a change of the list item never moves a fence's icon. Test `FenceItemLookTests.S21590_`.
- **[S-19958]** **A fence's Horizontal list is one line** of its icon boxes, never a second whatever its height
  (`FenceGrid.Layout.Line`): more items than its width holds, the wheel walks it sideways an item a notch (`Scroll` counts
  items there), whole boxes always, its thumb along the foot. Tests `FenceItemLookTests.S19958_`; `--check desk-select --fence
  horizontal`.
- **[S-13043]** **A fence scrolls by whole rows**: more items than its body shows, it shows whole rows from its `Scroll`
  (the view's, [S-19610]: each screen shows it clamped between the top and its own box's last row, and no lay writes it, so
  a fence larger on one screen never stops the scroll on a smaller one; a notch moves it a row from the row the screen
  shows, `FenceGridTests.S13043_`); the mouse wheel over its body or one of its icons moves it a row a notch
  (`IDesktopFences.Scroll`, `AppHost.FenceWheel`; not an undo step), so its icons move by a row of the grid at once, on
  the grid; a thin thumb at its right edge says where it stands. An icon it does not show is drawn by no card, tucked in the
  fence's corner where it takes no room of the free desktop (`DesktopFences.Hidden`). A search fence scrolls its files the
  same way, in the view. Tests `FenceGridTests.S13043_`, `FenceRulesTests.S13043_`.
- **[S-13046]** **An icon's move: the whole icon where it lands** (the owner, 2026-11-19: "when dragging a desktop icon
  into the fence it only show the icons corners as the ghost preview. it should show the whole icon as the ghost preview.
  it should also still show the icon that is dragged with the mouse as well, not only in the fence"; amended 2026-11-23 by
  [S-16460]: "when moving a folder on the desktop under the mouse there is an additional preview of the folder or item or
  items that are moved. this should not be."): a move held by a desktop icon ([S-2008], [S-13041]; both modes, on the free
  desktop and over or in a fence alike) draws the moving icons themselves and **nothing under the pointer** ([S-16460]: the
  held icon's picture of 2026-11-19, `DragGhost.OfMove` at `SelectionLook.DragOpacity` on the surface's ghost layer, is no
  longer drawn while the move stays on the desktop; it is the shell's drag's when the move becomes one, [S-13047]). **Where the block
  lands** (on the grid or a fence's cell, stepping cell by cell, [S-11891], [S-13041]) each moving icon whole, in the icon
  size and layout of what it is over (its highlight, icon and name: the card itself, [S-13970]; one crossing between
  the free desktop and a fence of another item size or style takes the new look at once, [S-20222]), at `SelectionLook.Landing` as its
  ghost, with its corner marks ([S-11889]) and the local grid ([S-11874]); cards a mixed block carries stay solid. Every
  moving card is drawn over every other card while it moves (`DesktopWindow.LiftMoving`) and back in the view's paint
  order ([S-874], [S-13042]) when it lands or the move is undone: before, a free icon moved onto a fence later in the
  view's order stood under the fence's body, so only its corner marks (on the marker plates above every card) showed
  there. While the block is going to another display ([S-78]) the cards fade as before. Cause and fix in
  `DesktopWindow.Selection.cs` (`BeginMove`, `StepMove`, `EndMoveLook`) and `WidgetCard.SetGhost`. `--check desk-select`
  draws a move into the fence and one on the free desktop mid-move (`<out>.move-fence.png`, `<out>.move-free.png`;
  `--icon-layout below|beside|icononly`) and checks the ghost, the lift, that no picture is under the pointer and where the
  icon lands. Needs a live check: the real pointer dragging an icon over a fence and back, two displays.
- **[S-13047]** **One picture under the pointer, into a fence and out** (the owner, 2026-11-20: "when moving an item
  into a fence the preview in my mouse changes, this should still not be. same preview under my mouse"; since 2026-11-23
  that picture is none, [S-16460]): what a desktop icon's move shows under the pointer ([S-13046]) is the same from the
  press to the release: over the free desktop, a fence's title bar and body and the icons it holds, and leaving it; the
  fence still shows where it lands. **A
  fence and every icon it holds are never a drop target the move is handed to** (`DesktopDragOut.DropTarget` over
  `DesktopFences.FenceAt`): a fence's icons are cards of their own drawn over it, and one that takes files (every desktop
  item does: a folder, an app, a shortcut, [S-5587]) turned the move into the shell's drag ([S-11878]) as the pointer
  reached it, so the move was given up halfway into the fence (its cards back home, its landing ghost gone) and Windows'
  drag picture with its glyph and caption took over. Now a move over a fenced icon lands on its cell as anywhere in the
  fence ([S-13041]), and a shell drag of the desktop's icons over one does too (`AppHost.FenceTakesDeskDrag`). **Where the
  move does become the shell's drag** (off the desktop, onto a free folder or app) the drag shows the picture the move
  composed at its press (the held icon alone, [S-13048]; Windows' drag needs one, and the moving icons go back home there,
  so it is the only thing under the pointer) held at the move's own grab (`DesktopWindow.HandedMove`; `AppHost.DragPicture`, `BeginDrag`), and its icons land by that
  grab ([S-5546]): before, the picture was composed again with the icons back home and the grab clamped to the icon's
  corner, so it jumped under the pointer. Windows' own glyph and caption over a real drop target stay, as Explorer's.
  Tests `FenceGridTests.S13047_`; `--check desk-select` moves twinU onto twinP in the fence by way of the fence's title bar
  (`<out>.move-fence-icon.png`: no picture all the way, never handed over; a move over the free twinU is) and hands
  a move to the shell's drag (the held icon's picture carried, none shown before). Needs a live pass: the real pointer moving an icon across a full fence
  and out again, and off the desktop onto an app's window.
- **[S-13048]** **Several icons moved: the held icon alone in the move's picture** (the owner, 2026-11-20: "when i move
  around multiple desktop icons there is an additional preview with the count showing over the mouse. this should not
  be. remove that."): the picture a move held by a desktop icon composes ([S-13046]: edit mode or not,
  on the free desktop, into, inside and out of a fence) is the icon that was grabbed alone, whole, see-through at
  `SelectionLook.DragOpacity`, held where it was grabbed, whatever the number of icons moving: never the other moving
  icons stacked behind it and never their number in a badge (`DragGhost.OfMove`, the SDK's Files/: Explorer's picture of
  one item, [S-5564], [S-5565], composed by `DesktopWindow.DeskDragPicture` from the held icon's `DragIcon`). On the
  desktop it is not drawn at all ([S-16460]); how many move and where shows where the block lands: every moving icon's
  whole ghost ([S-13046]). When the move becomes the shell's drag (off the desktop, onto a free folder or app, [S-11878])
  the drag carries it ([S-13047]). Before, the move composed Explorer's stack of the moving icons (the held one
  in front, up to two behind it, their count in a badge), a second preview over the moving icons' own ghosts. Explorer's
  stack with its count stays for a drag that starts as the shell's elsewhere: the folder widget's rows ([S-1332]) and a
  search fence's files ([S-13023]). Windows' own desktop stacks several with their count: a difference by the owner's word
  ([S-13100]). Tests `DragGhostTests.S13048_`; `--check desk-select` moves two icons on the free desktop and two into the
  fence (`<out>.move-several-free.png`, `<out>.move-several-fence.png`): no picture under the pointer, every moving icon a
  ghost where it lands; and hands a move of two to the shell's drag, whose picture is one icon's square held where it was
  grabbed with nothing opaque in it (no badge). Needs a live pass: the real pointer moving several selected icons on the
  desktop, into a fence and off the desktop onto an app.
- **[S-16460]** **Nothing under the pointer while icons move on the desktop** (the owner, 2026-11-23: "when moving a folder
  on the desktop under the mouse there is an additional preview of the folder or item or items that are moved. this should
  not be."): a move held by a desktop icon (one or several, edit mode or locked, on the free desktop, into, inside and out of
  a fence, over its title bar and the icons it holds) draws the moving icons themselves where the block lands, whole, as
  their ghosts ([S-13046]), and no second picture of them: no `DragGhost.OfMove` picture on the surface's ghost layer, no
  drag image, no held icon under the pointer. Before, from [S-13046] (2026-11-19) the held icon's picture followed the
  pointer at `SelectionLook.DragOpacity` beside the moving icons' ghosts. The move still composes that picture at its press
  (`DesktopWindow.BeginMove`, `MoveSession.Picture`) because **when the move becomes the shell's drag** (off the desktop,
  over another program's window or a free folder or app that takes the files, `DesktopDragOut`, [S-11878]) Windows' drag needs
  a picture and the moving icons go back home there: the drag carries the held icon alone, held where it was grabbed
  ([S-13047], [S-13048]), the first picture under the pointer in that move; a shell drag of the desktop's icons that comes back
  over the desktop keeps it ([S-13026]: the icons do not move during a shell drag, but over a fence, [S-20220]). One
  place: `DesktopWindow.StepMove`. `--check desk-select` asks for no picture mid-move in every on-desktop move (one and
  several, into the fence, by its title bar, on the free desktop, out of the fence) and for the held icon's picture carried
  by the shell's drag. Needs a live pass: the real pointer moving a folder and several icons on the desktop and into a
  fence, then off the desktop onto an app (the shell's drag shows the held icon).
- **[S-16461]** **Several icons into a fence land together** (the owner, 2026-11-23: "when moving multiple desktop icons into
  a fence it does not always work, sometimes when one desktop icon enters first before the mouse entered it does not move
  one of the widgets inside."): where a move of desktop icons lands is decided once, for the whole move, by the icon the
  pointer holds (`DesktopFences.Land`'s `held`; icons nudged with the keys, which have no pointer: the first moving icon in
  reading order). Dropped with the held icon on a fence's body ([S-13041], its cell by `DropCell`), every desktop icon the
  move carries is that fence's: the block in reading order from the place the held icon's cell stands for (the held icon on
  that cell where the icons before it fit in front of it), each on a cell of its own when the fence is laid, leaving any
  fence it was in, whether its own box was over the fence or still outside it; cards stay free ([S-13005]).
  Dropped anywhere else none is a fence's ([S-16463]). Cause: `Land` asked each icon's own centre (`Under` per icon), while
  the move's block followed the held icon's cell; an icon of the block left or above the held one (the held icon on the
  fence's first column or row, or pulled back to the first free cell) or right of or below it (the held icon on the last
  column or row) stood outside the body and stayed a free icon. The same rule for the move (`DesktopWindow.CommitMove`),
  the shell's drag of the desktop's icons dropped back (`AppHost.MoveDeskDrag`) and the keys (`FlushNudge`), through
  `AppHost.Land`'s `held`. Tests `FenceGridTests.S16461_`; `--check desk-select` moves twinP with twinU above it into the
  fence's first row by way of a stop where twinU's box is on the body and the pointer below it
  (`<out>.move-several-first-via.png`, `.move-several-first-in.png`): both are the fence's. The other icons' ghosts follow
  the block during the move (`BlockMove`); on the drop they take the cells after the held icon's. Needs a live pass: the
  real pointer moving several selected icons into a fence from each side.
- **[S-16462]** **A fence too small for all of them takes them all** (decided 2026-11-23 with [S-16461]): more icons dropped
  into a fence than its body has free cells are all the fence's, in their order; its body shows whole rows from its scroll
  and the rest wait in rows it scrolls to ([S-13043]: the wheel over it, the thumb at its edge says there is more).
  Never some in and some out, never an icon lost: each keeps its icon on the view (tucked in
  the fence's corner while not shown, [S-13042]). The fence does not grow (a drop changes no fence's size, [S-13041]).
  Tests `FenceGridTests.S16462_`.
- **[S-16463]** **The pointer outside a fence: no icon lands in it, none is left under it** (with [S-16461]): a move let go
  with the held icon off every fence's body (on the free desktop, on a fence's title bar) makes none of its icons a fence's,
  even one whose box stands on a fence's body (it entered first). Each is a free icon where it stands; one whose centre
  stands on a fence that does not move (title bar or body) steps to the nearest free cell of the desktop
  (`DesktopGrid.NearestFree` round every other widget), so no free icon is drawn under a fence's body (a fence made after
  its icons paints over them, [S-13042]); with no free cell left it stays where it stands. Tests `FenceGridTests.S16463_`;
  `--check desk-select` lets go twinP below the fence with twinU's box on its body (`<out>.move-several-first.png`): neither
  is the fence's and twinU stands clear of it.
- **[S-13018]** **A lasso names an area** (the owner, 2026-11-19: "when creating a lasso over a certain area it should
  show the option to add a widget over that area or add a fence over that area"; 2027-01-02: "when i lasso drag over empty
  space remove the add widget here call"): a lasso let go over empty desktop, locked (the band, [S-5544]) or in edit mode
  ([S-1581]), that touched no widget and spans at least two grid cells each way (`LassoArea.Offered`, `MinCells`) opens at
  the release the menu of a drawn rectangle ([S-13007], `AppHost.FenceCreateEntries`), its one line **Create fence here**:
  a fence on the area snapped out to whole cells and at least the kind's minimum, taking in the free icons whose middle is
  inside it (`LassoArea.IconsInside`), one undo step. A lasso that touched something is a selection and opens nothing, and
  so does one in a build without the fence. Escape or a click elsewhere closes the menu. Drawn by `--render menu`
  (`desk-fence-create`). Tests `LassoAreaTests.S13018_`.
- **[S-13024]** **The band stays while its menu is open** (the owner, 2026-11-19: "when the add widget here
  context menu comes up the lasso select should stay visible"): while the menu of a let-go lasso ([S-13018]) or of a
  drawn right-drag rectangle ([S-13007]) is open, the band stays drawn where it was let go, in its one look; it goes with
  the menu (a pick, Escape, a click elsewhere, the pointer gone, [S-25125]). A lasso that opens no menu goes at its
  release. `DesktopWindow.OfferArea`.
- **[S-25125]** **Moving away takes the offer and its area back** (the owner, 2027-01-02: "when lasso draging over the empty
  space when moving away with the mouse it should fade away the selection too"): while that menu is open its strength follows
  how far the pointer is from the menu's box, never from the area or by time (`OfferFade.Strength`): whole up to 48 away,
  less with every step further, gone at 160. The menu and the band are drawn at that one strength, so they fade as one and
  come back as one when the pointer turns round. At 160 the menu closes, and with it the band: nothing is left to click or to
  come back. Where the menu had to open away from the pointer (at a display's edge) that distance is added to both, so the
  offer is whole as it opens wherever it stands, and the way to it only ever makes it stronger. The pointer standing still
  (the keys, a touch) changes nothing. With animations off ([S-1010]) both stand whole until 160 and go at once. Tests
  `OfferFadeTests.S25125_`; `--check desk-select` opens it for real and moves away.

Needs a manual pass on the live desktop: everything above that a pointer does (the right-drag rectangle and its menu, a
drag into, out of and between fences, a drop from Explorer onto a fence, the band reaching into one, the arrows across),
on one display and two of different scales; a rule taking a downloaded file; Remove fence's question and its undo.

## Windows' desktop parity (PARITY)

The owner, 2026-11-19: "make sure that this is deeply integrated into windows and how the desktop natively works.
dragging and dropping stuff on the desktop, removing and undoing deletions, and copy pasting onto the desktop should all
be possible without noticing a difference to normal windows." The audit (behaviour, Windows, Themia, gap, fix) was made
against the DESKTOP section's rules; what it found missing is here.

- **[S-13100]** **The audit's result**, for free icons and icons in fences alike: drags in from Explorer and apps, out to
  Explorer, folders, apps and the Recycle Bin, between displays and onto a folder icon, the right-drag menu from outside,
  drops of a URL (a `.url` file, the shell's) and of plain text (refused, as Explorer's), Delete and Shift+Delete with the
  shell's prompts, Ctrl+C/X/V and the clipboard's formats both ways (CF_HDROP, Shell IDList, Preferred DropEffect), paste
  at the click, F2 with Explorer's rules, type-to-find, the arrows, Enter, Alt+Enter, Ctrl+A, F5, the Menu key and
  Shift+F10, and live sync through the shell's change notifications were Explorer's already ([S-5540]..[S-5597]). Fixed:
  Ctrl+Shift+N ([S-13101]), Explorer's undo of the desktop's own file operations beyond a delete ([S-13102]), the menu's
  Undo line ([S-13103]), Ctrl+Shift+C ([S-13104]). A right-drag of Themia's own icons ([S-23881]), a drag of a
  shell item ([S-23880]) and Paste shortcut into a fence ([S-23884]) came later. Left, with why: a right-drag of Themia's
  own icons into another program's window ([S-23881]). Different by the owner's word: a move
  of icons on the desktop shows no picture under the pointer, the icons themselves moving, where Explorer drags a picture of
  them, several stacked with their count ([S-13048], [S-16460]); a shortcut's icon has no arrow, where Explorer's has
  the shell's (owner, 2026-12-17, WR-104, [S-5512]).
- **[S-13101]** **Ctrl+Shift+N** makes a new folder in the user's desktop folder, as in Explorer (`WidgetKey.NewFolder`),
  landing in the fence that has the keys, else at the last press on that display's empty desktop, else at its first free
  spot, with its rename box open ([S-5552]); one step of the undo log ([S-13102]). Tests `DesktopFileUndoTests.S13101_`.
- **[S-13102]** **Explorer's undo for the desktop's file operations** (`DesktopFileUndo`, a `DesktopFileStep` the undo log
  carries both ways as [S-5597]'s delete, `UndoAction.DesktopFiles`): Explorer's undo lives in its own process, out of reach,
  so the desktop's undo log carries each step's files itself. A **paste** (a copy: its undo recycles the copies; a cut: its
  undo moves each back into the folder it came from), a **drop from outside** onto the desktop or a fence (by what the
  shell did: a copy, a move, a link), **Paste shortcut**, **New › Folder** and Ctrl+Shift+N, **New › a file**, and a
  **rename** (F2, the menu's Rename: its undo gives the old name back) are each one step, recorded when a read of the desktop
  sees what it brought (the landing that named it, [S-5591]; a rename heard from the shell's notification), with the
  arrangement's step: the icons come back where they stood. **Redo** does it again where it still can (the copy from its
  source, the move, the folder under its name, the rename; a shortcut or a template's file is not made again). Every undo
  and redo runs through the shell's own file operations (their prompts and conflict dialogs, the Recycle Bin, never a
  permanent delete), never over something already there; what had to be left is said in one notice. Items an undo brings
  back keep their icons in place till they are listed ([S-5597]'s wait). A step with a file side is a step even where the
  arrangement stays (a rename). Tests `DesktopFileUndoTests.S13102_`.
- **[S-23201]** **One rename box, where the user is** (owner, 2026-12-25: "renaming a folder on the desktop does not work
  yet"). A view shown on two displays draws one icon widget on both. The box was matched by the widget alone, so F2 opened it
  on both displays; the second took the caret, the first lost it, committed an unchanged name and closed both. The host holds
  the box as the key, the widget **and the surface** (`AppHost.RenamesOn`; each surface answers for itself,
  `SurfaceDesktopItems`): the display of the last gesture. A drag's drop target is held the same way (`DropsOn`), and a
  gesture on an icon says its display (`GestureOn`), as [S-5540]'s order does.
- **[S-23202]** **How the box is left** (`RenameEnd`): Enter keeps a refused name open with its tip. Left any other way (a
  press on empty desktop, another icon, a card or the other display, another window) the name typed is taken; one Windows
  refuses, or one taken, is given up with a notice that says why, and an empty one without a word. Before, a press elsewhere
  threw the typed name away. A right-click in the box is the box's own menu, not the icon's.
- **[S-23203]** The item under its new name takes the selection when it comes only while the user has not gone on: a click, a
  key or a band meanwhile keeps the selection where it put it.
- **[S-23204]** **A slow second click on the name** of the one selected icon renames it, as Explorer: the desktop had the keys
  before the press, no Ctrl or Shift, the release on the name, and no double-click, drag, press or key within Windows'
  double-click time (`DesktopSelection.Press`, `Release`; the view's one timer). Never on an icon that opens on one click.
- **[S-23205]** **A change of case alone** ("readme" to "ReadMe") is a rename and an undo step, as in Explorer. Windows
  reports it late or not at all, so the reconcile reads it off the listing (`DesktopReconcile.Plan`).
- **[S-23206]** **Tab** in the box takes the name and opens the next icon's, Shift+Tab the one before, in the desktop's order,
  past what cannot be renamed (`DesktopRename.Neighbour`); renames one read hears are one undo step.
- **[S-23207]** What New › made opens its box on the icon of the view the command was given on. Every view that places new icons gets an icon of
  its own for it, and the box opened on the last view's, which no display may show.
- **[S-23208]** **Themia's own file work is read at once.** The desktop is read after every operation of Themia's in its
  folder and after a delete and its undo (`HostDesktopItems`), not when Windows reports it: a folder made again under a name
  just used was never reported, so it got no icon and no box. A rename is known to every read from before the shell is asked
  till it is done, and one heard while a read runs goes with that read and the next (`DesktopRenamesHeard`), so no read takes
  the new name for a new file and the icon keeps its place and its fence.
- **[S-23209]** A rename asked for from a menu opens its box once that menu has closed (`DesktopWindow.MenuOpen`): closing, it
  gives the focus back to where it was, which would close the box.
- **[S-23210]** **Copy and paste beside the file itself** ("Notes - Copy.txt", "Notes (2).txt") is known as that paste's by the
  name Windows gives a copy (`DesktopLandings.CopiedFrom`): it lands at the click and Ctrl+Z takes it away. Before, no arrival
  had the expected name, and Ctrl+Z undid the step before it. A paste cancelled or refused expects nothing any more.
- **[S-23211]** **The keys stay with the desktop when the icon that had them goes** (deleted, its file gone): Ctrl+Z right after
  Delete brings it back. Before, the keys went with its card till the next click.
- **[S-23200]** **`--check desk-files`** drives all of this through a real host, its surfaces, the shell's own operations and
  notifications, on a folder of the check's own in place of the desktop (`DesktopFolders.StandIn`) and a clipboard of its own
  (`FileClipboard.StandIn`), on one display and on two that show one view: the renames (every way in and out, names, files,
  links, own icons, a fence's items), selection, the keys, delete, new, copy, cut, paste and their undo, sort, the menus, the
  views, icon sizes and layouts, and the parity of [S-23740]..[S-23746]. Nothing of the user's is touched and what it leaves in the Recycle Bin is taken out again. Keys
  are posted, not pressed; its windows do become active, so run it on a Windows desktop of its own (`scripts/own-desktop.py`),
  where neither they nor a prompt reaches the user's screen. The rules' tests: `DesktopRenameFlowTests`.

Needs a manual pass on the live desktop: the slow second click with a real mouse, a rename of a folder in use (the shell's
prompt), opening icons, and a drag to Explorer, the Recycle Bin and an app.

The owner, 2026-12-25: "we now replace the windows desktop shell completely so we need to have at least the same amount of
functionality as them. for example when i drag an image from a website, does that work without problems and in the same way? or
when i drag an email etc. it needs to feature match what windows offers natively."

- **[S-23740]** **Windows decides what can be dropped.** Themia read a drag first and refused one that read empty, so three
  kinds Windows takes were refused: files a browser holds back till the drop (a mail of the new Outlook, an attachment of a web
  mail: `CF_HDROP` offered, `GetData` failing while the drag runs), virtual files under a name Windows cleans ("RE: Budget?.msg"),
  and virtual files with ANSI names. The desktop, a fence and a folder now ask the folder's own shell target whatever the drag
  reads as; it answers None to what it does not take (selected text, a bare picture, as on Explorer's desktop). A drop whose names
  cannot be read lands what comes next at its point ([S-5591]). `--check drop` drops twelve sources (a web image, a link, mails of both
  Outlooks, attachments, old programs' files, text) into Windows' target straight and through the surface: the same files both ways.
- **[S-23741]** **Thumbnails**, as on Explorer's desktop: a file with one (a photo, a video, a document its program draws) shows it in
  the icon's place, the icon standing till it is there, a sync engine's mark over it (`DesktopIconOverlay.OnThumbnail`), read again
  when the file changes. None for a file in the cloud alone (it would be downloaded), nor with Explorer's "Always show icons, never
  thumbnails". One is made at a time, beside the icons, so a long video holds up no icon.
- **[S-24769]** **Icons are asked of the shell on a single-threaded apartment** (`StaWorker`; one thread for the icons, one for the thumbnails). On a multithreaded one the
  handler of internet shortcuts (`.url`: a game launcher's, a web page's) cannot be made, and the shell gives the blank page for each, without an error.
- **[S-24771]** **The Recycle Bin's icon follows the bin itself**: empty or full as `RecycleBinStatus` knows it, drawn from the two icons Windows names for it (the user's own choice first,
  `IconLocation`), so emptying it shows at once. The shell's own icon is up to date only some time later; it is drawn while the bin has not been read, or where Windows names none. Tests `IconLocationTests`.
- **[S-23742]** **Alt+F4 on the desktop** opens Windows' own shut-down dialog, as on Explorer's (`ShutDownDialog`), and nothing
  closes a surface but Themia (`AppWindow.Closing` is refused).
- **[S-23743]** **Explorer's other chords**: Ctrl+D deletes (`WidgetKey.DeleteFile`, a key of its own, so Ctrl+D takes nothing out of a
  list of tasks or habits), Ctrl+R refreshes, Ctrl+Insert copies, Shift+Insert pastes.
- **[S-23744]** **F2 with several selected**: the name typed is every one's, numbered ("Trip (1).jpg", "Trip (2).png"), each keeping its
  extension and place, a number already taken passed over (`DesktopRename.Several`); one operation, one undo step.
- **[S-23745]** **Files other programs save are seen at once.** The shell's notifications stop for a while after a delete of
  Themia's on the desktop: a file saved then got no icon. The desktop's folders are watched on disk too (`FolderWatch.OfDesktop`),
  renames with both names; the shell's notifications still tell of shell items, icons and overlays.
- **[S-23746]** **A finished cut empties its own clipboard alone** (`FileClipboardContent.Sequence`): what the user copied or cut
  while the files were still moving was wiped before. A cut made in Explorer and pasted here empties it too, as Explorer does.

Tests `DesktopParityRulesTests`, `--check desk-files --part parity`, `--check drop`. Needs a manual pass: real drags from a
browser, both Outlooks and Explorer (the right button's menu too), and the shut-down dialog itself, asked for but never opened.

- **[S-23880]** **This PC and the Recycle Bin dragged into another program or onto a folder** are handed over as Explorer hands
  them, a shell item to link to (`DeskDrag.ShellItems`; the bytes of the shell's own data object under its format's name,
  `ItemDrag.ShellIdListFormat`), while only shell items are dragged; beside files the files alone go ([S-5586]).
- **[S-23881]** **The right button drags the desktop's icons** (`AppHost.RightDrag.cs`), as on Explorer's desktop: the selection the
  icon is in, else that icon alone, which is then selected. The icons stay where they are, the held one's picture follows the
  pointer, and nothing happens until it is let go. On empty desktop of any display or over a fence a menu asks: **Copy here**,
  **Move here**, **Create shortcuts here**, **Cancel** (`DesktopCommands.DropChoices`: no copy or shortcut of what is no file); each is
  one undo step and lands there. On a folder, a program or the Recycle Bin Windows' own menu for that target opens. Escape, or
  letting go off the desktop, gives it up. The card holds the pointer itself, so the drag ends at the desktop's edge: whether the drag
  XAML starts from a right press reaches another program as a right-button drag is not known, and one taken for a left drag would move
  files unasked. A right-drag of empty desktop still draws a fence ([S-13007]).
- **[S-23882]** **An icon of the desktop dropped on another icon** (a folder, a program, the Recycle Bin) is taken by it:
  Themia's own drag comes with no data object of a source, for which `WidgetDrag` refused every folder. A right-button drag from
  another program opens Windows' own menu, over the desktop too (the shell's target remembers the button).
- **[S-23883]** **Shortcuts are made by the folder's own target** (`DragDropInterop.LinkInto`: a drop with Ctrl+Shift), named by Windows,
  for Create shortcuts here and Paste shortcut; the arrivals are known by the file's name in theirs (`DesktopLandings.CopiedFrom`).
- **[S-23884]** **What a menu opened on a fence brings lands in the fence**: Paste, Paste shortcut, New › and the classic menu's
  commands (`AppHost.LandingAt`, asked as the menu opens: open, it covers the place).
- **[S-23885]** **One command's files are one undo step** though the desktop is read between two of them (`UndoLog.Extend`): Ctrl+Z
  after a paste of several took only the last ones away.

Tests `S23880_`..`S23885_`, `--check desk-files --part drags`, `--check drop`. Needs a manual pass: the right button's drag with a real
mouse, over two displays too, and This PC dragged into Explorer.

The owner, 2026-12-26: "when someone moves an item from the desktop folder in their file explorer onto the desktop it currently
shows as same destination, themia should recognize that and should not try to move it onto the desktop but if it is not already on
the desktop place it as item there in that view."

- **[S-24490]** **What lies in the desktop folder already is placed, never moved** (`DesktopDrop.Way`, `AppHost.DeskFiles.cs`). A drop
  handed every file to the desktop folder's own target, which for one already there opens Windows' "same destination" dialog. A plain
  drop, or one with Shift, on empty desktop or a fence now places such files as icons, and nothing touches them. Ctrl (a copy beside it)
  and Alt or Ctrl+Shift (a shortcut) are Windows' as before, where the source allows them.
- **[S-24491]** **Told by the folder, not by its name** (`DesktopDrop.Of`, `FolderNames`): the user's desktop folder as Windows names it
  (redirected to OneDrive or a server too) and the public one, in any case and with any slash; a folder called otherwise (a short
  name, a mapped drive, a link) is asked of the disk, each once a drag, one on a server only where the desktop is on one. A subfolder's
  file is not on the desktop: it is moved. A file Windows lists on no desktop (a hidden one) has no icon and is refused.
- **[S-24492]** **The source is never told of a move** when icons were placed (`DesktopDrop.Answer`), whatever Windows did with others
  of the same drag: a source told so may delete what it dragged.
- **[S-24493]** **Some there already, some not**: the first are placed, the others go to the shell's target alone, in a data object made
  for them, and land beside them. The caption is the others' (Move to Desktop). Two undo steps: the files, then the icons.
- **[S-24494]** **The right button** asks with Themia's own menu ([S-23881]'s lines) when any of the files is there already: Move here
  places those and moves the others. With none, Windows' own menu ([S-23882]).
- **[S-24495]** **Where they stand** (`DesktopPlacing.Place`): an item the view does not show yet gets its icon on it; one it shows, free or in a fence, has its icon moved there. On the icon grid at the pointer or the nearest free
  spot, each on one of its own; on a fence from the cell under the pointer, on its title bar at its end ([S-13041]'s landing). One undo step;
  other views stay as they are.
- **[S-24496]** **The same elsewhere**: a cut in the desktop folder pasted onto the desktop places what the view lacks where a paste
  lands (what it shows stays; at a menu's click both go there, into a fence all), and empties the clipboard. A folder's icon refuses
  what lies in that folder already and the folder itself (`FileDrops.StaysPut`), as the folder widget does ([S-1332]).
- **[S-24497]** **The drag says so**: over the desktop its picture alone where icons only move, as an icon's own move ([S-5546]); "Add icon"
  with no copy or move mark where the view gets one it does not show.
- **[S-24498]** **A move from outside is an undo step** ([S-13102]): the shell answers None to a move it carried out itself, so that the
  source deletes nothing, and the step was never made. It is read from what the shell leaves on the data object (`Logical Performed
  DropEffect`), for the undo log alone.

Tests `DesktopDropTests`, `--check desk-files --part drags`, `--check drop`. Needs a manual pass: real drags out of Explorer, an Open dialog
and another file manager, the caption and the right button's menu. Left: Paste in the shell's classic menu (Show more options) is the
shell's own and still says "same destination".
- **[S-13103]** **The background menu's Undo line**, as Explorer's ("Undo Delete", "Undo Rename", "Undo Copy", "Undo
  Move", "Undo New folder", "Undo New", "Undo Shortcut"; Ctrl+Z beside it), after Paste shortcut, while Ctrl+Z would take
  back one of the desktop's file steps ([S-5597], [S-13102]); an arrangement's step (a move of icons) gets no line, as
  Explorer's has none. Tests `DesktopFileUndoTests.S13103_`, `DesktopEdgeTests.S5548_S13103_`.
- **[S-13017]** **The first press after another app drags** (the owner, 2026-11-19: "sometimes when dragging on the
  desktop immediately after i was in a different application i have to click twice for the drag to work"): a press on
  a card, an icon or empty desktop gives the keys to the desktop (a card's lease, [S-800]; the empty desktop's hold,
  [S-5550]), which needs the surface to be the foreground window. Taken during the press, the activation took the
  pointer from what had just captured it (the band, a move), so the drag ended at once; Explorer's desktop starts it on
  the first press. The surface now takes the foreground (and the focus that needs it) when the press lets go
  (`DesktopWindow.TakeForeground`: deferred while a mouse button is down, run on the release or the next move with no
  button down, if the keys are still meant for it). Win32 focus: **not confirmed on a live desktop**.
- **[S-13025]** **The first drag after another app, through the shell** (the owner, 2026-11-19: "there is still a bug with
  the dragging of the desktop icons. sometimes i have to clikc again for the dragging to start working"): a drag of ours
  that becomes the shell's (an icon's move reaching a fence or leaving the desktop, [S-11878]; every drag of a fence's
  items, [S-13006]; any `ItemDrag`) runs OLE's drag loop on the UI thread, which follows the mouse through a capture, and
  Windows gives the capture of a window that is not the foreground only the mouse over that window's visible part; OLE's
  capture window is hidden, so a drag begun while another app was in front saw no mouse and ended with nothing, and the
  press after the first one's release (which had made the surface the foreground, [S-13017]) worked. The window a drag
  starts from now becomes the foreground window right before the drag starts, press held or not (`ItemDrag` asks the
  host, `DesktopWindow.TakeForegroundForDrag`; the rule `PressForeground.When`: a plain press still waits for its release,
  a shell drag does not, a full-screen app over the display keeps it); nothing holds the pointer captured then (the
  card's move let it go, a fence item never took it). Each drag's start logs whether the surface was, became or could not
  become the foreground window. Tests `DeskFixesTests.S13025_`, `S13017_`. Win32 focus and OLE's loop: **not confirmed
  on a live desktop**.
- **[S-13104]** **Ctrl+Shift+C** copies the selected files' paths, quoted, a line each, as Explorer's Copy as path
  (`FileMenuEntries.CopyAsPath`, the menu line's own).

Needs a manual pass on the live desktop: each undo and redo of [S-13102] against Explorer's own (a paste of a copy and of
a cut, a drop from Explorer, Paste shortcut, New › Folder, Ctrl+Shift+N, New › a file, a rename), the Undo line's word, and
Ctrl+Shift+C.

## Own desktop icons: drops and app layouts (PD)

Original `widgets/others/shortcut` S-28..S-38, S-50..S-60, S-65, S-68..S-74. What was the Shortcut widget
is an own icon of the Desktop icon module (`src/Widgets/Themia.Widget.DesktopItem`, its SPEC.md: one
target per widget, its drops, [S-9508]; the list of many, its reorder and its drag out went on
2026-11-13, and the kind `shortcut` itself on 2026-11-14, merged into `desktopItem`). Here: the
app layouts and the host's side of a drop: the SDK's `LayoutTree`, `LayoutPlan` and
`Model/Configs/AppLayoutModel.cs` (with `IHoldsAppLayouts`), Core's `LayoutWindows` and `Files/DropUrls`;
App: `Services/AppLayoutLauncher.cs`, `Shell/LayoutEditorWindow.cs` (behind `IWidgetHost.AppLayouts`).
Tests: `ShortcutsDropLayoutTests`; a drop onto an own icon, the module's `OwnIconDropTests`; a layout's config, the module host's `OwnIconHostTests`.

- [S-1400], [S-1401]: a drop onto an own icon that waits for setup, now the Desktop icon module's [S-9508].
  [S-1410], [S-1415] (reorder by drag, dragging items out and between Shortcuts widgets): retired with
  the list of many, 2026-11-13; since 2026-11-14 an own icon is moved and dragged out as every desktop
  icon is ([S-5546], [S-5549]).
- [S-1402] Browser links: `UniformResourceLocatorW`, else the http(s) lines of the text. A Start menu app
  (shell items, no paths) is found by name among the Start menu's shortcuts and becomes that `.lnk`; a
  packaged (Store / MSIX) app with no shortcut becomes its Apps-folder item
  `shell:AppsFolder\<AUMID>` from the item's parsing name, named as Start names it (issue 189: Claude).
  `LaunchTargets` accepts that one shell name with a separator, and only for a packaged app's id
  (`<name>_<13-char publisher id>!<app id>`, `IsPackagedAppId`); anything else is skipped (logged).
- [S-1403] App layout tree: a pane or a split (side by side / stacked, first-child share 0.05..0.95).
  Split keeps the pane as the first half plus a new empty pane; remove gives the sibling the space and
  never leaves zero panes; depth ≤ 6.
- [S-1404] A pane opens an App (Start menu `.lnk`/`.exe`), a Web address, a File or a Folder; a blank
  target clears it; switching the source in the editor clears it. "Move it if it is already open"
  (orig. reuseIfRunning, default on) applies to App and File only.
- [S-1405] An app layout is an own desktop icon with a `Layout` and an empty target; named by its label, else "App layout"; its
  tooltip says "No apps yet / 1 app / N apps"; its icon stacks up to 4 pane icons (layout glyph when none).
  Its menu is the desktop's ([S-5582]): Rename and Delete in the icon row, Open layout (off with no apps), Edit layout…, Properties….
- [S-1406] Repair: a missing/odd tree, a split missing a side, NaN or out-of-range ratios, broken
  assignments, repeated ids and over-deep nesting are mended loudly; a layout's target is blanked.
- [S-1407] Opening walks the tree against the work area of the display the widget is on (orig. S-52:
  50/50 side by side = x 0..50 and 50..100); an empty layout does nothing (S-53); the same target twice
  opens once; panes in pixels are never smaller than 100 × 80. Each pane launches through
  `ShellLauncher.Open(target, out pid)` (allow-listed, never arguments — orig. per-pane args not ported).
- [S-1408] A window is restored, moved without activation or z-order change, widened by its invisible
  DWM border, and put back (≤ 3 times) when it drifts more than 8 px / 24 px right after.
- [S-1409] Window matching is event-driven (WinEvent show / rename / foreground / location; no polling,
  no sleeps; a 10 s give-up that takes a splash fallback). Folder panes take only a new or activated
  `CabinetWClass` window; others take the started process's window or a new/activated window of the
  pane's exe (link target, file association, default https browser). Never an `explorer.exe` window that
  is not a folder window, never Themia's own. An app already running is moved instead of started when
  reuse is on (never for URLs or folders).
- [S-1411] "Edit layout…" (the desktop's menu for the icon, [S-5582], and its page's Target on a layout) and "App layout…" (its page's Target, [S-9509], then
  straight into the editor) open one editor window for the app, retargeted when asked again; Done closes it, and Escape once nothing on its page is open. It
  holds only the icon's id (`DesktopItemConfig.ItemId`, found through `IHoldsAppLayouts`, `AppHost.FindAppLayout`) and writes through `AppHost.Mutate`; if the icon disappears, or is no layout any more, it says so.
- [S-1412] The editor draws the panes in the primary display's shape (≤ 280 DIP tall, so the chosen pane's rows stand in sight under them); dividers drag
  live and save once on release.
- [S-1413] Each pane: split side by side / top and bottom / remove (not on the only pane), and centred
  the icon and name of what it opens, or "Choose what opens here". What it opens is chosen in the rows under the picture
  ([S-20485], [S-20486]); choosing another kind of thing clears it.
- [S-1414] Debug: `--render layout-editor <out.png> [waitMs] [--empty] [--choose]` renders the editor off-screen (`--choose`: its last pane chosen and
  that pane's Opens standing open), once it has
  settled ([S-15900]; `waitMs` later when asked, a moment on purpose), over a demo state (one `desktopItem` widget, an own icon that is the layout); nothing is launched.

Not ported: per-pane command-line arguments (allow-list rule: nothing is ever a command line); drag-out
of web, Windows-location and layout items (no file to hand over: such a drag carries nothing and only the
desktop takes it, [S-5586]); Ctrl+Z op log (as PC). Needs live
verification: drops from Explorer / Edge / Chrome / the Start menu onto an own icon on the
real surface, layout launch with Word/Outlook/Code/browser/Explorer windows on multiple monitors and
mixed DPI, the editor's divider drag, pickers and app search.

## Recent files (RECENT-FILES)

The widget is a kind of the Folder family (`src/Widgets/Themia.Widget.Folder`, its SPEC.md, [S-20250]). Here: the
host's one list it reads through `IWidgetHost.RecentFiles` (`Themia.App/Services/Files/RecentItems.cs`,
`HostFileServices.cs`; `RecentFile` and `RecentFileRules` in the SDK).

- [S-4840], [S-20252], [S-20253]: in the Folder family's `SPEC.md` (`src/Widgets/Themia.Widget.Folder/`); [S-4842], [S-4844],
  [S-4845], its kit list's, are retired with it.
- **[S-4841]** The source is the Recent Items folder (`shell:Recent`, `FOLDERID_Recent`), the
  shortcuts Windows writes on every open and Explorer's Home "Recent" is built from. The newest
  120 shortcuts by last write are resolved (`IShellLinkW` through `ShellFileOps.ResolveShortcut`,
  off the UI thread); a target that is not a fully qualified path, is a folder or is gone is left
  out; a file reached by two shortcuts is listed once, newest first, at most 40 (**[S-20251]** with its size and its
  attributes, from the one look that says it is there: the table's Size and Cloud columns). Each row: the
  shell's icon (the shared `FileIcons`, a file glyph until it comes), the name, the folder's name
  and when ("2h"). A debug render never reads the user's list.
- **[S-4843]** Live: one folder watch on Recent Items for every widget, started with the first and
  disposed with the last; a read is single-flight and runs once more for a change during it. A
  failed read keeps the last list; none at all says the list could not be read. A minute tick keeps
  "2h" honest.

## A query of files (FILE-QUERY)

What the File query widget (a kind of the Folder family, `src/Widgets/Themia.Widget.Folder`, its SPEC.md) asks of the host:
the files whose names match, in the folders the user chose (owner, 2026-12-22: "add a widget with which you can show a query
of files. like all pptx files for example."). The query is the SDK's (`Themia.Sdk/Files/FileQuery.cs`), tests `FileQueryTests`.

- **[S-20260]** The patterns, as typed: split at `;`, matched on the file's name alone with Windows' wildcards (`*`, `?`,
  `*.*` every file), case ignored, each kept once; an extension typed alone (`.pptx`) is `*.pptx`. A typed text is a trust
  boundary: nothing typed, a character no file name can hold (a path is no pattern), more than 20 patterns or 400 characters
  is refused with its reason (`FilePatterns.Parse`), never thrown, never corrected.
- **[S-20261]** The query (`FileQuery.Create`): at most 12 folders, each a full path by the Folder's own rule (`FolderPath`),
  a folder within another left out where the folders below are looked in too (its files would stand twice); null while it
  lacks a folder or a pattern. Queries that find the same have one key, whatever their order and case, and share one search.
- **[S-20262]** Bounded (`FileQueryLimits`): 20,000 folders read and 5,000 files held at most; a search that ends at one says
  so (`FileQueryResult.Capped`), so a list never passes for whole when it is not. Tests `FileQueryWalkTests.S20262_`.
- **[S-20263]** One search (Core's `FileQueryWalk`), off the UI thread and cancelled between two entries: breadth first, so
  what is near is found before a bound is hit. A folder that cannot be read is counted and passed by; a folder of the query's
  own that is not there is counted apart. A folder that leads somewhere else (a junction, a symbolic link) is not followed; a
  cloud folder, a reparse point with no target, is. Hidden files and folders are left out unless the query asks for them.
  **File and folder names are the user's: the log gets numbers and an exception's type, never a name, a path or a message.**
  Tests `FileQueryWalkTests.S20263_`.
- **[S-20264]** The searches shared and kept up to date (`IWidgetHost.Folders.Find`, `IFileQuery`; Core's `FileQueryPool`,
  the app's `FileQueries` over `FolderWatch`): one search for every widget that asks for the same, begun with the first and let
  go with the last, one at a time, once more for what changed during it. The folders are followed (change notifications, only
  for the names that match, and for folders moved in or out) from before they are read. A file come, gone or renamed is
  looked at at once, one only written at the widget's next tick (30 s); nothing changed, nothing is read. Only what changed is looked at
  ([S-24242]). A query one of whose folders cannot be followed (some network shares,
  a folder that is not there, one that went) is searched again every 5 minutes at a tick, and followed again from then. The
  card menu's Refresh searches at once. No clock of its own. Tests `FileQueryPoolTests`.
- **[S-24241]** **Folders are read a few at a time** (owner, 2026-12-26: "it can take quite a while for it to finish loading. optimize this
  also as well as possible"): sixteen are handed to at most four readers (half the processor's threads), and taken in the order they
  stand, so what is found, and what a bound cuts, is the same whatever is read first. A name that does not match costs nothing: it is
  compared where Windows' answer holds it. Tests `FileQueryAgainTests.S24241_`.
- **[S-24242]** **After a change only what changed is looked at** (`FileQueryWalk.Again`): the watch gathers each path that came, went, was
  renamed or written (`FileQueryChanges`); one that is gone takes its file, or all that was found below it, with it, a file there is
  looked at again, a folder there is searched. Changes that come within 200 ms are looked at together, as a program saves a file in
  several steps. What the query does not reach (a hidden folder, a link) stays out. The whole query is searched again only where
  the paths cannot say: more than 256 at once or changes Windows dropped (at once where the last search read at most 200 folders, else
  at the tick), one of its own folders gone, a bound passed by a folder that came. Past 5,000 files the newest stay. Until then every
  change of a large tree waited up to 30 s and read all of it again. Tests `FileQueryAgainTests.S24242_`, `FileQueryPoolTests.S24242_`.
- **[S-24243]** **The first search says how far it is** (`IFileQuery.SoFar`): the files found and the folders read so far, after 150 ms, then
  ever more seldom, every second at the most (`FileQueryPace`), so a long one does not keep the widget drawing. No share of the whole:
  nobody knows it before the search ends. A later search keeps what was found last until it ends, and only says that it runs; a
  look at changes is not said at all. Tests `S24243_`.
- **[S-24245]** What the last four queries let go had found is kept, so a widget shown again (its view switched back) lists it at once
  while the search runs; nothing is followed or read for them meanwhile. Test `FileQueryPoolTests.S24245_`.
- **[S-24244]** `--check file-query <out> --folder <own folder>` measures it on a made-up tree it writes itself: the search alone, a real
  widget's first file and whole list, how long the UI thread was held at a time, a file that comes, its view left and shown again.
  Numbers alone are written.

  Windows' own index is not used for it: the fence's search reads it ([S-13023], `FileSearch`, COM through function pointers,
  so AOT is no hindrance), but the index covers only what the user lets it (a folder outside it would look empty), lags behind
  the disk, says neither whether it is whole nor that it was cut, and its read cannot be cancelled while it waits.

## Recycle Bin (RECYCLE-BIN)

The widget is a module of its own (`src/Widgets/Themia.Widget.RecycleBin`, its SPEC.md). Here: the
host's one answer and Empty it reads through `IWidgetHost.RecycleBin` (`Themia.App/Services/RecycleBinStatus.cs`,
`HostRecycleBin.cs`; `RecycleBinState` in the SDK), which an own desktop icon on the bin shares ([S-9510]).

- [S-4860], [S-4861], [S-4862]: moved with the Recycle Bin widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.RecycleBin/`).
- **[S-4863]** Empty calls `SHEmptyRecycleBinW` without `SHERB_NOCONFIRMATION`, on its own STA
  thread: Windows asks first, then shows its progress and sound; the widget never empties on its own
  say. It is offered only when the bin has items and not twice at once; the answer is asked again
  when Windows returns, whatever the user chose. A click elsewhere on the tile opens the bin
  (`shell:RecycleBinFolder`). Debug: `--state sample`, `empty`.
- **[S-21690]** **What the bin may hold** (`RecycleBinState.Allowed`, read with the answer): the size limits Explorer keeps for each drive
  (`HKCU\…\Explorer\BitBucket\Volume\{volume}`: `MaxCapacity` in megabytes, `NukeOnDelete` where the drive skips the bin), summed over the drives that are there now (`BinAllowance.Sum`);
  a drive without a size makes it unknown. A limit changed in the bin's properties shows with the bin's next change. Tests `RecycleBinStateTests.S21690_`.
- [S-4864]: the Recycle Bin item's Empty is now a line of the desktop's menu for an own icon on the bin ([S-5582]; the icon itself [S-9510], in the Desktop icon module's `SPEC.md`, `src/Widgets/Themia.Widget.DesktopItem/`).

Needs a live pass: Empty with Windows' dialog (Yes and No), deleting a file from Explorer (the count
following within 15 s).
