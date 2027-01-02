using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// The displays: one widget surface per enabled monitor, kept in step with the monitors as they come
/// and go, finding the surface at a point, and dragging a widget from one display to another.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>Every connected display, enabled or not, as of the last display pass.</summary>
    private List<MonitorTarget> _displays = [];

    /// <summary>[S-24845] Which surfaces stand at their display's scale.</summary>
    private readonly SurfaceScales _scales = new();

    /// <summary>A display pass is already queued, so the next message need not queue another.</summary>
    private bool _displayPassQueued;

    /// <summary>
    /// Every connected display, including the ones Themia is switched off on — the Display menu's
    /// Show Themia on lists those too ([S-3545]), or there would be no way to switch them back on.
    /// </summary>
    public IReadOnlyList<MonitorTarget> Displays => _displays;

#if DEBUG
    /// <summary>Debug checks only: a stand-in display's surface counts as one of the host's surfaces (the desktop's selection lays out over them).</summary>
    internal void AdoptSurfaceForCheck(DesktopWindow window)
    {
        _windows.Add(window);
        _standIns = true;
        ForgetMetrics();
    }

    /// <summary>[S-23644] The surfaces are a check's: a display pass would close them for this PC's own displays, over the user's screen.</summary>
    private bool _standIns;

    /// <summary>[S-24760] Debug checks only: the displays are the check's (<see cref="Monitors.StandIn"/>), and the pass itself builds their surfaces.</summary>
    internal void StandInsForCheck() => _standIns = true;

    /// <summary>Debug checks only: the one undo history starts from the state as it is, without the desk ([S-884]): a check's undo steps it.</summary>
    internal void StartHistoryForCheck() => _writer.StartHistory();

    /// <summary>Debug checks only: how many steps back there are ([S-884]).</summary>
    internal int UndoStepsForCheck => _history?.UndoCount ?? 0;

    /// <summary>Debug checks only: the desk follows the host as at the app's start (<see cref="StartDesk"/>), and lets go.</summary>
    internal void StartDeskForCheck(bool start)
    {
        if (start)
        {
            StartDesk();

            // [S-884] [S-14320] And the one undo history, as it starts once the app's surfaces are built: a check's Ctrl+Z steps it.
            _writer.StartHistory();
        }
        else
        {
            StopDesk();
        }
    }

    /// <summary>
    /// [S-23200] Debug checks only: the desktop's items followed as <see cref="StartDesktop"/> follows them, over a stand-in
    /// folder (<see cref="DesktopFolders.StandIn"/>) whose notifications <paramref name="window"/> hands on; Explorer's own
    /// icons are left as they are.
    /// </summary>
    internal void FollowDesktopForCheck(nint window)
    {
        if (DesktopFolders.StandIn is null)
        {
            throw new InvalidOperationException("a check follows a stand-in desktop, never the user's");
        }

        HostDesktopItems.Instance.Listed += OnDesktopListed;
        StartDeskForCheck(start: true);
        HostDesktopItems.Instance.Start(window, _dispatcher);
    }

    /// <summary>[S-23200] Debug checks only: what <see cref="FollowDesktopForCheck"/> began ends.</summary>
    internal void LeaveDesktopForCheck()
    {
        HostDesktopItems.Instance.Listed -= OnDesktopListed;
        StartDeskForCheck(start: false);
        HostDesktopItems.Instance.Stop();
    }

    /// <summary>
    /// [S-20898] Debug checks only: a stand-in display gone, as the display pass closes the surface of a display no longer
    /// reported: the surface closed and dropped, what waited for the displays settled.
    /// </summary>
    internal void RetireSurfaceForCheck(DesktopWindow window)
    {
        window.CloseSurface();
        _windows.Remove(window);
        ForgetMetrics();
        SettleSurfaces();
    }

    /// <summary>[S-20896] Debug checks only: a stand-in display that changed (its taskbar came, went or grew), as the display pass takes it.</summary>
    internal void ChangeMonitorForCheck(DesktopWindow window, MonitorTarget monitor)
    {
        window.UpdateMonitor(monitor);
        ForgetMetrics();
        SettleSurfaces();
    }

#endif
    /// <summary>The surface whose display contains a point, in physical screen pixels — taskbar included.</summary>
    public DesktopWindow? SurfaceAt(int x, int y)
    {
        foreach (var window in _windows)
        {
            if (window.Monitor.Contains(x, y))
            {
                return window;
            }
        }

        return null;
    }

    public DesktopWindow? SurfaceUnderCursor()
        => Win32.GetCursorPos(out var cursor) ? SurfaceAt(cursor.X, cursor.Y) : null;

    /// <summary>
    /// [S-848] Something about the displays changed: run one display pass soon.
    /// <para>
    /// Coalesced, not timed. Windows sends a burst of messages for one change — a monitor waking
    /// sends several <c>WM_DISPLAYCHANGE</c> while it link-trains, and dragging the taskbar sends a
    /// <c>WM_SETTINGCHANGE</c> per step — and the first one queues a pass at low priority, behind
    /// the rest of the burst already in the queue. Each pass re-reads the topology from scratch and
    /// is idempotent, so a message arriving after it simply queues the next.
    /// </para>
    /// </summary>
    public void RequestDisplayPass()
    {
        if (_disposed || _displayPassQueued)
        {
            return;
        }

        _displayPassQueued = true;
        if (!_dispatcher.TryEnqueue(DispatcherQueuePriority.Low, RunQueuedDisplayPass))
        {
            _displayPassQueued = false;
            Log.Error(Scope, "could not queue a display pass; the surfaces keep their placement until the next display change");
        }
    }

    /// <summary>[S-24765] The screens are lit again.</summary>
    private void OnDisplaysLitForPass(bool lit)
    {
        if (lit)
        {
            RequestDisplayPass();
        }
    }

    /// <summary>[S-24765] A device came, went or got its driver: a display that runs without its path is asked for it again. Others need no pass.</summary>
    private void OnDevicesChanged()
    {
        if (_displays.Exists(d => !d.IdResolved))
        {
            RequestDisplayPass();
        }
    }

    private void RunQueuedDisplayPass()
    {
        _displayPassQueued = false;
#if DEBUG
        if (_standIns && Monitors.StandIn is null)
        {
            return;
        }
#endif
        if (_disposed)
        {
            return;
        }

        try
        {
            ReconcileDisplays();
        }
        catch (Exception ex)
        {
            // [S-24766] The surfaces there are stay; the next display message runs the pass again.
            Log.Error(Scope, "the display pass failed", ex);
        }
    }

    /// <summary>
    /// [S-844] The one display pass: give every enabled display a surface over its whole monitor,
    /// close the surfaces whose display is gone or switched off, and re-place the rest.
    /// <para>
    /// Surfaces are matched by the display's stable id, never by enumeration order, so a monitor
    /// that comes back in a different order keeps its own surface, view and layout; a surface that
    /// survives keeps its cards, so a taskbar change restarts no widget.
    /// </para>
    /// </summary>
    public void ReconcileDisplays()
    {
        var monitors = Monitors.All();

        // [S-24761] One of no size is a display mid-change: it gets its surface once it says its size.
        if (monitors.RemoveAll(m => !DisplayPlan.IsUsable(m.Info)) is > 0 and var sizeless)
        {
            Log.Warn(Scope, $"{sizeless} display(s) reported no size; left out until the next display change");
        }

        if (monitors.Count == 0)
        {
            // [S-846] Mid-change, not "no screens": build nothing, close nothing, wait for the next message.
            Log.Warn(Scope, "no displays reported; keeping the existing surfaces until the next display change");
            return;
        }

        _displays = monitors;
        var byId = new Dictionary<string, MonitorTarget>(StringComparer.Ordinal);
        foreach (var monitor in monitors)
        {
            byId.TryAdd(monitor.Id, monitor);
        }

        // A surface whose window died is closed and rebuilt rather than left as a husk.
        foreach (var dead in _windows.Where(w => !w.IsAlive).ToList())
        {
            Log.Warn(Scope, $"the surface for {dead.Monitor.GdiName} lost its window; rebuilding it");
            Retire(dead);
        }

        var rekeyed = AdoptResolvedIds(monitors, byId);
        RetireWrongScales(byId);

        var surfaces = new Dictionary<string, DisplayInfo>(StringComparer.Ordinal);
        foreach (var window in _windows)
        {
            surfaces[window.Monitor.Id] = window.Monitor.Info;
        }

        var plan = DisplayPlan.Reconcile(surfaces, [.. monitors.Select(m => m.Info)], State.DisabledMonitors);

        // [S-15668] Displays, their work areas and the views they show may be others from here on.
        ForgetMetrics();

        // [S-1705] Assignments before surfaces, so a new surface finds its view on its first layout.
        // An existing view, never a new one: views are the user's to make.
        var assigned = DisplayPlan.AssignViews(State, DisplayPlan.ViewKeys(plan.Enabled, State.MonitorViews));
        if (assigned > 0)
        {
            Log.Info(Scope, $"gave {assigned} display(s) an existing view");
            _writer.SaveSoon();

            // [S-887] The system's doing, not the user's: not something Ctrl+Z should take away.
            AdoptLayout();
        }

        foreach (var id in plan.Close)
        {
            var window = _windows.Find(w => w.Monitor.Id == id);
            if (window is null)
            {
                continue;
            }

            Retire(window);
            if (!byId.ContainsKey(id))
            {
                PauseLog.Shared.Began(PauseReason.DisplayGone, $"{window.Monitor.GdiName} is no longer reported by Windows; its widgets are closed", id);
            }

            Log.Info(Scope, $"closed the surface for {window.Monitor.GdiName}");
        }

        foreach (var info in plan.Update)
        {
            if (_windows.Find(w => w.Monitor.Id == info.Id) is { } window && byId.TryGetValue(info.Id, out var monitor))
            {
                Guarded(window, "take its changed display", () => window.UpdateMonitor(monitor));
            }
        }

        foreach (var info in plan.Create)
        {
            if (!byId.TryGetValue(info.Id, out var monitor))
            {
                continue;
            }

            DesktopWindow? window = null;
            try
            {
                window = new DesktopWindow(this, monitor);
                _windows.Add(window);
                ShowOrHold(window);
                PauseLog.Shared.Ended(PauseReason.DisplayGone, $"{monitor.GdiName} is back; its widgets are built again", monitor.Id);

                // The id is what the state file keys this display by; the log is the one place it is shown.
                Log.Info(Scope, $"surface up for {monitor.GdiName} as '{monitor.Id}'");
            }
            catch (Exception ex)
            {
                // One bad display must not cost the user every other monitor's widgets.
                Log.Error(Scope, $"could not create the widget surface for {monitor.GdiName}", ex);

                // [S-24766] Nor may a half-made one stand for it: the next pass makes it anew.
                if (window is not null)
                {
                    Retire(window);
                }
            }
        }

        ForgetMetrics();

        // [S-849] Every surface is checked against its monitor whether or not the monitor changed: a
        // DPI change resizes the window to the rect Windows suggests, and that is not the monitor.
        foreach (var window in _windows)
        {
            Guarded(window, "be put over its display", () =>
            {
                window.EnsurePlacement();
                window.DisplaysPassed();
            });
        }

        // [S-24764] Nothing stays selected out of sight: Delete would act on it.
        ChangeSelection(Selection.KeepShown(_windows.Where(w => w.IsAlive).Select(w => w.CurrentViewId)));
        if (plan.Close.Count > 0)
        {
            ClearDeskSelection();
        }

        // [S-928] Displays of other bounds, or others altogether: what covers each is judged again.
        CheckGameMode();

        // [S-20080] A surface this pass closed no longer holds the start open.
        NoteSurfaces();

        // [S-20896] A display of another size, or with another work area, shows its view scaled to it: nothing is written.
        // [S-5562] A display gone or back, a work area changed: the desktop's items follow;
        // [S-854] on settled metrics only (a new surface settles when its root has loaded).
        SettleSurfaces();

        if (!plan.IsEmpty || assigned > 0 || rekeyed)
        {
            Log.Info(Scope, $"display pass: {_windows.Count} surface(s) on {monitors.Count} display(s) " +
                $"(+{plan.Create.Count} -{plan.Close.Count} ~{plan.Update.Count})");

            // The settings tree lists the displays, and a display may now show another view.
            StateChanged?.Invoke(StateChange.All);
        }
    }

    /// <summary>
    /// [S-24845] A surface whose window kept the scale of before a change (issue 220) is closed, as one that lost its window is, and
    /// this pass makes it anew. A window seen at a wrong scale for the first time has one more pass, queued behind
    /// everything Windows sent it meanwhile.
    /// </summary>
    private void RetireWrongScales(Dictionary<string, MonitorTarget> byId)
    {
        foreach (var window in _windows.ToList())
        {
            if (!byId.TryGetValue(window.Monitor.Id, out var monitor))
            {
                continue;
            }

            var (display, stands) = (monitor.Dpi, window.Dpi);
            switch (_scales.Judge(monitor.Id, display, stands))
            {
                case ScaleStep.LookAgain:
                    Log.Info(Scope, $"{monitor.GdiName} is at {display} DPI, its surface at {stands}; looking again");
                    RequestDisplayPass();
                    break;

                case ScaleStep.MakeAnew:
                    Log.Warn(Scope, $"{monitor.GdiName} is at {display} DPI and its surface stayed at {stands}; making it anew");
                    Retire(window);
                    break;

                case ScaleStep.GiveUp:
                    Log.Warn(Scope, $"{monitor.GdiName} is at {display} DPI and its new surface at {stands} too; leaving it");
                    break;
            }
        }
    }

    /// <summary>[S-24766] One surface's part of a pass: its failure is logged and the other displays go on.</summary>
    private static void Guarded(DesktopWindow window, string what, Action act)
    {
        try
        {
            act();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the surface for {window.Monitor.GdiName} could not {what}", ex);
        }
    }

    /// <summary>[S-24766] A surface closed and no longer one of the host's, whatever its closing threw.</summary>
    private void Retire(DesktopWindow window)
    {
        Guarded(window, "close cleanly", window.CloseSurface);
        _windows.Remove(window);
    }

    /// <summary>
    /// [S-843] A display that ran under its ordinal and now reports its device path keeps its view,
    /// on/off switch, scale and view bar, and its surface: both are re-keyed to the path in this pass,
    /// before the plan is made. Otherwise the plan would see a new display, close the old surface
    /// (restarting its widgets) and show the default view on the new one.
    /// </summary>
    /// <returns>Whether any display was re-keyed, so Settings must re-read its display list.</returns>
    private bool AdoptResolvedIds(List<MonitorTarget> monitors, Dictionary<string, MonitorTarget> byId)
    {
        var rekeys = DisplayPlan.Rekeys([.. monitors.Select(m => (m.GdiName, m.Info))]);
        var live = _windows.ConvertAll(w => w.Monitor.Id);
        var moved = DisplayPlan.AdoptResolvedIds(State, rekeys, live);
        var taken = DisplayPlan.AdoptOtherConnector(State, [.. monitors.Select(m => m.Info)]);
        var rekeyed = moved || taken;
        if (rekeyed)
        {
            Log.Info(Scope, moved
                ? "moved display settings from their ordinal keys to the device paths the displays now report"
                : "a monitor on another connector took the settings of its model ([S-24763])");
            _writer.SaveSoon();

            // The system's doing, not the user's: not something Ctrl+Z should take away ([S-887]).
            AdoptLayout();
        }

        foreach (var (from, to) in DisplayPlan.SurfaceRekeys(live, rekeys))
        {
            if (_windows.Find(w => w.Monitor.Id == from) is { } window && byId.TryGetValue(to, out var monitor))
            {
                Log.Info(Scope, $"{monitor.GdiName} reported its device path; its surface is now '{to}'");
                Guarded(window, "take its display's path", () => window.UpdateMonitor(monitor));
                rekeyed = true;
            }
        }

        return rekeyed;
    }

    /// <summary>
    /// [S-845] Switch Themia on or off for one display. Refused (false) when it would leave no
    /// display on: nothing would be left to reach edit mode or Settings from.
    /// </summary>
    public bool SetDisplayEnabled(string id, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (!enabled && !DisplayPlan.CanDisable([.. _displays.Select(d => d.Info)], State.DisabledMonitors, id))
        {
            Log.Warn(Scope, "refused to switch off the last display Themia is shown on");
            return false;
        }

        Mutate(state =>
        {
            state.DisabledMonitors.RemoveAll(d => d == id);
            if (!enabled)
            {
                state.DisabledMonitors.Add(id);
            }
        });

        ReconcileDisplays();
        return true;
    }

    /// <summary>
    /// [S-850] Set one display's widget scale. 1 is stored as no entry, so only the displays the user
    /// changed are saved.
    /// </summary>
    public void SetDisplayScale(string id, double scale)
    {
        ArgumentNullException.ThrowIfNull(id);

        var clamped = DesignNumbers.DisplayScale.Clamp(scale);

        Mutate(state =>
        {
            if (Math.Abs(clamped - 1.0) < 0.001)
            {
                state.MonitorScales.Remove(id);
            }
            else
            {
                state.MonitorScales[id] = clamped;
            }
        });
    }

    /// <summary>The displays that may hold a view assignment ([S-843]), for mutations that re-run [S-1705].</summary>
    private List<string> DisplayViewKeys()
        => DisplayPlan.ViewKeys(
            DisplayPlan.Enabled([.. _displays.Select(d => d.Info)], State.DisabledMonitors),
            State.MonitorViews);

    /// <summary>
    /// [S-78]/[S-1591] While widgets are dragged, show where they would land if released now.
    /// <para>
    /// The dragged cards cannot follow the pointer onto another display — their rects are clamped to
    /// their own screen ([S-09]) — so without this the selection sticks to the edge of the first
    /// screen while the pointer is already on the second, and the drop is a surprise. The ghost
    /// appears on the display that would receive them, and only when it really would ([S-76]).
    /// </para>
    /// </summary>
    /// <param name="payload">A move of the dragged widgets, anchored on the one the pointer holds.</param>
    /// <returns>True when the drop would hand the widgets to another display.</returns>
    public bool PreviewHandOff(DesktopWindow source, PlacementPayload payload)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(payload);

        var target = HandOffTarget(source, out var cursor);
        var refused = target is null ? null : HandOffTakenBack(target, target.ToContent(cursor.X, cursor.Y), payload);
        HandOffRefused = refused is not null;

        foreach (var window in _windows)
        {
            window.ShowHandOffRefused(ReferenceEquals(window, target) ? refused : null, cursor);
            if (ReferenceEquals(window, target) && refused is null)
            {
                window.AimAt(cursor, payload, dragged: true);
            }
            else
            {
                window.HideGhost();
            }
        }

        return target is not null;
    }

    /// <summary>
    /// [S-76]/[S-77] The display a drag released now would hand its widgets to: the one under the
    /// pointer, when it is not the source and shows a different view ([S-25040] or the source, where it shows another view
    /// than the drag began on). Null otherwise.
    /// </summary>
    public DesktopWindow? HandOffTarget(DesktopWindow source, out Win32.Point cursor)
    {
        ArgumentNullException.ThrowIfNull(source);

        // [S-25040] What is held left its view: whatever is shown under the pointer takes it, over no display the one it is held on.
        if (source.HoldsFromAway)
        {
            cursor = source.HeldAt;
            return SurfaceAt(cursor.X, cursor.Y) ?? source;
        }

        if (Win32.GetCursorPos(out cursor)
            && SurfaceAt(cursor.X, cursor.Y) is { } under
            && WidgetTransfer.ShouldHandOff(ReferenceEquals(under, source), source.CurrentViewId, under.CurrentViewId))
        {
            return under;
        }

        return null;
    }

    /// <summary>Take down every drag ghost. Called when a drag ends, however it ends.</summary>
    public void EndHandOffPreview()
    {
        HandOffRefused = false;
        foreach (var window in _windows)
        {
            window.ShowHandOffRefused(null, default);
            window.HideGhost();
        }
    }
}
