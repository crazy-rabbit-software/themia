using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19340]..[S-19345] Editing a view on a display other than the one it was made on: every gesture and every placement
/// lands on the view's own grid, a widget brought from a view of another screen keeps its size in DIPs of content, a
/// display that changes size stores nothing. [S-19350]..[S-19355] "Fit to this display". Over real kinds.
/// </summary>
public sealed class ScreenFitEditTests
{
    private static readonly SizeDip Made = new(1920, 1080);

    private static readonly WidgetId Clock = new("clock");

    /// <summary>The view made on <see cref="Made"/> as a display of <paramref name="width"/> × <paramref name="height"/> DIPs shows it.</summary>
    private static ScreenMetrics On(double width, double height, SizeDip? made = null) => GridGeometry.ViewScreen(new ScreenMetrics(width, height), made ?? Made);

    private static bool Whole(double frac, int lines) => Math.Abs((frac * lines) - Math.Round(frac * lines)) < 1e-6;

    private static void OnLines(FracRect r, ScreenMetrics screen, string what)
    {
        var (cols, rows) = GridGeometry.GridDims(screen);
        Assert.True(Whole(r.X, cols) && Whole(r.Right, cols), $"{what}: x {r.X * cols:0.###}..{r.Right * cols:0.###} cells of {cols}");
        Assert.True(Whole(r.Y, rows) && Whole(r.Bottom, rows), $"{what}: y {r.Y * rows:0.###}..{r.Bottom * rows:0.###} cells of {rows}");
    }

    private static WidgetInstance Natural(WidgetId kind, double x, double y, ScreenMetrics screen)
    {
        var widget = WidgetInstance.Create(kind, PlacementPayload.NewSize(kind, ModuleCatalog.Of(kind).Natural.Width, ModuleCatalog.Of(kind).Natural.Height, screen, new PlacementSizes(1)));
        var (cols, rows) = GridGeometry.GridDims(screen);
        widget.Rect = widget.Rect with { X = Math.Round(x * cols) / cols, Y = Math.Round(y * rows) / rows };
        return widget;
    }

    private static ViewState View(SizeDip madeOn, params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("v");
        view.OnlyLayout().Bind(LayoutGrids.Of(madeOn));
        view.AddRange(widgets);
        return view;
    }

    // ---- [S-19340] carried to a view made on another screen --------------------------------------------------------

    [Fact]
    public void S19340_a_copy_pasted_on_a_view_made_on_another_screen_keeps_its_size_in_dips_on_that_views_grid()
    {
        var from = new SizeDip(2560, 1440);
        var source = View(from, Natural(Clock, 0.1, 0.1, new ScreenMetrics(2560, 1440)));
        var target = On(1366, 768);

        var landed = Assert.Single(PlacementPayload.FromView(source.OnlyLayout(), [source.Widgets[0].Id], PlacementMode.Copy)!.Plan(0.5, 0.5, target, new PlacementSizes(1)).Added).Rect;

        var before = source.OnlyLayout().Widgets[0].Rect;
        Assert.InRange(landed.W * target.Width, (before.W * from.Width) - 10, (before.W * from.Width) + 10);
        Assert.InRange(landed.H * target.Height, (before.H * from.Height) - 10, (before.H * from.Height) + 10);
        OnLines(landed, target, "the copy");
        var limits = SizeFit.Limits(source.OnlyLayout().Widgets[0], target, 1)!;
        Assert.Equal(landed, SizeFit.Shown(landed, limits, target));
    }

    [Fact]
    public void S19340_a_cut_moved_to_a_view_made_on_another_screen_keeps_its_size_and_its_neighbour()
    {
        var from = new SizeDip(1280, 720);
        var screen = new ScreenMetrics(1280, 720);
        var left = Natural(Clock, 0.2, 0.2, screen);
        var right = Natural(Clock, left.Rect.Right, 0.2, screen);
        var source = View(from, left, right);
        var target = On(3440, 1440);

        var plan = PlacementPayload.FromView(source.OnlyLayout(), [left.Id, right.Id], PlacementMode.Move)!.Plan(0.3, 0.6, target, new PlacementSizes(1));

        Assert.Equal([left.Id, right.Id], plan.Added.Select(w => w.Id));
        Assert.Equal(plan.Added[0].Rect.Right, plan.Added[1].Rect.X, 9);
        Assert.InRange(plan.Added[0].Rect.W * target.Width, (left.Rect.W * from.Width) - 10, (left.Rect.W * from.Width) + 10);
        Assert.All(plan.Added, w => OnLines(w.Rect, target, w.Id));
    }

    [Fact]
    public void S19340_on_a_view_made_on_the_same_screen_a_paste_carries_its_rects_as_they_are()
    {
        var screen = On(2560, 1600);
        var source = View(Made, Natural(Clock, 0.1, 0.1, screen));

        var landed = Assert.Single(PlacementPayload.FromView(source.OnlyLayout(), [source.Widgets[0].Id], PlacementMode.Copy)!.Plan(0.5, 0.5, screen, new PlacementSizes(1)).Added).Rect;

        Assert.Equal(source.OnlyLayout().Widgets[0].Rect.W, landed.W, 12);
        Assert.Equal(source.OnlyLayout().Widgets[0].Rect.H, landed.H, 12);
    }

    // ---- [S-19341] a drag off the gallery -----------------------------------------------------------------------------

    [Fact]
    public void S19341_a_card_dragged_off_the_gallery_lands_at_its_size_in_the_views_layout_held_where_the_pointer_held_it()
    {
        // The gallery pictures its cards on the display's own grid (1366 x 768), the view was made on 1920 x 1080.
        var display = new ScreenMetrics(1366, 768);
        var gallery = View(new SizeDip(1366, 768), Natural(Clock, 0.30, 0.40, display));
        var card = gallery.OnlyLayout().Widgets[0].Rect;
        var held = (X: card.X + (card.W / 4), Y: card.Y + (card.H / 2));
        var view = On(1366, 768);

        var payload = PlacementPayload.ForGallery(gallery.OnlyLayout(), [gallery.Widgets[0].Id], held.X, held.Y, display.Shown)!;
        var ghost = Assert.Single(payload.Outlines(held.X, held.Y, view, new PlacementSizes(1))).Rect;
        var landed = Assert.Single(payload.Plan(held.X, held.Y, view, new PlacementSizes(1)).Added).Rect;

        // Its DIPs on the gallery are its DIPs of content in the view: drawn at the view's zoom there, as its neighbours.
        Assert.Equal(ghost, landed);
        Assert.InRange(landed.W * view.Width, (card.W * 1366) - 5, (card.W * 1366) + 5);
        Assert.InRange(landed.H * view.Height, (card.H * 768) - 5, (card.H * 768) + 5);
        Assert.True(GridGeometry.PaintedCell(landed, view, 1).Width < (card.W * 1366) - 1, "drawn zoomed out on the display, as its neighbours");
        OnLines(landed, view, "the gallery's card");
        Assert.InRange(held.X, landed.X, landed.Right);
        Assert.InRange(held.Y, landed.Y, landed.Bottom);
    }

    // ---- [S-19342] placed on a stretched display ----------------------------------------------------------------------

    [Theory]
    [InlineData(2560, 1600)]
    [InlineData(1366, 768)]
    [InlineData(1080, 1920)]
    public void S19342_a_new_widget_and_a_ready_made_group_come_out_as_they_would_on_the_made_on_screen(double width, double height)
    {
        var stretched = On(width, height);
        var made = On(Made.Width, Made.Height);
        var sizes = new PlacementSizes(1);
        var natural = ModuleCatalog.Of(Clock).Natural;

        var there = Assert.Single(PlacementPayload.ForNew(Clock, natural.Width, natural.Height).Plan(0.5, 0.5, stretched, sizes).Added).Rect;
        var here = Assert.Single(PlacementPayload.ForNew(Clock, natural.Width, natural.Height).Plan(0.5, 0.5, made, sizes).Added).Rect;
        Assert.Equal(here, there);
        OnLines(there, stretched, "a new clock");

        var recipe = ReadyMadeGroups.Offered()[0];
        var group = PlacementPayload.ForReadyMade(recipe).Plan(0.4, 0.4, stretched, sizes).Added.Select(w => w.Rect).ToList();
        var groupHere = PlacementPayload.ForReadyMade(recipe).Plan(0.4, 0.4, made, sizes).Added.Select(w => w.Rect).ToList();
        Assert.Equal(groupHere, group);
    }

    [Fact]
    public void S19342_a_lassoed_area_on_a_stretched_display_is_filled_on_the_views_grid_inside_the_area()
    {
        var screen = On(2560, 1600);
        var band = GridGeometry.FractionOf(new DipRect(400, 300, 520, 410), screen);
        var area = LassoArea.Offered(band, 0, screen)!.Value;
        var widget = WidgetInstance.Create(Clock, area);

        LassoArea.Fill(widget, area, screen, 1);

        OnLines(area, screen, "the area");
        OnLines(widget.Rect, screen, "the widget");
        Assert.True(widget.Rect.X >= area.X - 1e-9 && widget.Rect.Right <= area.Right + 1e-9 && widget.Rect.Bottom <= area.Bottom + 1e-9);
    }

    // ---- [S-19343] gestures on a stretched display ----------------------------------------------------------------

    [Theory]
    [InlineData(2560, 1600)]
    [InlineData(1366, 768)]
    [InlineData(3440, 1440)]
    public void S19343_a_move_a_grip_a_nudge_and_a_block_resize_land_on_the_views_grid_as_on_the_made_on_screen(double width, double height)
    {
        var stretched = On(width, height);
        var made = On(Made.Width, Made.Height);
        var a = Natural(Clock, 0.2, 0.3, made);
        var b = Natural(Clock, a.Rect.Right, 0.3, made);
        var limits = SizeFit.Limits(a, made, 1);

        // The same gesture: the pointer travels the same share of each display (what the doors turn a press into).
        // [S-19621] A point of the display's whole cells (1366 x 768 shows the layout over 1360 x 760).
        var (fx, fy) = GridGeometry.FractionAt(new DipPoint(stretched.Shown.Width * 0.137, stretched.Shown.Height * 0.093), stretched);
        var (gx, gy) = GridGeometry.FractionAt(new DipPoint(Made.Width * 0.137, Made.Height * 0.093), made);
        Assert.Equal(gx, fx, 12);
        Assert.Equal(gy, fy, 12);

        FracRect[] Gestures(ScreenMetrics screen)
        {
            var moved = BlockGeometry.Apply(a.Rect, BlockGeometry.Move([a.Rect], fx, fy, screen), screen);
            var grip = GridGeometry.Settle(GridGeometry.Resize(a.Rect, ResizeHandle.BottomRight, fx, fy, screen), screen, ResizeHandle.BottomRight, limits);
            var nudged = KeyboardNudge.Move([a.Rect], NudgeDirection.Right, NudgeStep.Far, screen)[0];
            var grown = KeyboardNudge.Resize(a.Rect, NudgeDirection.Right, NudgeStep.Cell, screen, limits);
            var block = BlockResize.Resize([a.Rect, b.Rect], [limits, limits], ResizeHandle.Right, fx, 0, screen);
            return [moved, grip, nudged, grown, block[0], block[1]];
        }

        var there = Gestures(stretched);
        Assert.Equal(Gestures(made), there);
        foreach (var (rect, i) in there.Select((r, i) => (r, i)))
        {
            OnLines(rect, stretched, $"gesture {i}");
        }

        Assert.Equal(there[4].Right, there[5].X, 9);
    }

    // ---- [S-19344] a display that changes size --------------------------------------------------------------------

    [Fact]
    public void S19344_a_display_that_changes_size_or_scale_writes_nothing()
    {
        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.RemoveAll(_ => true);
        view.OnlyLayout().Bind(LayoutGrids.Of(Made));
        var made = On(Made.Width, Made.Height);
        view.Add(Natural(Clock, 0.2, 0.3, made));
        view.Add(Natural(Clock, view.OnlyLayout().Widgets[0].Rect.Right, 0.3, made));
        var before = view.OnlyLayout().Widgets.Select(w => w.Rect).ToList();

        foreach (var (w, h) in new[] { (2560.0, 1600.0), (2560 / 1.25, 1600 / 1.25), (1366.0, 768.0), (1080.0, 1920.0) })
        {
            IReadOnlyList<SurfaceMetrics> surfaces = [new SurfaceMetrics(view.Id, On(w, h), 1, Settled: true) { Primary = true }];

            Assert.Empty(ViewScreens.Assign(state, surfaces));
            Assert.Empty(GridSettle.Apply(state, surfaces));
            Assert.Equal(0, WorkAreaSettle.Apply(state, surfaces));
            Assert.Equal(before, view.OnlyLayout().Widgets.Select(x => x.Rect));
            Assert.Equal(Made, view.OnlyLayout().Screen);
        }
    }

    // ---- [S-19345] icons on a stretched display -------------------------------------------------------------------

    [Fact]
    public void S19345_the_drop_cell_under_the_pointer_is_the_cell_drawn_there_in_a_fence_and_on_the_free_desktop()
    {
        var screen = On(2560, 1600);
        var box = DesktopGrid.IconSize(new SizeDip(76, 86), screen);
        var fence = WidgetInstance.Create(new WidgetId("fence"), FenceCells.Snap(new FracRect(0.3, 0.3, 4 * box.W, 0.3), false, screen, box));
        var config = Assert.IsAssignableFrom<IHoldsDesktopItems>(fence.Config);
        config.Items = ["a", "b", "c", "d", "e", "f"];
        var view = View(Made, fence);
        var layout = FenceCells.Of(fence.Rect, config, screen, box);

        for (var slot = 0; slot < 6; slot++)
        {
            var drawn = GridGeometry.PaintedCell(FenceCells.Cell(layout, slot), screen, 1.5);
            var (x, y) = GridGeometry.FractionAt(new DipPoint(drawn.X + (drawn.Width / 2), drawn.Y + (drawn.Height / 2)), screen);
            var landing = new FracRect(x - (box.W / 2), y - (box.H / 2), box.W, box.H);

            var cell = DesktopFences.DropCell(view.OnlyLayout(), landing, screen, box, new HashSet<string>());

            Assert.Equal(FenceCells.Cell(layout, Math.Min(slot, config.Items.Count)), cell);
            Assert.True(GridGeometry.PaintedCell(cell, screen, 1.5) == drawn, $"slot {slot}");
        }

        // The title rows are drawn as tall as the stretched grid's rows: the body starts where the first cell is drawn.
        var title = GridGeometry.PaintedCell(fence.Rect with { H = FenceCells.TitleHeight(screen) }, screen, 1.5);
        Assert.Equal(title.Bottom, GridGeometry.PaintedCell(FenceCells.Cell(layout, 0), screen, 1.5).Y, 6);

        // On the free desktop the landing itself.
        var free = new FracRect(0.05, 0.05, box.W, box.H);
        Assert.Equal(free, DesktopFences.DropCell(view.OnlyLayout(), free, screen, box, new HashSet<string>()));
    }

    [Fact]
    public void S19345_a_fences_cells_are_told_in_each_displays_own_stretch()
    {
        // Regression: the host told every display the first display's stretch, so on a second display of another shape
        // a fence drew its title bar and items off its stretched cells.
        foreach (var (w, h) in new[] { (2560.0, 1600.0), (3440.0, 1440.0), (1080.0, 1920.0) })
        {
            var screen = On(w, h);
            var box = DesktopGrid.IconSize(new SizeDip(76, 86), screen);
            var fence = new FracRect(0.3, 0.3, 3 * box.W, FenceCells.TitleHeight(screen) + (2 * box.H));

            var (title, cell) = FenceCells.InContent(screen, box);

            // In the content's DIPs: what the display draws, over its one zoom.
            var drawn = GridGeometry.PaintedCell(fence with { H = FenceCells.TitleHeight(screen) }, screen, 1);
            Assert.InRange(title, (drawn.Height - 1) / screen.Zoom, (drawn.Height + 1) / screen.Zoom);
            Assert.Equal(FenceCells.TitleHeight(screen) * h / screen.Zoom, title, 6);
            Assert.Equal(box.W * w / screen.Zoom, cell.Width, 6);
            Assert.Equal(box.H * h / screen.Zoom, cell.Height, 6);
        }
    }

    // ---- [S-19351]..[S-19355] Fit to this display -----------------------------------------------------------------

    private static (ViewState View, WidgetInstance Pair1, WidgetInstance Pair2, WidgetInstance Lone, WidgetInstance Fence, List<WidgetInstance> Icons) FitScene()
    {
        var made = On(Made.Width, Made.Height);
        var pair1 = Natural(Clock, 0.1, 0.2, made);
        var pair2 = Natural(Clock, pair1.Rect.Right, 0.2, made);
        var lone = Natural(Clock, 0.55, 0.55, made);
        var box = DesktopGrid.IconSize(Cell, made);
        var fence = WidgetInstance.Create(new WidgetId("fence"), FenceCells.Snap(new FracRect(0.6, 0.1, 3 * box.W, 0.25), false, made, box));
        var icons = Enumerable.Range(0, 3).Select(i =>
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.01, 0.02 + (i * box.H), box.W, box.H));
            ((IDesktopItemConfig)icon.Config).Item = @"C:\Users\a\Desktop\file" + i;
            return icon;
        }).ToList();
        var view = View(Made, [pair1, pair2, lone, fence, .. icons]);
        return (view, pair1, pair2, lone, fence, icons);
    }

    private static readonly SizeDip Cell = new(76, 86);

    [Theory]
    [InlineData(2560, 1600)]
    [InlineData(3440, 1440)]
    [InlineData(1080, 1920)]
    public void S19352_fitted_the_view_is_this_displays_shape_its_cards_keep_their_box_on_whole_square_cells(double width, double height)
    {
        var (view, pair1, pair2, lone, fence, _) = FitScene();
        var here = On(width, height);
        var before = view.OnlyLayout().Widgets.Select(w => w.Rect).ToList();
        var shownBefore = view.OnlyLayout().Widgets.Select(w => GridGeometry.PaintedCell(w.Rect, here, 1)).ToList();

        Assert.True(ViewFit.Fit(view.OnlyLayout(), here, Cell, 1));

        var fitted = On(width, height, view.OnlyLayout().Screen);
        Assert.Equal(ViewFit.Target(Made, here.Shown), view.OnlyLayout().Screen);
        Assert.Equal(here.Zoom, fitted.Zoom, 9);
        // [S-19621] The fitted screen is whole cells: its shape is the display's to under a cell, so a cell is drawn
        // stretched by less than a cell over the whole screen (exactly square until 2026-12-16).
        Assert.InRange((fitted.StretchAcross - 1) * fitted.Width, -1e-9, GridGeometry.CellDip);
        Assert.InRange((fitted.StretchDown - 1) * fitted.Height, -1e-9, GridGeometry.CellDip);
        var pitch = GridGeometry.CellDip;
        foreach (var card in new[] { pair1, pair2, lone })
        {
            OnLines(card.Rect, fitted, card.Id);
            var now = GridGeometry.PaintedCell(card.Rect, fitted, 1);
            var was = shownBefore[view.OnlyLayout().Widgets.ToList().IndexOf(card)];
            Assert.InRange(now.X, was.X - (pitch * here.Zoom), was.X + (pitch * here.Zoom));
            Assert.InRange(now.Y, was.Y - (pitch * here.Zoom), was.Y + (pitch * here.Zoom));
            Assert.Equal(card.Rect, SizeFit.Shown(card.Rect, SizeFit.Limits(card, fitted, 1), fitted));
        }

        Assert.Equal(pair1.Rect.Right, pair2.Rect.X, 9);
        var cards = view.OnlyLayout().Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
        for (var i = 0; i < cards.Count; i++)
        {
            for (var j = i + 1; j < cards.Count; j++)
            {
                Assert.False(Lattice.Overlaps(cards[i].Rect, cards[j].Rect) && !Lattice.Overlaps(before[view.OnlyLayout().Widgets.ToList().IndexOf(cards[i])], before[view.OnlyLayout().Widgets.ToList().IndexOf(cards[j])]), $"{i} and {j} overlap");
            }
        }

        _ = fence;
    }

    [Fact]
    public void S19353_fitted_the_free_icons_keep_their_column_on_whole_cells_of_the_new_grid()
    {
        var (view, _, _, _, _, icons) = FitScene();
        var here = On(2560, 1600);

        ViewFit.Fit(view.OnlyLayout(), here, Cell, 1);

        var fitted = On(2560, 1600, view.OnlyLayout().Screen);
        var box = DesktopGrid.IconSize(Cell, fitted);
        foreach (var icon in icons)
        {
            OnLines(icon.Rect, fitted, icon.Id);
            Assert.Equal((box.W, box.H), (icon.Rect.W, icon.Rect.H));
        }

        Assert.Equal(icons[0].Rect.X, icons[2].Rect.X, 9);
        Assert.Equal(icons[0].Rect.Bottom, icons[1].Rect.Y, 9);
    }

    [Fact]
    public void S19354_fit_is_one_undo_step_that_puts_the_old_screen_and_boxes_back()
    {
        var state = AppState.CreateDefault();
        state.Views.Clear();
        var (view, _, _, _, _, _) = FitScene();
        state.Views.Add(view);
        var before = LayoutShape.Capture(state);
        var rects = view.OnlyLayout().Widgets.Select(w => w.Rect).ToList();

        Assert.True(ViewFit.Fit(view.OnlyLayout(), On(2560, 1600), Cell, 1));
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));

        before.RestoreInto(state);
        Assert.Equal(Made, view.OnlyLayout().Screen);
        Assert.Equal(rects, view.OnlyLayout().Widgets.Select(w => w.Rect));
    }

    [Fact]
    public void S19354_a_fit_that_moves_no_card_is_still_a_step()
    {
        var state = AppState.CreateDefault();
        state.Views.Clear();
        var view = View(Made);
        state.Views.Add(view);
        var before = LayoutShape.Capture(state);

        Assert.True(ViewFit.Fit(view.OnlyLayout(), On(2560, 1600), Cell, 1));

        Assert.False(before.SameLayout(LayoutShape.Capture(state)));
    }

    [Theory]
    [InlineData(3840, 2160)]
    [InlineData(1920, 1080)]
    public void S19354_where_there_is_nothing_to_do_nothing_changes(double width, double height)
    {
        var (view, _, _, _, _, _) = FitScene();
        var rects = view.OnlyLayout().Widgets.Select(w => w.Rect).ToList();

        Assert.False(ViewFit.Fit(view.OnlyLayout(), On(width, height), Cell, 1));
        Assert.Equal(rects, view.OnlyLayout().Widgets.Select(w => w.Rect));
        Assert.Equal(Made, view.OnlyLayout().Screen);
    }

    [Fact]
    public void S19355_after_a_fit_another_display_shows_the_view_by_the_same_rule_from_the_new_screen()
    {
        var (view, pair1, pair2, _, _, _) = FitScene();
        ViewFit.Fit(view.OnlyLayout(), On(2560, 1600), Cell, 1);

        var other = On(1366, 768, view.OnlyLayout().Screen);
        var (a, b) = (GridGeometry.PaintedCell(pair1.Rect, other, 1), GridGeometry.PaintedCell(pair2.Rect, other, 1));

        Assert.Equal(a.Right, b.X, 6);
        // [S-19621] Over the display's whole cells: 1366 x 768 is 1360 x 760.
        Assert.Equal(Math.Min(1360 / view.OnlyLayout().Screen!.Value.Width, 760 / view.OnlyLayout().Screen!.Value.Height), other.Zoom, 9);
        Assert.Equal(1360 * pair1.Rect.X, a.X, 0);
    }
}
