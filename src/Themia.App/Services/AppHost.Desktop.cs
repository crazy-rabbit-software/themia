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
        foreach (var saved in State.Views.Select(v => v.Arrangement))
        {
            // [S-854] One on a display whose metrics are provisional rescales nothing. Each view as the change works on it, on
            // its own metrics.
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
        var plan = DesktopReconcile.Plan(State, listing, renames, DeskUndo.Restoring(listing));
        if (plan.Changes(State))
        {
            // [S-5591] Where the arrivals land, worked out once: [S-13102] the command that brought them may be a step of the undo log.
            var spots = LandingSpots(plan.Arrivals);
            var deleted = DeskUndo.DeletedBy(plan);
            var files = deleted is null ? DeskUndo.FileStepOf(plan, spots) : null;
            IUndoEffect? effect = deleted is not null ? deleted : files;
            UndoAction? step = deleted is not null ? UndoAction.DeleteDesktopItems : files is not null ? UndoAction.DesktopFiles : null;
            Mutate(state => ReconcileDesktop(state, plan, spots, drops: true), undo: step, effect: effect);
        }

        // [S-5552] What New › made is on the desktop now: its rename box opens, the item selected.
        if (_renameArrival is { } arrival)
        {
            _renameArrival = null;
            _desk.SelectWhenShown(arrival.Key);
            LayoutDesk();
            if (!Renaming.Begin(arrival.Key, arrival.Widget))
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

        var plan = DesktopReconcile.Plan(State, HostDesktopItems.Instance.Items, [], DeskUndo.Waiting);
        if (plan.Changes(State))
        {
            ReconcileDesktop(State, plan, LandingSpots(plan.Arrivals));
        }
    }

    /// <summary>
    /// [S-5520] [S-5521] [S-5526] Apply a plan: new items land in every view that shows all desktop icons, at its next free cells.
    /// With <paramref name="drops"/> (a read of the desktop, not an undo's reconcile) the views are worked on as the
    /// displays dropped on show them ([S-20895]), so an arrival lands at the drop.
    /// </summary>
    private void ReconcileDesktop(AppState state, DesktopPlan plan, IReadOnlyList<DesktopLandingSpot?> spots, bool drops = false)
    {
        if (ItemKind is not { } kind)
        {
            return;
        }

        var screen = DeskPrimaryScreen;
        if (drops)
        {
            foreach (var spot in spots.OfType<DesktopLandingSpot>())
            {
                if (state.FindView(spot.ViewId) is { } view && SurfacesNow().FirstOrDefault(s => string.Equals(s.ViewId, view.Id, StringComparison.Ordinal) && s.Grid == spot.Grid) is { } surface)
                {
                    _ = EditArrangement(view, surface); // ignore: where it may not be written the arrival takes the first free spot
                }
            }
        }

        // [S-5591] A drop's, a paste's or New ›'s arrivals land where they were expected (spots).
        var unplaced = DesktopReconcile.Apply(
            state, plan, screen, (DeskCellDip.Width, DeskCellDip.Height),
            (item, rect) => NewItemWidget(kind.Id, item, rect),
            spots, MetricsOf);

        // [S-5552] New ›'s arrival, if it landed, is renamed once this change is applied.
        for (var i = 0; i < spots.Count && i < plan.Arrivals.Count; i++)
        {
            // [S-23207] Every view that shows all icons got one of its own: the one renamed is the view's the command was given on.
            if (spots[i] is { Renames: true } spot
                && state.FindView(spot.ViewId)?.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, plan.Arrivals[i].Key)) is { } landed)
            {
                _renameArrival = (plan.Arrivals[i].Key, landed.Id);
            }
        }
        if (unplaced.Count > 0)
        {
            Log.Info(Scope, $"{unplaced.Count} new desktop item(s) found no free cell; Add widget lists them");
        }
    }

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

        // A stand-in joins the primary's view as a change works on it.
        DesktopShownView? primary = null;
        // [S-24324] With the primary display switched off for Themia, the first of the others takes its place.
        var primaryOff = _displays.Any(d => d.Info.IsPrimary && State.DisabledMonitors.Contains(d.Id));
        if (alive.FirstOrDefault(w => w.Monitor.IsPrimary || primaryOff) is { } main && State.FindView(main.CurrentViewId) is { } mainView)
        {
            var (on, screen) = WorkedOn(mainView);
            primary = new DesktopShownView(on, screen);
        }

        var plan = DesktopDisplays.Plan(State, [.. _displays.Select(d => d.Id)], shown, primary, HostDesktopItems.Instance.Items, (DeskCellDip.Width, DeskCellDip.Height));
        if (plan.Changes(State))
        {
            Log.Info(Scope, $"desktop items on the displays: +{plan.Adds.Count} stand-in(s), -{plan.Removes.Count}, {plan.Moves.Count} laid on a free cell");
            Mutate(state => DesktopDisplays.Apply(state, plan, (DeskCellDip.Width, DeskCellDip.Height), (item, rect) => NewItemWidget(kind.Id, item, rect)), undo: null);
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
        var packed = 0;
        Mutate(state =>
        {
            foreach (var (widget, rect) in DesktopGrid.Packs(state, SurfacesNow(), DeskCellDip))
            {
                widget.Rect = rect;
                packed++;
            }
        }, undo: UndoAction.Move);
        Log.Info(Scope, $"{packed} desktop icon(s) packed (Auto arrange icons)");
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

    /// <summary>[S-23460] What desktop icons can stand for on this PC, as Add icon offers it and an icon being placed shows it.</summary>
    internal Devices.ThingFeeds Things
    {
        get => _things ?? Devices.ThingFeeds.Host;
#if DEBUG
        set => _things = value;
#endif
    }

#pragma warning disable CS0649 // set by a render's or a check's stand-in desktop alone (Debug)
    private Devices.ThingFeeds? _things;
#pragma warning restore CS0649

    /// <summary>
    /// [S-23460] A new icon of what Add icon offers: a desktop item's, a thing's, or a shortcut that asks what it opens.
    /// <paramref name="key"/>: the page's own drawing of it, which is known by the offer's key; null: an icon to be placed.
    /// </summary>
    internal static WidgetInstance NewIconWidget(WidgetId kind, Themia.Core.Desktop.IconOffer icon, FracRect rect, string? key = null)
    {
        if (icon.Item is { } item)
        {
            return NewItemWidget(kind, item, rect);
        }

        var widget = WidgetInstance.Create(kind, rect);
        if (widget.Config is IDesktopItemConfig config)
        {
            config.Thing = icon.Thing?.Clone();
            if (DesktopItemKeys.IsOwn(key))
            {
                config.ItemId = key![DesktopItemKeys.OwnPrefix.Length..];
            }
        }

        return widget;
    }

    /// <summary>[S-5523] [S-13700] What the icon gallery offers of the desktop's icons on <paramref name="viewId"/>: the listed items the view shows nowhere (<see cref="UnplacedItems.Of"/>).</summary>
    public IReadOnlyList<DesktopItem> UnplacedDesktopItems(string viewId)
        => State.FindView(viewId) is { } view
            ? UnplacedItems.Of(view, HostDesktopItems.Instance.Items)
            : [];

    /// <summary>
    /// [S-13705] Place icons of Add icon like any widget, from where they land: one, or several as one block
    /// (<see cref="UnplacedItems.Block"/>, a drag from the icon gallery). Returns what is being placed; null when nothing is.
    /// </summary>
    public PlacementPayload? BeginPlacement(IReadOnlyList<Themia.Core.Desktop.IconOffer> items, ScreenMetrics screen, IconGrip grip)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (ItemKind is not { } kind || !screen.IsUsable || items.Count == 0)
        {
            return null;
        }

        var block = UnplacedItems.Block(items.Count, DeskIconSize(screen));
        var widgets = items.Select((item, i) => NewIconWidget(kind.Id, item, block[i])).ToList();
        // [S-19340] Laid on the grid of the display placing them: carried onto another view's as any copy.
        var holder = ViewState.Create(string.Empty, GridGeometry.GridDims(screen));
        holder.AddRange(widgets);

        // [S-13710] Named by the icons' own names: the hint says what is placed.
        if (PlacementPayload.ForIcons(holder.Design, [.. items.Select(i => i.Name)], grip.In(block, [.. items.Select(i => i.Key)])) is { } payload)
        {
            BeginPlacement(payload);
            return Placing is null ? null : payload;
        }

        return null;
    }
}
