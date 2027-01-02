using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Windows.Foundation;
using Windows.Graphics;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.App.Shell;

/// <summary>
/// Layout: which view this display shows, positioning the cards in it, the hit region (the work area) and the snap
/// grid overlay.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-3500] The edit bar's and the placement line's gap under the top of the work area: 8 DIPs, as Karpo's edit bar.</summary>
    private const double ChromeTopMargin = Fluent.Space2;

    /// <summary>The rasterization scale the last layout ran at, to tell a DPI change from any other root change.</summary>
    private double _laidOutScale;

    private ViewState ViewForThisMonitor(AppState state) => state.ViewForMonitor(_monitor.Id);

    /// <summary>
    /// [S-20891] What this display shows of its view (<see cref="AppHost.ShownArrangement"/>): the view's arrangement, scaled to
    /// this display where it was made on another grid. The cards are its widgets, in its drawing order, at its boxes.
    /// </summary>
    internal Arrangement Layout => _host.ShownArrangement(ViewForThisMonitor(_host.State), Surface);

    /// <summary>
    /// [S-854] This surface's metrics are the real ones: its root loaded with the scale it renders at
    /// known, and no scale change waiting for the display pass that puts the window back over its
    /// monitor. Until then a layout is drawn at provisional metrics and nothing writes geometry by them.
    /// </summary>
    private bool _metricsSettled;

    /// <summary>[S-854] This surface as what writes geometry sees it (<see cref="SurfaceMetrics"/>).</summary>
    internal SurfaceMetrics Surface
        => new(CurrentViewId, Metrics, _host.State.MonitorScales.TryGetValue(_monitor.Id, out var own) ? own : 1.0, _metricsSettled && !_closed)
        {
            Primary = _monitor.IsPrimary,
        };

    /// <summary>
    /// [S-854] Settle when the real scale is known (the root loaded, its scale positive) and tell the host,
    /// which runs what waited for real metrics (unless <paramref name="tellHost"/> is false: the display
    /// pass, which settles them itself once every surface is through it). Idempotent: a surface already
    /// settled tells nobody.
    /// </summary>
    private void TrySettleMetrics(bool tellHost = true)
    {
        if (_metricsSettled || _closed || SurfaceMetrics.SettledScale(_root.IsLoaded, _root.XamlRoot?.RasterizationScale) is null)
        {
            return;
        }

        _metricsSettled = true;
        Log.Debug(Scope, $"metrics settled {_monitor.GdiName}: {Metrics.Width:0}x{Metrics.Height:0} scale={RasterScale:0.00}");
        if (tellHost)
        {
            _host.SettleSurfaces();
        }
    }

    /// <summary>
    /// Once the content is live the XamlRoot exists, so the real scale is finally knowable. Lay out
    /// again here and on every subsequent scale change.
    /// </summary>
    private void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        if (_root.XamlRoot is { } xamlRoot)
        {
            _laidOutScale = xamlRoot.RasterizationScale;
            xamlRoot.Changed += (_, _) =>
            {
                // [S-849] A display-scale change has also resized this window to a rect Windows
                // scaled from the old one. The display pass puts it back over the monitor.
                var scale = _root.XamlRoot?.RasterizationScale ?? _laidOutScale;
                if (scale != _laidOutScale)
                {
                    _laidOutScale = scale;

                    // [S-854] Provisional again until that pass has put the window back (DisplaysPassed).
                    _metricsSettled = false;
                    _host.RequestDisplayPass();
                }

                Relayout();
            };
        }

        Relayout();

        // [S-854] After the first layout at the real metrics: the host's waiting writers run on them.
        TrySettleMetrics();
    }

    /// <summary>[S-25156] The selection changed under a lasso: the bar is told when it is let go.</summary>
    private bool _barWaits;

    private void OnSelectionChanged()
    {
        // [S-25156] Under a lasso only the cards it took or let go draw themselves; the bar, its entry and its page are away ([S-24884]).
        var lasso = _host.DrawsLasso;
        foreach (var card in _cards)
        {
            if (!lasso || card.SelectionDrawn != IsSelected(card))
            {
                card.ApplySelection();
            }
        }

        if (lasso)
        {
            _barWaits = true;
            SyncFrame();
            return;
        }

        // [S-2343] A new selection: its entry on the bar, its flyout opened once.
        SyncProperties();
        ShowEditBar();

        // [S-2460] Several selected: the frame round them.
        SyncFrame();
    }

    /// <summary>[S-25156] The lasso was let go: the bar hears of what it selected, before it comes back.</summary>
    internal void LassoEnded()
    {
        if (_barWaits && !_closed)
        {
            SyncProperties();
            ShowEditBar();
        }

        _barWaits = false;
    }

    private void OnStateChanged(StateChange change)
    {
        if (change.Whole || change.Design || change.Preferences)
        {
            // [S-23865] Built in the look, the language and the formats of before.
            DropRestingGalleries();
        }

        ApplyTheme();
        SyncEditBar();
        Relayout(change);

        // A card built again (an undo, a paste of a copy) starts unfaded: the cut keeps its fade.
        FadeLeaving();
    }

    /// <summary>
    /// [S-24995] Painting began or ended: the bar says so, the cards' pointers show it. As it begins what hangs from the bar
    /// closes, so the widgets to click are in sight, and the keys come back to the surface, so Esc ends it.
    /// </summary>
    private void OnPaintingChanged()
    {
        if (_closed)
        {
            return;
        }

        if (_host.Painting)
        {
            CancelAddView();
            CloseFlyout(focusEntry: false);
            if (IsUnderCursor)
            {
                _root.Focus(FocusState.Programmatic);
            }
        }

        foreach (var card in _cards)
        {
            card.ApplyCursor(EditMode);
        }

        ShowEditBar();
    }

    private void OnEditModeChanged(bool editing)
    {
        if (editing)
        {
            BeginEntering();

            // [S-3593] The bar's buttons and its add menu are built as edit mode starts.
            if (!_editBar.Built)
            {
                _editBar.Fill(BarCommands());
            }

            SyncProperties();
            ShowEditBar();
        }
        else
        {
            // [S-24399] Add-view mode ends with it.
            CancelAddView();

            // [S-3521] Done, or edit mode left any other way, closes the edit bar's open menu;
            // [S-3593] and what the edit-mode menus drew goes with them, [S-23584] once the bar they hang from is gone.
            BeginLeaving();
            ReleaseEditMenus();
        }

        foreach (var card in _cards)
        {
            card.ApplyEditMode(editing);
        }

        // [S-25120] A widget hidden in use is drawn now, or no longer.
        CoverMarks();

        FadeLeaving();
        SyncFrame();

        // [S-802] Edit mode ends a keyboard lease: the keys are the edit shortcuts now.
        if (editing)
        {
            _host.KeyboardEndOn(this);
        }

        // Edit mode needs real focus for the keyboard shortcuts; normal mode goes back to being
        // part of the desktop.
        ApplyInteractivity();
        StandFade();

        // [S-907] The bar gains its grip in edit mode, or appears faded where the user hid it.
        // [S-23585] It glides clear of the edit bar, or fades with it.
        if (editing)
        {
            _editBar.Visibility = Visibility.Visible;
        }

        ViewBarFollows();
        PlaceFlyout();

        if (editing)
        {
            // [S-34f] Focus on an activatable surface activates it: never one a full-screen app covers.
            if (DesktopZOrder.MayTakeForeground(_hwnd, _monitor.Bounds))
            {
                _root.Focus(FocusState.Programmatic);
            }

            DrawGridOverlay();
        }

        // [S-23580] Everything is in place: it comes or goes from here.
        SyncChrome();
    }

    /// <summary>
    /// [S-874] Stack the cards in the layout's paint order: its widget list, which "bring to
    /// front" and "send to back" rearrange ([S-13042]: a fence's icons right over their fence,
    /// <see cref="Themia.Core.Desktop.DesktopFences.PaintOrder"/>). Through <c>Canvas.ZIndex</c>, never by moving elements in
    /// the tree, so nothing is unloaded and reloaded — a view that reacts to Unloaded would otherwise
    /// restart.
    /// </summary>
    private void ApplyPaintOrder(Arrangement layout)
    {
        var order = Themia.Core.Desktop.DesktopFences.PaintOrder(_host.FencesOf(layout));
        for (var i = 0; i < order.Count; i++)
        {
            var model = order[i];
            if (_cards.Find(c => ReferenceEquals(c.Model, model)) is { } card)
            {
                Canvas.SetZIndex(card, i);
            }
        }
    }

    /// <summary>[S-25120] No card's marks over a card in front of it, as the cards stand now.</summary>
    private void CoverMarks() => WidgetCard.CoverMarks(_cards, RasterScale, EditMode);

    /// <summary>The card showing widget <paramref name="widgetId"/> on this surface, if any.</summary>
    internal WidgetCard? CardFor(string widgetId)
        => _closed ? null : _cards.Find(c => string.Equals(c.Model.Id, widgetId, StringComparison.Ordinal));

    /// <inheritdoc />
    public void OnCardFrameChanged(WidgetCard card)
    {
        // A card still being built (its view hiding itself during Attach) is positioned by the
        // relayout that is building it.
        if (_closed || !_cards.Contains(card))
        {
            return;
        }

        PositionCard(card, card.Model.Rect);
        JoinCards();
        PlaceFlyout();
    }

    /// <inheritdoc />
    public void RollUp(WidgetCard card, bool rolledUp) => _host.RollUp(card.Model.Id, rolledUp);

    /// <inheritdoc />
    public void Peek(WidgetCard card, bool open) => _host.Peek(card.Model.Id, open);

    /// <inheritdoc />
    public void RequestZOrder(WidgetCard card, bool front) => _host.ZOrderSelected(front);

    /// <summary>Rebuild the cards for this monitor's view and position them, every card's config and design applied again: the full pass.</summary>
    private void Relayout() => Relayout(StateChange.All);

    /// <summary>
    /// Rebuild the cards for this monitor's view and position them. [S-15660] A kept card applies its config again only
    /// where <paramref name="change"/> says it changed (every card when the preferences moved, or the pass is whole), and
    /// is painted again where the design moved; every card is laid where it stands.
    /// </summary>
    private void Relayout(StateChange change)
    {
        // [S-928] A suspended surface has no cards and must not grow them back until it resumes.
        if (_closed || _suspended)
        {
            return;
        }

        SwitchProfile.Lap("before the pass");
        SyncGround();

        // [S-1017] A show from an earlier pass ends at rest before this one touches its cards.
        EndRunningIntro();

        var layout = Layout;
        var view = layout.View;
        var wanted = layout.Widgets;

        // Reuse the cards that survived the change: rebuilding every card on every state change
        // would restart each widget's tick subscription and flash the whole surface. [S-1882] The
        // cards that go are released before any new one is built, so a view switch never holds the
        // old view and the new one at once.
        // [S-23502] A change of the view shown builds its cards in slices, in the order its wave reaches them, so the press is
        // answered by the next frame; so does a pass that comes before the last slice.
        var intro = ArmedIntro(view);
        var inSlices = intro == Themia.Core.Motion.IntroMode.Transition || (CardBuild.Busy && intro is null && (_move is null || HoldsFromAway) && _blockResize is null);
        DropBuild();
        var cards = WidgetLiveness.Reconcile([.. _cards, .. _aloft], c => c.Model, wanted);

        // [S-24581] The widget the pointer holds is gone (deleted, its view switched): the gesture with it, while its card still stands.
        // [S-25040] Its view switched under it: it goes on over the view that comes.
        var aloft = KeepAloft(cards.Release);
        GiveUpGone([.. cards.Release.Where(c => !aloft.Contains(c))]);
        foreach (var stale in cards.Release.Where(c => !aloft.Contains(c)).ToList())
        {
            // One given up above is gone already.
            if (_widgetLayer.Children.Contains(stale))
            {
                ReleaseCard(stale);
            }
        }

        SwitchProfile.Lap("old cards released");

        var kept = new List<WidgetCard>(cards.Slots.Count);
        var toBuild = new List<WidgetInstance>();

        foreach (var (model, existing) in cards.Slots)
        {
            if (existing is not null)
            {
                // [S-19602] The same widget placed on another arrangement of the view (its own, or scaled to this display): the card shows that placement now.
                if (!ReferenceEquals(existing.Model, model))
                {
                    existing.Rebind(model);
                }

                if (change.Reapplies(model.Id))
                {
                    existing.ApplyConfig();
                }
                else if (change.Design)
                {
                    existing.ApplyDesignChange();
                }

                kept.Add(existing);
                continue;
            }

            if (inSlices)
            {
                toBuild.Add(model);
                continue;
            }

            kept.Add(BuildCard(model));
        }

        _cards.Clear();
        _cards.AddRange(kept);
        SetAloft(aloft);

        ApplyPaintOrder(layout);

        // [S-13042] [S-13043] The icons a fence does not show now (scrolled away, rolled up) are drawn by no card.
        var fenced = UndrawnIcons(layout);
        foreach (var card in _cards)
        {
            StandCard(card, fenced);
        }

        SwitchProfile.Lap("cards placed");

        // [S-20220] A change drawn while icons are held: the move stands as it did, over what the state is now.
        RestandMove();
        StandNudged();
        JoinCards();

        SwitchProfile.Lap("cards joined");

        // [S-11890] The local grid's lines for this screen, drawn now so the first move draws nothing.
        var screen = Metrics;
        AtLayoutCorner(_localGrid, screen);
        AtLayoutCorner(_iconCells, screen);
        AtLayoutCorner(_galleryLayer, screen);
        _localGrid.Prepare(screen.Local(), RasterScale);

        Log.Debug(Scope, $"relayout {_monitor.GdiName}: view='{view.Name}' widgets={wanted.Count} " +
            $"layout={Metrics.Width:0}x{Metrics.Height:0} scale={RasterScale:0.00} edit={EditMode}");

        SwitchProfile.Lap("local grid");
        ApplyChromeInsets();
        RefreshViewBar();
        PlaceFlyout();
        PlaceWidgetGallery();

        if (EditMode)
        {
            DrawGridOverlay();
        }

        // [S-23580] A card built while edit mode comes, goes or stands aside is drawn as the rest are.
        DrawChrome(_chrome);

        // [S-1001] Last, once every card is in place: an armed pass (startup, a view change) plays its intro.
        SwitchProfile.Lap("chrome");
        var plan = intro is not null || toBuild.Count > 0
            ? PlanIntro(layout, _waveFrom)
            : null;
        if (plan is not null)
        {
            // [S-24399] The view just added is built behind its preview, which is what is seen until it stands.
            if (intro is { } mode && _addLands is null)
            {
                Play(mode, plan);
            }

            JoinShow(plan, _cards, last: toBuild.Count == 0);
        }

        SwitchProfile.Lap("intro started");
        if (plan is not null && toBuild.Count > 0)
        {
            BuildInSlices(layout, plan, toBuild, sweep: cards.Release.Count > 0);
        }
        else if (cards.Release.Count > 0 || _sweepAfterBuild)
        {
            _sweepAfterBuild = false;
            SweepReleased();
        }

        // [S-23862] Laid here, where a layout that throws costs one widget and not the frame.
        RescueLayout();

        if ((cards.Release.Count > 0 || cards.Slots.Any(s => s.Existing is null)) && _root.DispatcherQueue is { } queue)
        {
            ReleaseSweep.WhenAtRest(queue);
        }

        if (!CardBuild.Busy)
        {
            ShowAdded();
        }

        SyncAddView();
        StandFade();
    }

    /// <summary>[S-1882] The cards just taken off hold native trees only a collection releases.</summary>
    private void SweepReleased()
    {
        if (_root.DispatcherQueue is { } queue)
        {
            ReleaseSweep.Request(queue);
        }
    }

    /// <summary>A card leaves the surface.</summary>
    private void ReleaseCard(WidgetCard card)
    {
        // [S-802] A card holding the keyboard and now gone must not keep the surface focusable
        // forever. Before Detach, so its view hears the Escape while it is still whole.
        _host.KeyboardRemoved(card);
        card.Detach();
        _ = _widgetLayer.Children.Remove(card); // ignore: it was there
    }

    /// <summary>A card for <paramref name="model"/>, on the surface with its marks.</summary>
    private WidgetCard BuildCard(WidgetInstance model)
    {
        var card = new WidgetCard(this, model);
        _widgetLayer.Children.Add(card);
        _markerLayer.Add(card);
        SwitchProfile.Lap("built " + model.Kind);
        return card;
    }

    /// <summary>A card as the state has it now: shown or in a fence's <paramref name="fenced"/> part, its edit look, its size and its place.</summary>
    private void StandCard(WidgetCard card, HashSet<string> fenced)
    {
        card.Visibility = fenced.Contains(card.Model.Id) ? Visibility.Collapsed : Visibility.Visible;

        // [S-2363] Edit mode's look paints the selection too (ApplyEditMode runs ApplySelection): once.
        card.ApplyEditMode(EditMode);
        card.ApplyContentScale(ContentScale(card.Model));

        // [S-1972] A card a run of held arrows is moving stays where the run put it until the run lands.
        PositionCard(card, Standing(card));
    }

    /// <summary>
    /// [S-852] Keep the edit bar and the placement hint inside the work area. The surface spans
    /// the whole monitor, so with the taskbar at the top they would otherwise sit underneath it.
    /// </summary>
    private void ApplyChromeInsets()
    {
        var metrics = Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        var allowed = WorkArea;
        var margin = new Thickness(
            allowed.X,
            allowed.Y + ChromeTopMargin,
            Math.Max(0, metrics.Display.Width - (allowed.X + allowed.Width)),
            0);

        // [S-24882] The bar stands on the edge, the hint a gap under it.
        _editBar.Margin = margin with { Top = allowed.Y };
        _placementHint.Margin = margin;
    }

    private void PositionCard(WidgetCard card, FracRect rect)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        // [S-2446] A widget is painted in its stored rect fitted into its sizing on this
        // display (another monitor, DPI or scale), anchored at its top-left and kept in reach. The
        // stored rect is not rewritten by being shown: only a gesture or a config change does that.
        // [S-13012] A rolled-up widget stands in its head's rows of its open box (FenceCells.Standing: the box its layout keeps is the
        // open one). [S-13028] A card gliding to its stored rect is drawn where the glide stands (unfitted on the way: a
        // fence's roll passes heights its title rows would not let it stand at).
        var stored = rect == Standing(card);
        // [S-19957] An icon a fence holds stands in the box the fence laid it, never fitted to a cell of its own: a List's row is as
        // wide as the fence, not as its kind's least row.
        var limits = card.Model.Config is IDesktopItemConfig { HeldLook: not null } ? null : card.Limits;
        rect = FenceCells.Painted(rect, limits, card.Model.Config, metrics, ContentScale(card.Model));
        if (stored)
        {
            rect = Gliding(card, rect);
        }

        card.SetLiveRect(rect);
        card.Carried = null;
        card.ApplyResizable();

        // The card occupies the whole CELL. The gap is applied inside it (by the join that always
        // follows, [S-2249]), so the edit outline and handles trace the cell rather than the painted
        // surface, and changing the gap does not move or resize anything.
        // [S-11872] Every edge on a whole device pixel, so two cards that meet share one.
        var cell = GridGeometry.PaintedCell(rect, metrics, RasterScale);
        Canvas.SetLeft(card, cell.X);
        Canvas.SetTop(card, cell.Y);
        card.Width = cell.Width;
        card.Height = cell.Height;
    }

    /// <summary>
    /// [S-2240] [S-2244] Join the cards that touch, by the one path the scene renderer takes too. A card
    /// being dragged or resized is free (every corner round, its whole border) until it is dropped,
    /// and its former neighbours get their corners back at once. Runs whenever the layout is applied:
    /// a relayout (a view switch, a design change such as the gap), a move, a resize, a nudge.
    /// </summary>
    private void JoinCards()
    {
        WidgetCard.Join(_cards, Metrics, RasterScale, EditMode, JoinSet);
        CoverMarks();

        // [S-2460] The selection's frame round where its cards now stand.
        SyncFrame();
    }

    /// <summary>
    /// [S-2244] [S-2457] Which cards a card may join: a resized one none (null); the cards a drag carries
    /// (a selection) one another (1), free of the cards standing still (0); [S-2460] so the members of a block resized.
    /// </summary>
    private int? JoinSet(WidgetCard card)
        => card.IsResizing ? null
            : _move is { Moved: true } move && move.Cards.Exists(c => ReferenceEquals(c.Card, card)) ? 1
            : _blockResize is { Stepped: true } resize && resize.Holds(card) ? 1
            : 0;

    /// <summary>
    /// [S-21] [S-851] The surface is cut to its display's work area, one rectangle, always: Themia
    /// owns the whole desktop ([S-5501]), and never the taskbar. The surface spans the whole monitor
    /// ([S-840]); the taskbar and a dock are above it in every state ([S-20], [S-33f]), and the region
    /// keeps it out of what they reserved whatever the z-order is. The region clips painting as well as
    /// input, so a widget the taskbar has grown over is not drawn over it either. Applied when the window is made and whenever its display's bounds or
    /// work area change (<see cref="UpdateMonitor"/>, <see cref="EnsurePlacement"/>); nothing on the
    /// surface changes it.
    /// </summary>
    private void ApplyHitRegion()
    {
        if (!Win32.GetWindowRect(_hwnd, out var window))
        {
            return;
        }

        // [S-24261] Paused with its sign showing, the surface is the sign alone.
        if (PauseSignRect is { } sign)
        {
            DesktopLayer.SetHitRegion(_hwnd, ToRegionRect(sign));
            return;
        }

        // The region is in physical pixels relative to the WINDOW.
        var work = _monitor.WorkArea;
        DesktopLayer.SetHitRegion(_hwnd, ToRegionRect(GridGeometry.SurfaceRegion(
            new DeviceRect(window.Left, window.Top, window.Width, window.Height),
            new DeviceRect(work.Left, work.Top, work.Width, work.Height))));
    }

    private static Win32.Rect ToRegionRect(DeviceRect r) => new()
    {
        Left = (int)Math.Round(r.X),
        Top = (int)Math.Round(r.Y),
        Right = (int)Math.Round(r.X + r.Width),
        Bottom = (int)Math.Round(r.Y + r.Height),
    };

    /// <summary>[S-06a]/[S-06c] The grid, drawn whole only while editing, on the surface's own pixels.</summary>
    private void DrawGridOverlay()
    {
        var metrics = Metrics;
        if (!metrics.IsUsable || !EditMode)
        {
            return;
        }

        AtLayoutCorner(_gridOverlay, metrics);
        // [S-23423] The centre of this display's own visible desktop, whatever another display showing the view reserves.
        _gridOverlay.Draw(metrics.Local(), RasterScale, OwnMetrics.Local());
    }

    /// <summary>
    /// [S-19103] A layer that draws the layout in its own coordinates (the grids, the gallery) stands at the layout's
    /// corner on this display, so what it draws at a cell is where a card of that cell stands.
    /// </summary>
    private static void AtLayoutCorner(FrameworkElement layer, ScreenMetrics metrics)
    {
        var at = new Thickness(metrics.Origin.X, metrics.Origin.Y, 0, 0);
        if (layer.Margin != at)
        {
            layer.Margin = at;
        }
    }

    /// <summary>
    /// [S-11874] The local grid round <paramref name="target"/> while a block moves or is resized, on the locked desktop and in edit
    /// mode alike ([S-23581]: its whole grid is away then), or faded out with null.
    /// </summary>
    /// <param name="cells">[S-25109] The cells of the icon grid the icons among them land in, outlined; the local grid is round <paramref name="rest"/> then, what no cell takes.</param>
    private void ShowLocalGrid(FracRect? target, IReadOnlyCollection<WidgetCard>? held = null, bool atHome = false, IReadOnlyCollection<FracRect>? cells = null, FracRect? rest = null)
    {
        var inCells = target is not null && cells is { Count: > 0 };
        _localGrid.Show(inCells ? rest : target, Metrics.Local(), RasterScale);
        _iconCells.Show(inCells ? [.. cells!] : [], Metrics.Local(), RasterScale);
        DragProfile.Lap(DragStage.LocalGrid);
        if (EditMode && target is { } box)
        {
            MarkNear(box);
        }

        ShowMoveBorders(EditMode ? null : target, held ?? [], atHome);
        CoverMarks();
        DragProfile.Lap(DragStage.Marks);
    }
}
