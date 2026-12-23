using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-5500]..[S-5506] The desktop layer: Explorer's icons held hidden while Themia runs, across Explorer
/// restarts, and given back on quit; Themia's items read and watched; [S-5520] the
/// reconcile of every view's item widgets against the desktop as the shell lists it.
/// </summary>
internal sealed partial class AppHost
{

    /// <summary>
    /// [S-5503] At start, before any surface: Explorer's icon list held hidden (no flash of icons
    /// first), and the desktop's items read when they show.
    /// </summary>
    private void StartDesktop()
    {
        _command.ShellRestarted += OnDesktopShellRestarted;
        _command.DesktopChanged += Files.HostDesktopItems.Instance.OnNotification;
        HostDesktopItems.Instance.Listed += OnDesktopListed;
        _deskLookSettled = DeskLookOf(State);
        StartDesk();
        DesktopIcons.Hold();

        // [S-5506] [S-5511] The desktop's namespace read and watched (the read reconciles as a first read
        // does); the icons always show. Explorer's own list stays hidden ([S-5503]).
        Files.HostDesktopItems.Instance.Start(_command.Handle, _dispatcher);
    }

    /// <summary>[S-5503] Explorer restarted: its new icon list is found, hooked and hidden (the re-hide cap starts over).</summary>
    private void OnDesktopShellRestarted() => DesktopIcons.Hold();

    /// <summary>[S-5504] Quit: the hook goes and Explorer's icons come back as Windows has them.</summary>
    private void StopDesktop()
    {
        _command.ShellRestarted -= OnDesktopShellRestarted;
        _command.DesktopChanged -= Files.HostDesktopItems.Instance.OnNotification;
        HostDesktopItems.Instance.Listed -= OnDesktopListed;
        StopDesk();
        Files.HostDesktopItems.Instance.Stop();
        DesktopIcons.Release();
    }

    /// <summary>[S-5593] [S-13970] The desktop's icon size and layout as the icons were last settled for them.</summary>
    private (DesktopIconSize Size, DesktopIconLayout Layout) _deskLookSettled;

    /// <summary>[S-5593] [S-13970] The desktop's icon size and layout as <paramref name="state"/> has them.</summary>
    private static (DesktopIconSize Size, DesktopIconLayout Layout) DeskLookOf(AppState state)
        => (state.Preferences.DesktopIconSize, state.Preferences.DesktopIconLayout);

    /// <summary>[S-11875] [S-13971] An icon's box in DIPs at the icon size and layout in force: what the desktop's Core rules size icons by.</summary>
    private static SizeDip DeskCellDip => DesktopCell.Grid(DesktopCell.Current, DesktopCell.CurrentLayout);

    /// <summary>[S-11875] An icon's box on a display: whole grid cells (<see cref="DesktopGrid.IconSize"/>).</summary>
    private (double W, double H) DeskIconSize(ScreenMetrics screen) => DesktopGrid.IconSize(DeskCellDip, screen);

    /// <summary>
    /// [S-5593] [S-13972] The desktop's icon size and layout as the state has them, put in force
    /// (<see cref="DesktopCell.Apply(DesktopIconSize)"/>, <see cref="DesktopCell.Apply(DesktopIconLayout)"/>) inside the
    /// mutation that changed them, whoever made it (View ›, the General page, Ctrl + wheel, an import): every icon of a
    /// shown view keeps its place in the arrangement, which grows or shrinks with the icon's box
    /// (<see cref="DesktopGrid.Rebox"/>: no two overlap, [S-11887]), at its new box in whole grid cells ([S-11875]); a
    /// fence and its icons keep their own item size and style ([S-19950]). A view no display shows keeps
    /// its rects; its icons are painted at the new box when it is shown. Returns whether either changed.
    /// </summary>
    private bool ApplyDesktopIconLook()
    {
        var (size, layout) = DeskLookOf(State);
        var from = DeskCellDip;
        if (!(DesktopCell.Apply(size) | DesktopCell.Apply(layout)))
        {
            return false;
        }

        var to = DeskCellDip;
        foreach (var saved in State.Views.SelectMany(v => v.Layouts))
        {
            // [S-854] A layout on a display whose metrics are provisional rescales nothing. [S-19602] Every saved layout, each
            // on its own metrics (a preview is made again from them at the new box).
            if (ArrangementMetricsOf(saved) is not { Writable: true } metrics)
            {
                continue;
            }

            // [S-11887] The view's icons as one arrangement: no two overlap, none lands on a widget. [S-13042] A fence's
            // icons keep its own box ([S-19950]): the free ones rescale.
            DesktopGrid.Rebox(saved, from, to, metrics.Screen);
        }

        Log.Info(Scope, $"desktop icons are {size}, {layout} now");
        return true;
    }

    /// <summary>
    /// [S-5593] [S-13972] The desktop's icon size or layout changed (the state says so, whoever changed it): the displays'
    /// rules run again for the new box.
    /// </summary>
    private void SettleDesktopViewSettings()
    {
        if (_deskLookSettled == DeskLookOf(State))
        {
            return;
        }

        _deskLookSettled = DeskLookOf(State);
        SettleDesktopDisplays();
        RepaintDesk();
    }

    /// <summary>[S-5593] Another desktop icon size: one setting, stored and applied at once (the mutation puts it in force).</summary>
    public void SetDesktopIconSize(DesktopIconSize size)
    {
        if (State.Preferences.DesktopIconSize != size && Enum.IsDefined(size))
        {
            Mutate(s => s.Preferences.DesktopIconSize = size, undo: null);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-13970] Another desktop icon layout: one setting, stored and applied at once (the mutation puts it in force), as the size.</summary>
    public void SetDesktopIconLayout(DesktopIconLayout layout)
    {
        if (State.Preferences.DesktopIconLayout != layout && Enum.IsDefined(layout))
        {
            Mutate(s => s.Preferences.DesktopIconLayout = layout, undo: null);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>
    /// [S-12950] [S-12951] Lock widgets on or off: the desktop's menus' line flips the one setting (General › Desktop
    /// icons is its home, [S-3590]). Read at each press. [S-12953] Turning it on lets go of every card the desktop's
    /// selection holds: a locked card has no key there, so the layout the state's change runs (<see cref="OnDeskStateChanged"/>,
    /// whoever flips it, the General page too) drops it and repaints; its icons stay selected.
    /// </summary>
    public void SetLockWidgets(bool on)
    {
        if (State.Preferences.LockWidgets != on)
        {
            Mutate(s => s.Preferences.LockWidgets = on, relayout: false, undo: null);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-5593] Ctrl + mouse wheel on the desktop: one size up or down, as Explorer's.</summary>
    public void StepDesktopIconSize(int notches) => SetDesktopIconSize(DesktopCell.Step(State.Preferences.DesktopIconSize, notches));

    /// <summary>[S-5520] The item kind: the one widget whose config is an <see cref="IDesktopItemConfig"/>, or null in a build without it.</summary>
    private static WidgetDescriptor? ItemKind
        => ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IDesktopItemConfig).IsAssignableFrom(d.ConfigType));

    /// <summary>
    /// [S-854] A read of the desktop that came in before every surface's metrics settled: its renames,
    /// replayed with the listing then held once they have (<see cref="SettleSurfaces"/>). Null while none waits.
    /// </summary>
    private List<(string Old, string New)>? _listingWaits;

    /// <summary>[S-5520] A read came back: reconciled as one change that is not an undo step.</summary>
    private void OnDesktopListed(IReadOnlyList<DesktopItem> listing, IReadOnlyList<(string Old, string New)> renames)
    {
        if (ItemKind is null)
        {
            return;
        }

        // [S-854] New items land on cells of the real grid only: before the surfaces settle, the read waits.
        if (!SurfaceMetrics.AllSettled(SurfacesNow()))
        {
            (_listingWaits ??= []).AddRange(renames);
            return;
        }

        // [S-5597] Items an undo is putting back stay where they stood till they are listed; a delete's items seen gone are its undo step.
        var plan = DesktopReconcile.Plan(State, listing, renames, Restoring(listing));
        if (plan.Changes(State))
        {
            // [S-5591] Where the arrivals land, worked out once: [S-13102] the command that brought them may be a step of the undo log.
            var spots = LandingSpots(plan.Arrivals);
            var deleted = DeletedBy(plan);
            var files = deleted is null ? FileStepOf(plan, spots) : null;
            IUndoEffect? effect = deleted is not null ? deleted : files;
            UndoAction? step = deleted is not null ? UndoAction.DeleteDesktopItems : files is not null ? UndoAction.DesktopFiles : null;
            // [S-19604] A drop on a display showing a preview saves it in this change (one step with the drop's, where it is one).
            Mutate(state => ReconcileDesktop(state, plan, spots, drops: true), undo: step, effect: effect);
        }

        // [S-5552] What New › made is on the desktop now: its rename box opens, the item selected.
        if (_renameArrival is { } arrival)
        {
            _renameArrival = null;
            _desk.SelectWhenShown(arrival.Key);
            LayoutDesk();
            if (!BeginRename(arrival.Key, arrival.Widget))
            {
                Log.Info(Scope, "what New › made could not open its rename box");
            }
        }

        // [S-5560]..[S-5562] The listing may hold what an unplugged display's view needs a stand-in for.
        SettleDesktopDisplays();

        // [S-13706] What a view lacks may have changed with no change to the state (a file on a Chosen view's desktop).
        DesktopListed?.Invoke();
    }

    /// <summary>[S-13706] A read of the desktop was taken in (after its reconcile): the Unplaced icons page and its badge follow it.</summary>
    public event Action? DesktopListed;

    /// <summary>[S-5552] The arrival New › made, to open its rename box once the reconcile that placed it is applied.</summary>
    private (string Key, string Widget)? _renameArrival;

    /// <summary>
    /// [S-5520] After an undo or redo, which may bring back a widget whose item has gone, or an import or a
    /// reset, which brings its own known set ([S-498]): the held listing reconciled in place (the caller
    /// rebases and saves).
    /// </summary>
    private void ReconcileDesktopAfterStep()
    {
        if (ItemKind is null || !HostDesktopItems.Instance.HasListing)
        {
            return;
        }

        // [S-854] Before the surfaces settle the held listing is reconciled once they have.
        if (!SurfaceMetrics.AllSettled(SurfacesNow()))
        {
            _listingWaits ??= [];
            return;
        }

        var plan = DesktopReconcile.Plan(State, HostDesktopItems.Instance.Items, [], _restoring);
        if (plan.Changes(State))
        {
            ReconcileDesktop(State, plan, LandingSpots(plan.Arrivals));
        }
    }

    /// <summary>
    /// [S-5520] [S-5521] [S-5526] Apply a plan: new items land in every view that shows all desktop icons, at its next free cells.
    /// [S-19604] With <paramref name="drops"/> (a read of the desktop, not an undo's reconcile) an arrival dropped on a display
    /// showing a preview saves that preview and lands at the drop there (<see cref="DropLayout"/>).
    /// </summary>
    private void ReconcileDesktop(AppState state, DesktopPlan plan, IReadOnlyList<DesktopLandingSpot?> spots, bool drops = false)
    {
        if (ItemKind is not { } kind)
        {
            return;
        }

        var screen = DeskPrimaryScreen;

        // [S-5591] A drop's, a paste's or New ›'s arrivals land where they were expected (spots).
        var made = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        var unplaced = DesktopReconcile.Apply(
            state, plan, screen, (DeskCellDip.Width, DeskCellDip.Height),
            (item, rect) =>
            {
                var widget = NewItemWidget(kind.Id, item, rect);
                made[item.Key] = widget.Id;
                return widget;
            },
            spots, MetricsOf, drops ? DropLayout : null);

        // [S-5552] New ›'s arrival, if it landed, is renamed once this change is applied.
        for (var i = 0; i < spots.Count && i < plan.Arrivals.Count; i++)
        {
            if (spots[i] is { Renames: true } && made.TryGetValue(plan.Arrivals[i].Key, out var id))
            {
                _renameArrival = (plan.Arrivals[i].Key, id);
            }
        }
        if (unplaced.Count > 0)
        {
            Log.Info(Scope, $"{unplaced.Count} new desktop item(s) found no free cell; Add widget lists them");
        }
    }

    /// <summary>
    /// [S-19604] The layout a drop on <paramref name="grid"/> lands on where the display of that grid showing
    /// <paramref name="view"/> shows a preview: that preview, saved by this change (<see cref="EditArrangement"/>); null when no such
    /// display is there or it may not write.
    /// </summary>
    private Arrangement? DropLayout(ViewState view, GridSpace grid)
        => SurfacesNow().FirstOrDefault(s => string.Equals(s.ViewId, view.Id, StringComparison.Ordinal) && s.Grid == grid) is { } surface
            ? EditArrangement(view, surface)
            : null;

    /// <summary>
    /// [S-5560]..[S-5562] The item widgets against the displays as they are: stand-ins for the items of an
    /// unplugged display's view on the primary display, taken away when that view shows them again, and
    /// items the work area no longer holds moved inside it. Not an undo step: the displays changed, not
    /// the arrangement. Runs after every display pass and every read of the desktop.
    /// </summary>
    private void SettleDesktopDisplays()
    {
        if (ItemKind is not { } kind || !HostDesktopItems.Instance.HasListing)
        {
            return;
        }

        // [S-854] Only on every surface's real metrics: a surface not settled would leave its view
        // looking shown nowhere, and its grid is not the real one. The settle runs this again then.
        var alive = _windows.Where(w => w.IsAlive).OrderByDescending(w => w.Monitor.IsPrimary).ToList();
        var surfaces = alive.Select(w => w.Surface).ToList();
        if (!SurfaceMetrics.AllSettled(surfaces))
        {
            return;
        }

        var shown = surfaces.Where(s => State.FindView(s.ViewId) is not null)
            .Select(s => new DesktopShownView(ShownArrangement(State.FindView(s.ViewId)!, s), s.Screen)).ToList();

        // [S-19602] A stand-in joins a saved layout: the primary's where it shows one, else its view's first, on its metrics.
        DesktopShownView? primary = null;
        if (alive.FirstOrDefault(w => w.Monitor.IsPrimary) is { } main && State.FindView(main.CurrentViewId) is { } mainView)
        {
            var layout = ShownArrangement(mainView, main.Surface);
            primary = mainView.Layouts.Contains(layout) ? new DesktopShownView(layout, main.Metrics) : new DesktopShownView(mainView.FirstLayout, ArrangementMetricsOf(mainView.FirstLayout).Screen);
        }

        var plan = DesktopDisplays.Plan(State, [.. _displays.Select(d => d.Id)], shown, primary, HostDesktopItems.Instance.Items, (DeskCellDip.Width, DeskCellDip.Height));
        if (plan.Changes(State))
        {
            Log.Info(Scope, $"desktop items on the displays: +{plan.Adds.Count} stand-in(s), -{plan.Removes.Count}, {plan.Moves.Count} moved into the work area");
            Mutate(state => DesktopDisplays.Apply(state, plan, (DeskCellDip.Width, DeskCellDip.Height), (item, rect) => NewItemWidget(kind.Id, item, rect), ArrangementMetricsOf), undo: null);
        }

    }

    /// <summary>
    /// [S-5594] [S-11876] View › Auto arrange icons: once, now, every desktop icon of the views shown packed
    /// on the widget grid from the work area's top-left corner in reading order round the other widgets
    /// (<see cref="DesktopGrid.Pack"/>), one undo step. No setting: what is dropped later lands where it is
    /// dropped, on the grid.
    /// </summary>
    public void AutoArrangeDesktopIcons()
    {
        if (DesktopGrid.Packs(State, SurfacesNow(), DeskCellDip, ShownOn) is not { Count: > 0 } planned)
        {
            return;
        }

        Log.Info(Scope, $"{planned.Count} desktop icon(s) packed (Auto arrange icons)");
        Mutate(_ =>
        {
            var surfaces = SurfacesNow();
            var moves = DesktopGrid.Packs(State, surfaces, DeskCellDip, ShownOn);

            // [S-19604] A layout the arrange moves icons on is saved where it is a preview (the same object: the moves stand).
            foreach (var surface in surfaces)
            {
                if (ShownOn(surface) is { } shown && moves.Exists(m => shown.Widgets.Contains(m.Widget)) && EditArrangement(shown.View, surface) is null)
                {
                    moves.RemoveAll(m => shown.Widgets.Contains(m.Widget));
                }
            }

            MoveDesktopIcons(moves);
        }, undo: UndoAction.Move);
    }

    /// <summary>[S-19602] The layout <paramref name="surface"/> shows of its view (a preview included), or null for no view.</summary>
    private Arrangement? ShownOn(SurfaceMetrics surface) => State.FindView(surface.ViewId) is { } view ? ShownArrangement(view, surface) : null;

    private static void MoveDesktopIcons(List<(WidgetInstance Widget, FracRect Rect)> moves)
    {
        foreach (var (widget, rect) in moves)
        {
            widget.Rect = rect;
        }
    }

    /// <summary>[S-5600] A new item widget: preset to its item (transparent and headerless by its kind's traits).</summary>
    internal static WidgetInstance NewItemWidget(WidgetId kind, DesktopItem item, FracRect rect)
    {
        var widget = WidgetInstance.Create(kind, rect);
        if (widget.Config is IDesktopItemConfig config)
        {
            config.Item = item.Key;
        }

        return widget;
    }

    /// <summary>
    /// [S-5523] [S-13700] What Add widget and the Unplaced icons page offer on <paramref name="viewId"/>: the listed items
    /// the view shows nowhere (<see cref="UnplacedItems.Of"/>).
    /// </summary>
    public IReadOnlyList<DesktopItem> UnplacedDesktopItems(string viewId)
        => State.FindView(viewId) is { } view
            ? UnplacedItems.Of(view, HostDesktopItems.Instance.Items)
            : [];

    /// <summary>
    /// [S-5523] [S-13705] Place the widgets of unplaced items like any widget, from where they land: one item (Add widget's
    /// tile), or several as one block (<see cref="UnplacedItems.Block"/>, a drag from the Unplaced icons page).
    /// </summary>
    public void BeginPlacement(IReadOnlyList<DesktopItem> items, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (ItemKind is not { } kind || !screen.IsUsable || items.Count == 0)
        {
            return;
        }

        var block = UnplacedItems.Block(items.Count, DeskIconSize(screen));
        var widgets = items.Select((item, i) => NewItemWidget(kind.Id, item, block[i])).ToList();
        // [S-19340] Laid on the layout of the view placing them: carried onto another view's as any copy.
        var holder = new ViewState { Id = "desktop-item", Name = string.Empty };
        holder.FirstLayout.Bind(GridGeometry.GridDims(screen));
        foreach (var widget in widgets)
        {
            // The holder's one layout, no display's: nothing to spread to.
            holder.Add(widget, holder.FirstLayout, ArrangementScreens.Unshown);
        }

        // [S-13710] Named by the icons' own names: the hint says what is placed.
        if (PlacementPayload.ForIcons(holder.Layouts.Single(), [.. items.Select(i => i.Name)]) is { } payload)
        {
            BeginPlacement(payload);
        }
    }
}
