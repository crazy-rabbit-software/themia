using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19602] [S-19603] [S-19604] [S-19613] What a display of a size its view has no layout for shows (a preview made by the
/// fit, <see cref="LayoutFit"/>, held by <see cref="LayoutPreviews"/>), how the first edit saves it, and how a ready-made
/// view is bound to the first display that shows it (<see cref="LayoutSeed"/>). Over real kinds, whose sizing the fit keeps.
/// </summary>
public sealed class LayoutPreviewTests
{
    private static readonly SizeDip Made = new(1920, 1080);

    private static readonly SizeDip Cell = new(76, 86);

    private static readonly WidgetId Clock = new("clock");

    private static ScreenMetrics Display(double width, double height) => new(width, height);

    private static bool Whole(double frac, int lines) => Math.Abs((frac * lines) - Math.Round(frac * lines)) < 1e-6;

    private static void OnLines(FracRect r, GridSpace grid, string what)
    {
        Assert.True(Whole(r.X, grid.Cols) && Whole(r.Right, grid.Cols), $"{what}: x {r.X * grid.Cols:0.###}..{r.Right * grid.Cols:0.###} cells of {grid.Cols}");
        Assert.True(Whole(r.Y, grid.Rows) && Whole(r.Bottom, grid.Rows), $"{what}: y {r.Y * grid.Rows:0.###}..{r.Bottom * grid.Rows:0.###} cells of {grid.Rows}");
    }

    private static WidgetInstance Natural(WidgetId kind, double x, double y, ScreenMetrics screen)
    {
        var widget = WidgetInstance.Create(kind, PlacementPayload.NewSize(kind, ModuleCatalog.Of(kind).Natural.Width, ModuleCatalog.Of(kind).Natural.Height, screen, new PlacementSizes(1)));
        var (cols, rows) = GridGeometry.GridDims(screen);
        widget.Rect = widget.Rect with { X = Math.Round(x * cols) / cols, Y = Math.Round(y * rows) / rows };
        return widget;
    }

    /// <summary>A view saved on 1920 x 1080: two clocks side by side, one alone, a fence, three free icons in a column.</summary>
    private static (ViewState View, WidgetInstance Pair1, WidgetInstance Pair2, WidgetInstance Lone, List<WidgetInstance> Icons) Scene()
    {
        var made = Display(Made.Width, Made.Height);
        var pair1 = Natural(Clock, 0.1, 0.2, made);
        var pair2 = Natural(Clock, pair1.Rect.Right, 0.2, made);
        var lone = Natural(Clock, 0.55, 0.55, made);
        var box = DesktopGrid.IconSize(Cell, made);
        var fence = WidgetInstance.Create(new WidgetId("fence"), FenceCells.Snap(new FracRect(0.6, 0.1, 3 * box.W, 0.25), made, (IHoldsDesktopItems)ModuleCatalog.Of(new WidgetId("fence")).CreateDefault()));
        var icons = Enumerable.Range(0, 3).Select(i =>
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.01, 0.02 + (i * box.H), box.W, box.H));
            ((IDesktopItemConfig)icon.Config).Item = @"C:\Users\a\Desktop\file" + i;
            return icon;
        }).ToList();
        var view = ViewState.Create("v", GridBoxes.Of(Made)).Holding([pair1, pair2, lone, fence, .. icons]);
        return (view, pair1, pair2, lone, icons);
    }

    private static ArrangementMetrics On(double width, double height) => new(Display(width, height), 1, Settled: true);

    private static FracRect[] Boxes(Arrangement layout) => [.. layout.Widgets.Select(w => w.Rect)];

    // ---- [S-19603] the fit ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(2560, 1600)]
    [InlineData(1366, 768)]
    [InlineData(3440, 1440)]
    [InlineData(1080, 1920)]
    public void S19603_a_preview_holds_every_card_fitted_to_its_sizing_on_the_new_grid_touching_cards_still_touching_and_no_new_overlap(double width, double height)
    {
        var (view, pair1, pair2, lone, _) = Scene();
        var saved = Boxes(view.OnlyLayout());
        var previews = new LayoutPreviews();

        var preview = previews.Shown(view, On(width, height), Cell);

        var here = Display(width, height);
        Assert.Equal(GridGeometry.GridDims(here), preview.Grid);
        Assert.DoesNotContain(preview, view.Layouts);
        Assert.Equal(saved, Boxes(view.OnlyLayout()));
        Assert.Equal(view.Widgets.Select(w => w.Id), preview.Widgets.Select(w => w.Id));
        var (p1, p2, l) = (preview.Find(pair1.Id)!, preview.Find(pair2.Id)!, preview.Find(lone.Id)!);
        foreach (var card in new[] { p1, p2, l })
        {
            OnLines(card.Rect, preview.Grid, card.Id);
            Assert.Equal(card.Rect, SizeFit.Shown(card.Rect, SizeFit.Limits(card, here, 1), here));
            Assert.True(card.Rect.X >= -1e-9 && card.Rect.Y >= -1e-9 && card.Rect.Right <= 1 + 1e-9 && card.Rect.Bottom <= 1 + 1e-9, $"{card.Id} in reach");
        }

        Assert.Equal(p1.Rect.Right, p2.Rect.X, 9);
        Assert.Equal(p1.Rect.Y, p2.Rect.Y, 9);
        var cards = preview.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
        for (var i = 0; i < cards.Count; i++)
        {
            for (var j = i + 1; j < cards.Count; j++)
            {
                var was = (view.OnlyLayout().Find(cards[i].Id)!.Rect, view.OnlyLayout().Find(cards[j].Id)!.Rect);
                Assert.False(Lattice.Overlaps(cards[i].Rect, cards[j].Rect) && !Lattice.Overlaps(was.Item1, was.Item2), $"{cards[i].Id} and {cards[j].Id} overlap");
            }
        }
    }

    [Fact]
    public void S19603_the_free_icons_keep_their_column_on_whole_cells_of_the_new_grid()
    {
        var (view, _, _, _, icons) = Scene();

        var preview = new LayoutPreviews().Shown(view, On(2560, 1600), Cell);

        var box = DesktopGrid.IconSize(Cell, Display(2560, 1600));
        var shown = icons.Select(i => preview.Find(i.Id)!).ToList();
        foreach (var icon in shown)
        {
            OnLines(icon.Rect, preview.Grid, icon.Id);
            Assert.Equal((box.W, box.H), (icon.Rect.W, icon.Rect.H));
        }

        Assert.Equal(shown[0].Rect.X, shown[2].Rect.X, 9);
        Assert.Equal(shown[0].Rect.Bottom, shown[1].Rect.Y, 9);
    }

    [Fact]
    public void S19603_a_display_of_the_saved_grid_shows_the_saved_layout_itself()
    {
        var (view, _, _, _, _) = Scene();
        var previews = new LayoutPreviews();

        // 1925 x 1085 is 192 x 108 whole cells: the grid of 1920 x 1080.
        Assert.Same(view.OnlyLayout(), previews.Shown(view, On(1925, 1085), Cell));
        Assert.Empty(previews.Held);
    }

    [Fact]
    public void S19603_the_fit_is_deterministic_and_a_source_of_the_targets_grid_gives_its_boxes_as_they_are()
    {
        var (view, _, _, _, _) = Scene();
        var a = new LayoutPreviews().Shown(view, On(2560, 1600), Cell);
        var b = new LayoutPreviews().Shown(view, On(2560, 1600), Cell);
        Assert.Equal(Boxes(a), Boxes(b));

        var same = new Arrangement(view);
        same.KeyFrom(view.OnlyLayout().Grid, bound: true);
        LayoutFit.Derive(view.OnlyLayout(), same, Display(Made.Width, Made.Height), 1, Cell);
        Assert.Equal(Boxes(view.OnlyLayout()), Boxes(same));
    }

    // ---- [S-19603] fences: whole icon boxes are part of the fit ----------------------------------------------------

    /// <summary>The desktop's icon cell at medium icons, text below: what <c>--check layouts</c> runs at.</summary>
    private static readonly SizeDip Medium = DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below);

    /// <summary>A screen of exactly <paramref name="cols"/> x <paramref name="rows"/> cells.</summary>
    private static ScreenMetrics OfGrid(int cols, int rows) => Display(cols * GridGeometry.CellDip, rows * GridGeometry.CellDip);

    private static WidgetInstance At(string kind, GridSpace grid, int col, int row, int cols, int rows)
        => WidgetInstance.Create(new WidgetId(kind), grid.Frac(new Themia.Core.Widgets.CellBox(col, row, cols, rows)));

    private static string Cells(FracRect r, GridSpace grid)
        => $"{r.X * grid.Cols:0.##},{r.Y * grid.Rows:0.##} {r.W * grid.Cols:0.##}x{r.H * grid.Rows:0.##}";

    /// <summary>The preview of <paramref name="view"/>'s one layout on a screen of <paramref name="cols"/> x <paramref name="rows"/> cells, at medium icons.</summary>
    private static Arrangement Preview(ViewState view, int cols, int rows)
        => new LayoutPreviews().Shown(view, new ArrangementMetrics(OfGrid(cols, rows), 1, Settled: true), Medium);

    /// <summary>No two cards of <paramref name="preview"/> overlap that did not in <paramref name="source"/> (icons aside).</summary>
    private static void NoNewOverlap(Arrangement source, Arrangement preview, string what)
    {
        var cards = preview.Widgets.Where(w => w.Config is not IDesktopItemConfig).ToList();
        for (var i = 0; i < cards.Count; i++)
        {
            for (var j = i + 1; j < cards.Count; j++)
            {
                var (a, b) = (FenceCells.Standing(cards[i], preview.Grid), FenceCells.Standing(cards[j], preview.Grid));
                var (was1, was2) = (FenceCells.Standing(source.Find(cards[i].Id)!, source.Grid), FenceCells.Standing(source.Find(cards[j].Id)!, source.Grid));
                Assert.False(Lattice.Overlaps(a, b) && !Lattice.Overlaps(was1, was2),
                    $"{what}: {cards[i].Config.Kind} at {Cells(a, preview.Grid)} and {cards[j].Config.Kind} at {Cells(b, preview.Grid)} overlap on {preview.Grid} (were {Cells(was1, source.Grid)} and {Cells(was2, source.Grid)})");
            }
        }
    }

    /// <summary>Every fence of <paramref name="layout"/> is its title rows and whole icon boxes on its grid.</summary>
    private static void FencesWhole(Arrangement layout, string what)
    {
        var screen = OfGrid(layout.Grid.Cols, layout.Grid.Rows);
        foreach (var fence in layout.Widgets.Where(w => w.Config is IHoldsDesktopItems))
        {
            Assert.True(Lattice.Same(fence.Rect, FenceCells.Snap(fence.Rect, screen, (IHoldsDesktopItems)fence.Config)), $"{what}: the fence at {Cells(fence.Rect, layout.Grid)} is not whole icon boxes on {layout.Grid}");
        }
    }

    [Fact]
    public void S19603_two_fences_apart_on_136x76_do_not_come_to_overlap_on_109x61()
    {
        // The pictures of --check layouts: a saved 136 x 76 layout with two fences four rows apart.
        var grid = new GridSpace(136, 76);
        var upper = At("fence", grid, 84, 12, 24, 23);
        var lower = At("fence", grid, 99, 39, 32, 33);
        var view = ViewState.Create("v", grid).Holding([upper, lower]);

        var preview = Preview(view, 109, 61);

        NoNewOverlap(view.OnlyLayout(), preview, "136x76 to 109x61");
        FencesWhole(preview, "109x61");
    }

    [Theory]
    [InlineData(109, 61, true)]
    [InlineData(109, 61, false)]
    [InlineData(192, 108, true)]
    [InlineData(192, 108, false)]
    [InlineData(153, 86, true)]
    [InlineData(153, 86, false)]
    public void S19603_a_card_touching_a_fences_foot_or_side_keeps_that_edge_shared_or_apart_never_crossed(int cols, int rows, bool foot)
    {
        var grid = new GridSpace(136, 76);
        // An open fence of 3 x 2 icon boxes (8 x 10 cells each at medium) under its 3 title rows, and a clock at its foot or its right side.
        var fence = At("fence", grid, 40, 10, 24, 23);
        var made = OfGrid(136, 76);
        var clock = Natural(Clock, 0, 0, made);
        clock.Rect = foot ? clock.Rect with { X = fence.Rect.X + (4 / 136.0), Y = fence.Rect.Bottom } : clock.Rect with { X = fence.Rect.Right, Y = fence.Rect.Y + (5 / 76.0) };
        var view = ViewState.Create("v", grid).Holding([fence, clock]);

        var preview = Preview(view, cols, rows);

        var (f, c) = (preview.Find(fence.Id)!.Rect, preview.Find(clock.Id)!.Rect);
        var what = $"136x76 to {cols}x{rows}: fence {Cells(f, preview.Grid)}, clock {Cells(c, preview.Grid)}";
        Assert.True(foot ? c.Y >= f.Bottom - 1e-9 : c.X >= f.Right - 1e-9, $"{what}: the edge they shared is crossed");
        NoNewOverlap(view.OnlyLayout(), preview, what);
        FencesWhole(preview, what);
    }

    /// <summary>
    /// Fixed layouts of fences and cards on <paramref name="grid"/>: touching (a fence's foot and side, two fences side by side),
    /// near (a cell or a few rows apart), far, and hung over the left and right edges.
    /// </summary>
    private static ViewState Sweep(GridSpace grid, int which)
    {
        var made = OfGrid(grid.Cols, grid.Rows);
        WidgetInstance Card(int col, int row)
        {
            var w = Natural(Clock, 0, 0, made);
            w.Rect = w.Rect with { X = grid.X(col), Y = grid.Y(row) };
            return w;
        }

        List<WidgetInstance> widgets = which switch
        {
            // Two fences a few rows apart, a clock at the first one's foot, a fence beside the second one.
            0 => [At("fence", grid, 20, 8, 24, 23), Card(22, 31), At("fence", grid, 30, 46, 32, 33), At("fence", grid, 62, 46, 24, 23)],
            // A fence a cell from a clock at its right, another far away, a clock flush under it.
            1 => [At("fence", grid, 4, 4, 32, 33), Card(37, 6), At("fence", grid, grid.Cols - 40, grid.Rows - 45, 24, 23), Card(grid.Cols - 40, grid.Rows - 22)],
            // Hung over the left and the right edge, a fence touching a clock's foot, two fences one row apart.
            2 => [At("fence", grid, -6, 10, 24, 33), Card(30, 2), At("fence", grid, 30, 2 + 13, 24, 23), At("fence", grid, 30, 2 + 13 + 24, 24, 23), At("fence", grid, grid.Cols - 18, 20, 24, 23)],
            // Many small fences in a row, a cell apart, with clocks touching under each.
            _ => [.. Enumerable.Range(0, 4).SelectMany(k => new[] { At("fence", grid, 4 + (k * 25), 6, 24, 13), Card(4 + (k * 25), 19) })],
        };
        return ViewState.Create("v", grid).Holding(widgets);
    }

    [Theory]
    [InlineData(136, 76)]
    [InlineData(192, 108)]
    public void S19603_fences_and_cards_derived_to_every_common_grid_open_no_overlap_stand_on_whole_cells_and_come_out_the_same_twice(int cols, int rows)
    {
        var grid = new GridSpace(cols, rows);
        foreach (var which in Enumerable.Range(0, 4))
        {
            foreach (var (tc, tr) in new[] { (192, 108), (153, 86), (136, 76), (109, 61), (344, 144) })
            {
                if ((tc, tr) == (cols, rows))
                {
                    continue;
                }

                var view = Sweep(grid, which);
                var preview = Preview(view, tc, tr);
                var what = $"layout {which} of {grid} to {tc}x{tr}";
                NoNewOverlap(view.OnlyLayout(), preview, what);
                FencesWhole(preview, what);
                foreach (var w in preview.Widgets)
                {
                    OnLines(w.Rect, preview.Grid, $"{what}: {w.Config.Kind}");
                }

                Assert.Equal(Boxes(preview), Boxes(Preview(view, tc, tr)));
            }
        }
    }

    // ---- [S-19603] the source ------------------------------------------------------------------------------------

    private static Arrangement AddLayout(ViewState view, GridSpace grid)
    {
        var layout = new Arrangement(view);
        layout.Bind(grid);
        foreach (var placed in view.Layouts[0].Widgets)
        {
            layout.Place(new WidgetInstance(placed.Widget) { Rect = placed.Rect });
        }

        view.AddLayout(layout);
        return layout;
    }

    [Fact]
    public void S19603_the_source_is_the_same_shape_first_then_the_closest_size_then_the_earliest()
    {
        var view = ViewState.Create("v", new GridSpace(192, 108));
        var wide = AddLayout(view, new GridSpace(344, 144));
        var big = AddLayout(view, new GridSpace(256, 144));
        var twin = AddLayout(view, new GridSpace(256, 144));
        twin.Bind(new GridSpace(128, 72));

        // 16:9: the two of that shape, the closest in area (128 x 72 to 136 x 76).
        Assert.Same(twin, LayoutPreviews.Source(view, new GridSpace(136, 76)));
        // 16:10, no layout of that shape: the closest area (192 x 108 = 20736 to 160 x 100 = 16000).
        Assert.Same(view.Layouts[0], LayoutPreviews.Source(view, new GridSpace(160, 100)));
        // 21:9: its own shape beats a closer area.
        Assert.Same(wide, LayoutPreviews.Source(view, new GridSpace(172, 72)));
        // Two equally near: the earliest.
        var tie = ViewState.Create("t", new GridSpace(100, 100));
        AddLayout(tie, new GridSpace(400, 100));
        Assert.Same(tie.Layouts[0], LayoutPreviews.Source(tie, new GridSpace(200, 100)));
        _ = big;
    }

    /// <summary>
    /// A view saved on a 256 x 144 grid (2560 x 1440): a clock flush with the right edge, two touching clocks flush with
    /// the foot, and a clock hung five cells over the left edge.
    /// </summary>
    private static (ViewState View, WidgetInstance Right, WidgetInstance Foot1, WidgetInstance Foot2, WidgetInstance Hung) Edges()
    {
        var made = Display(2560, 1440);
        var right = Natural(Clock, 0, 0.3, made);
        right.Rect = right.Rect with { X = 1 - right.Rect.W };
        var foot1 = Natural(Clock, 0.3, 0, made);
        foot1.Rect = foot1.Rect with { Y = 1 - foot1.Rect.H };
        var foot2 = Natural(Clock, 0, 0, made);
        foot2.Rect = foot2.Rect with { X = foot1.Rect.Right, Y = 1 - foot2.Rect.H };
        var hung = Natural(Clock, 0, 0.1, made);
        hung.Rect = hung.Rect with { X = -5 / 256.0 };
        var view = ViewState.Create("v", new GridSpace(256, 144)).Holding([right, foot1, foot2, hung]);
        return (view, right, foot1, foot2, hung);
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1366, 768)]
    [InlineData(1280, 720)]
    public void S19603_a_block_that_stood_on_the_screen_stays_wholly_on_it_and_one_hung_over_an_edge_hangs_by_the_same_cells(double width, double height)
    {
        var (view, right, foot1, foot2, hung) = Edges();
        var here = Display(width, height);

        var preview = new LayoutPreviews().Shown(view, On(width, height), Cell);

        var area = here.GridArea;
        foreach (var card in new[] { right, foot1, foot2 }.Select(w => preview.Find(w.Id)!))
        {
            OnLines(card.Rect, preview.Grid, card.Id);
            Assert.True(card.Rect.X >= area.X - 1e-9 && card.Rect.Y >= area.Y - 1e-9 && card.Rect.Right <= area.Right + 1e-9 && card.Rect.Bottom <= area.Bottom + 1e-9,
                $"{card.Id} at {card.Rect.X * preview.Grid.Cols:0.##},{card.Rect.Y * preview.Grid.Rows:0.##} {card.Rect.W * preview.Grid.Cols:0.##}x{card.Rect.H * preview.Grid.Rows:0.##} cells is not inside {preview.Grid}");
        }

        var (f1, f2) = (preview.Find(foot1.Id)!.Rect, preview.Find(foot2.Id)!.Rect);
        Assert.Equal(f1.Right, f2.X, 9);
        var h = preview.Find(hung.Id)!.Rect;
        OnLines(h, preview.Grid, hung.Id);
        Assert.Equal(-5, (h.X - area.X) * preview.Grid.Cols, 6);

        var cards = preview.Widgets.ToList();
        for (var i = 0; i < cards.Count; i++)
        {
            for (var j = i + 1; j < cards.Count; j++)
            {
                Assert.False(Lattice.Overlaps(cards[i].Rect, cards[j].Rect), $"{cards[i].Id} and {cards[j].Id} overlap");
            }
        }
    }

    // ---- [S-19602] held, shared, refreshed in place --------------------------------------------------------------

    [Fact]
    public void S19602_displays_of_one_size_share_one_preview_and_a_refresh_keeps_its_placements_with_new_boxes()
    {
        var (view, pair1, _, _, _) = Scene();
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, On(2560, 1600), Cell);
        Assert.Same(preview, previews.Shown(view, On(2565, 1605), Cell));
        var placed = preview.Find(pair1.Id)!;
        var was = placed.Rect;

        view.OnlyLayout().Find(pair1.Id)!.Rect = view.OnlyLayout().Find(pair1.Id)!.Rect with { Y = 0.5 };
        previews.Refresh(state, _ => On(2560, 1600), Cell);

        Assert.Same(placed, preview.Find(pair1.Id));
        Assert.NotEqual(was, placed.Rect);
        Assert.Same(preview, previews.Shown(view, On(2560, 1600), Cell));
    }

    [Fact]
    public void S19602_a_refresh_follows_the_views_widgets_and_drops_the_preview_of_a_view_gone_or_shown_nowhere()
    {
        var (view, _, _, _, _) = Scene();
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, On(2560, 1600), Cell);

        var added = Natural(Clock, 0.4, 0.8, Display(Made.Width, Made.Height));
        view.Add(added);
        view.Remove(view.Widgets[0].Id);
        previews.Refresh(state, _ => On(2560, 1600), Cell);
        Assert.Equal(view.Widgets.Select(w => w.Id), preview.Widgets.Select(w => w.Id));
        Assert.Empty(view.CheckInvariants());

        previews.Refresh(state, _ => null, Cell);
        Assert.Empty(previews.Held);

        previews.Shown(view, On(2560, 1600), Cell);
        state.Views.Clear();
        previews.Refresh(state, _ => On(2560, 1600), Cell);
        Assert.Empty(previews.Held);
    }

    // ---- [S-19604] adopted by the first edit ---------------------------------------------------------------------

    [Fact]
    public void S19604_adopted_the_preview_object_is_the_views_layout_and_a_change_that_threw_takes_it_back()
    {
        var (view, pair1, _, _, _) = Scene();
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, On(2560, 1600), Cell);
        var placed = preview.Find(pair1.Id)!;

        Assert.Same(preview, previews.Adopt(preview));
        Assert.Same(preview, view.Layouts[1]);
        Assert.Same(placed, view.Layouts[1].Find(pair1.Id));
        Assert.False(previews.IsPreview(preview));
        Assert.Empty(view.CheckInvariants());

        // The change threw and the state was put back as it was (the writer's restore), so the preview is a preview again.
        view.Arrange([.. view.Widgets], [view.Layouts[0]]);
        previews.Settle(written: false);
        Assert.Same(preview, previews.Shown(view, On(2560, 1600), Cell));

        previews.Adopt(preview);
        previews.Settle(written: true);
        Assert.Same(preview, previews.Shown(view, On(2560, 1600), Cell));
        Assert.Empty(previews.Held);
    }

    [Fact]
    public void S19604_a_preview_moved_without_its_adoption_is_named()
    {
        var (view, pair1, _, _, _) = Scene();
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, On(2560, 1600), Cell);
        var marks = previews.Marks();
        Assert.Empty(previews.Moved(marks));

        preview.Find(pair1.Id)!.Rect = preview.Find(pair1.Id)!.Rect with { X = 0.7 };

        Assert.Equal("view 'v' preview 256 x 160", Assert.Single(previews.Moved(marks)));
    }

    // ---- [S-19613] the seed --------------------------------------------------------------------------------------

    private static SurfaceMetrics Surface(string view, double width, double height, bool settled = true, bool primary = false)
        => new(view, Display(width, height), 1, settled) { Primary = primary };

    [Fact]
    public void S19613_a_design_is_bound_by_the_settled_display_that_shows_it_the_primary_first_and_waited_for()
    {
        Assert.Equal(2560, LayoutSeed.Of("v", [Surface("v", 1366, 768), Surface("v", 2560, 1440, primary: true)])!.Value.Screen.Display.Width);
        Assert.Null(LayoutSeed.Of("v", [Surface("v", 1366, 768), Surface("v", 2560, 1440, settled: false, primary: true)]));
        Assert.Equal(1366, LayoutSeed.Of("v", [Surface("w", 2560, 1440, primary: true), Surface("v", 1366, 768, settled: false), Surface("v", 1366, 768)])!.Value.Screen.Display.Width);
        Assert.Null(LayoutSeed.Of("v", [Surface("w", 2560, 1440, primary: true)]));
    }

    [Fact]
    public void S19613_bound_the_design_is_the_views_one_layout_of_that_grid_fitted_and_its_placements_the_same_objects()
    {
        var view = ViewState.Create("v");
        var design = view.OnlyLayout();
        var screen = Display(Arrangement.DesignGrid.Cols * GridGeometry.CellDip, Arrangement.DesignGrid.Rows * GridGeometry.CellDip);
        var a = Natural(Clock, 0.1, 0.1, screen);
        var b = Natural(Clock, a.Rect.Right, 0.1, screen);
        view.AddRange([a, b]);
        var state = new AppState { Views = [view], ActiveViewId = view.Id };
        IReadOnlyList<SurfaceMetrics> surfaces = [Surface(view.Id, 1366, 768, primary: true)];
        Assert.True(LayoutSeed.Waits(state, surfaces));

        var bound = Assert.Single(LayoutSeed.Bind(state, surfaces, Cell));

        Assert.Equal(new GridSpace(136, 76), bound.Grid);
        Assert.Same(design, view.OnlyLayout());
        Assert.True(design.Bound);
        Assert.Equal(new GridSpace(136, 76), design.Grid);
        Assert.Same(a, design.Find(a.Id));
        OnLines(a.Rect, design.Grid, "a");
        Assert.Equal(a.Rect.Right, b.Rect.X, 9);
        Assert.False(LayoutSeed.Waits(state, surfaces));
        Assert.Empty(LayoutSeed.Bind(state, surfaces, Cell));
    }

    [Fact]
    public void S19613_a_design_bound_to_its_own_grid_keeps_its_boxes()
    {
        var view = ViewState.Create("v");
        var screen = Display(Arrangement.DesignGrid.Cols * GridGeometry.CellDip, Arrangement.DesignGrid.Rows * GridGeometry.CellDip);
        view.Add(Natural(Clock, 0.3, 0.3, screen));
        var was = Boxes(view.OnlyLayout());

        LayoutFit.Bind(view.OnlyLayout(), screen, 1, Cell);

        Assert.Equal(was, Boxes(view.OnlyLayout()));
        Assert.Equal(Arrangement.DesignGrid, view.OnlyLayout().Grid);
        Assert.True(view.OnlyLayout().Bound);
    }
}
