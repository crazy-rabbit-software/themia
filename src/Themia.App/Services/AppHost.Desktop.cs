using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Core.Localization;

namespace Themia.App.Services;

/// <summary>
/// [S-5500]..[S-5506] The desktop layer: Explorer's icons held hidden while Themia runs, across Explorer
/// restarts, and given back on quit; Themia's items read and watched; [S-5520] the
/// reconcile of the views' item widgets against the desktop as the shell lists it.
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
        StartDesk();
        StartFenceSorting();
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
        StopFenceSorting();
        StopDesk();
        Files.HostDesktopItems.Instance.Stop();
        DesktopIcons.Release();
    }

    /// <summary>[S-24430] An icon's box in DIPs at the icon size and layout of its view: what the desktop's Core rules size icons by.</summary>
    private static SizeDip DeskCellOf(ViewState view) => view.IconLook.Cell;

    /// <summary>[S-11875] A free icon's box of <paramref name="view"/> on a display: whole grid cells (<see cref="DesktopGrid.IconSize"/>).</summary>
    private static (double W, double H) DeskIconSize(ViewState view, ScreenMetrics screen) => DesktopGrid.IconSize(DeskCellOf(view), screen);

    /// <summary>
    /// [S-24431] Inside the change that gave a view another icon size or layout, whoever made it (View ›, its card on the Views
    /// page, Ctrl + wheel): its icons re-laid at their new box (<see cref="DesktopViews.FollowLook"/>), on a display's metrics or, shown
    /// on none, on the screen the view was made on.
    /// </summary>
    private void FollowIconLooks()
    {
        foreach (var view in State.Views)
        {
            // [S-25104] The cells of an icon grid are the view's own, laid on its design whatever display shows it.
            if (DesktopViews.FollowsGrid(view)
                ? _scaled.OnDesign(State, view, () => DesktopViews.FollowLook(view, ArrangementMetricsOf(view.Design)))
                : DesktopViews.FollowLook(view, ArrangementMetricsOf(view.Arrangement)))
            {
                Log.Info(Scope, $"view '{view.Name}': desktop icons are {view.IconSize}, {view.IconLayout} now, {(view.AlignIcons ? $"in a grid ({view.IconSpacing})" : "no icon grid")}");
            }
        }
    }

    /// <summary>
    /// [S-25103] In every change, once all else of it is laid: the free icons of a view with its icon grid on in cells of their own, one the
    /// change put somewhere in the cell under it or the nearest free one.
    /// </summary>
    private void KeepIconCells()
    {
        foreach (var view in State.Views.Where(v => v.AlignIcons))
        {
            var on = ArrangementMetricsOf(view.Arrangement);
            if (on.Writable)
            {
                var layout = view.Arrangement;
                _ = DesktopIconGrid.Keep(layout, on.Screen, w => _scaled.Edited(layout, w)); // ignore: a drop beside its cell is the usual case
            }
        }
    }

    /// <summary>[S-25109] The cells the icons among <paramref name="held"/> would land in on <paramref name="surface"/>, let go there now (<see cref="DesktopIconGrid.Landing"/>); none with the icon grid off.</summary>
    internal static IReadOnlyDictionary<string, FracRect> IconLanding(DesktopWindow surface, IReadOnlyDictionary<string, FracRect> held, IReadOnlySet<string>? fenced = null, IReadOnlyCollection<string>? joining = null)
        => DesktopIconGrid.Landing(surface.Layout, surface.Metrics, held, fenced, joining);

    /// <summary>[S-25100] The icon grid of the view <paramref name="viewId"/> on or off, one undo step with what it moves; its first column where the language begins.</summary>
    public void SetIconGrid(string viewId, bool on)
    {
        if (State.FindView(viewId) is { } now && now.AlignIcons != on)
        {
            Mutate(s => DesktopIconGrid.Switch(s.FindView(viewId)!, on, TextDirection.IsRightToLeft(Strings.Current)));
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-25101] Another space between the icons of the view <paramref name="viewId"/>, one undo step.</summary>
    public void SetIconSpacing(string viewId, IconSpacing spacing)
    {
        if (Enum.IsDefined(spacing) && State.FindView(viewId) is { } now && now.IconSpacing != spacing)
        {
            Mutate(s => s.FindView(viewId)!.IconSpacing = spacing);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-24430] Another icon size for the desktop icons of the view <paramref name="viewId"/>, one undo step.</summary>
    public void SetDesktopIconSize(string viewId, DesktopIconSize size)
    {
        if (Enum.IsDefined(size) && State.FindView(viewId) is { } now && now.IconSize != size)
        {
            Mutate(s => s.FindView(viewId)!.IconSize = size);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-24430] Another icon layout for the desktop icons of the view <paramref name="viewId"/>, one undo step.</summary>
    public void SetDesktopIconLayout(string viewId, DesktopIconLayout layout)
    {
        if (Enum.IsDefined(layout) && State.FindView(viewId) is { } now && now.IconLayout != layout)
        {
            Mutate(s => s.FindView(viewId)!.IconLayout = layout);
            SettingsOutdated?.Invoke();
        }
    }

    /// <summary>[S-5593] Ctrl + mouse wheel on the desktop: the icons of the view in sight there one size up or down, as Explorer's.</summary>
    public void StepDesktopIconSize(string viewId, int notches)
    {
        if (State.FindView(viewId) is { } view)
        {
            SetDesktopIconSize(viewId, DesktopCell.Step(view.IconSize, notches));
        }
    }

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

        // [S-24957] A layout of before an icon had one view, before anything new lands on it.
        BringIconsHome();

        // [S-5597] Items an undo is putting back stay where they stood till they are listed; a delete's items seen gone are its undo step.
        var plan = DesktopReconcile.Plan(State, listing, renames, DeskUndo.Restoring(listing), _returns);
        if (plan.Changes(State))
        {
            // [S-5591] Where the arrivals land, worked out once: [S-13102] the command that brought them may be a step of the undo log.
            var spots = LandingSpots(plan.Arrivals);
            var deleted = DeskUndo.DeletedBy(plan);
            var files = deleted is null ? DeskUndo.FileStepOf(plan, spots) : null;
            IUndoEffect? effect = deleted is not null ? deleted : files;
            UndoAction? step = deleted is not null ? UndoAction.DeleteDesktopItems : files is not null ? UndoAction.DesktopFiles : null;
            _returns.Note(State, plan, deleted?.Items.Select(i => i.Key).ToHashSet(DesktopItemKeys.Comparer));
            Mutate(state => ReconcileDesktop(state, plan, spots, drops: true), undo: step, effect: effect);
            _returns.Done(plan);
        }

        CollectByFacts(listing);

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

        SettleDesktopDisplays();
    }

    /// <summary>
    /// [S-24954] Inside a change, once it is made: every item of the desktop is on a view. One whose view was deleted goes to the
    /// view that took its place, in the same step (<see cref="DesktopHomes.Of(AppState, string, IReadOnlyList{string})"/>). Nothing
    /// before the first read, or on a display whose metrics have not settled ([S-854]: the read that waits puts them).
    /// </summary>
    private void FillViews()
    {
        if (ItemKind is not null && HostDesktopItems.Instance.HasListing && SurfaceMetrics.AllSettled(SurfacesNow())
            && DesktopReconcile.Fill(State, HostDesktopItems.Instance.Items) is { } plan)
        {
            Log.Info(Scope, $"{plan.Missing.Count} desktop item(s) no view had put on one");
            ReconcileDesktop(State, plan, []);
        }
    }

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
    /// [S-5520] [S-5521] [S-24950] [S-24952] Apply a plan: a new item, and one no view has, lands on one view: where it was dropped, where it
    /// was before, in the fence that takes it, else at the next free cell of the view open on the main display.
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
        DesktopReconcile.Apply(
            state, plan, screen, DeskCellOf,
            (item, rect) => NewItemWidget(kind.Id, item, rect),
            spots, MetricsOf,
            ArrivalView(state).Id,
            key => _homes?.Of(state, key, DeskDisplays),
            _returns);

        // [S-5552] New ›'s arrival, if it landed, is renamed once this change is applied.
        for (var i = 0; i < spots.Count && i < plan.Arrivals.Count; i++)
        {
            // [S-23207] On the view the command was given on.
            if (spots[i] is { Renames: true } spot
                && state.FindView(spot.ViewId)?.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, plan.Arrivals[i].Key)) is { } landed)
            {
                _renameArrival = (plan.Arrivals[i].Key, landed.Id);
            }
        }
    }

    /// <summary>
    /// [S-5562] The icons of the views shown that may not stand where they do (outside the area their view was made on, on another
    /// icon) moved to a free place. Not an undo step: the desktop changed, not the arrangement. Runs after every display pass and
    /// every read of the desktop.
    /// </summary>
    private void SettleDesktopDisplays()
    {
        if (ItemKind is null || !HostDesktopItems.Instance.HasListing)
        {
            return;
        }

        // [S-854] Only on every surface's real metrics: the grid of one not settled is not the real one. The settle runs this again then.
        var surfaces = SurfacesNow();
        if (!SurfaceMetrics.AllSettled(surfaces))
        {
            return;
        }

        var shown = surfaces.Where(s => State.FindView(s.ViewId) is not null)
            .Select(s => new DesktopShownView(ShownArrangement(State.FindView(s.ViewId)!, s), s.Screen)).ToList();
        if (DesktopDisplays.Settle(State, shown, DeskCellOf) is { Count: > 0 } moves)
        {
            Log.Info(Scope, $"{moves.Count} desktop icon(s) laid on a free cell");
            Mutate(_ =>
            {
                foreach (var (widget, rect) in moves)
                {
                    widget.Rect = rect;
                }
            }, undo: null);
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
            foreach (var (widget, rect) in DesktopGrid.Packs(state, SurfacesNow()))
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
    /// [S-23460] A new icon of what Add icon offers: a thing's, or a shortcut that asks what it opens.
    /// <paramref name="key"/>: the page's own drawing of it, which is known by the offer's key; null: an icon to be placed.
    /// </summary>
    internal static WidgetInstance NewIconWidget(WidgetId kind, Themia.Core.Desktop.IconOffer icon, FracRect rect, string? key = null)
    {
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

    /// <summary>
    /// [S-13705] Place icons of Add icon like any widget, from where they land: one, or several as one block
    /// (<see cref="IconBlocks.Block"/>, a drag from the icon gallery). Returns what is being placed; null when nothing is.
    /// </summary>
    public PlacementPayload? BeginPlacement(IReadOnlyList<Themia.Core.Desktop.IconOffer> items, ViewState view, ScreenMetrics screen, IconGrip grip)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(view);
        if (ItemKind is not { } kind || !screen.IsUsable || items.Count == 0)
        {
            return null;
        }

        var block = IconBlocks.Block(items.Count, DeskIconSize(view, screen));
        var widgets = items.Select((item, i) => NewIconWidget(kind.Id, item, block[i])).ToList();
        // [S-19340] Laid on the grid of the display placing them: carried onto another view's as any copy.
        var holder = ViewState.Create(string.Empty, GridGeometry.GridDims(screen));
        holder.AddRange(widgets);

        // [S-24430] Drawn as the icons of the view they are taken to.
        holder.IconLook = view.IconLook;
        _ = DesktopFences.Dress(holder); // ignore: a new icon always takes the look

        // [S-13710] Named by the icons' own names: the hint says what is placed.
        if (PlacementPayload.ForIcons(holder.Design, [.. items.Select(i => i.Name)], grip.In(block, [.. items.Select(i => i.Key)])) is { } payload)
        {
            BeginPlacement(payload);
            return Placing is null ? null : payload;
        }

        return null;
    }
}
