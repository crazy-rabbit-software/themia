using Themia.Core.Geometry;
using Themia.Core.Model;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-855] [S-19100]..[S-19104] Taskbars on any side, and one view on two displays whose taskbars are on different sides
/// (owner, 2026-11-20: "when i show the same view on two screens it calculates the center without the taskbar this leads
/// to hidden widgets on both screens. (happens on left and right taskbars like i have it.)"; 2026-12-12: "the layout is
/// only for the area that is actually visible on the display. without the sidebar included. right now on both sides there
/// has to be a space", "never stretch the layout though or change the grid resolution. the location of the widgets need
/// to be stable in every circumstance."). His displays: two 2560 × 1440 panels at 150 % (1706.7 × 960 DIPs, a layout of
/// 1700 × 960 in whole cells, [S-19621]), the taskbar 48 DIPs (72 pixels) wide on the left of one and on the right of the other. Each display begins the one
/// layout at the corner of its own visible desktop. [S-6608] A gesture still takes a widget over a taskbar's edge,
/// keeping the visible minimum (owner, 2026-11-21: "the widgets should be able to go over the screen"); a placement
/// lands clear of every taskbar; a stored place is never rewritten for one.
/// </summary>
public sealed class TaskbarSidesTests
{
    private sealed class Card : WidgetConfig
    {
        public override WidgetConfig Clone() => new Card();
    }

    private static readonly DeviceRect Monitor = new(0, 0, 2560, 1440);

    /// <summary>The taskbar's width as a fraction of the panel's.</summary>
    private const double T = 72.0 / 2560;

    /// <summary>
    /// [S-19621] The visible desktop's far edge as a fraction of the layout: 1658.67 DIPs of a layout of 1700 (the panel's
    /// 1706.67 DIPs in whole cells of 10; until 2026-12-16 the layout was the panel's DIPs and this 1 - T).
    /// </summary>
    private const double Edge = 2488 / 1.5 / 1700;

    private const double Eps = 1e-9;

    private static ScreenMetrics Screen(DeviceRect work) => GridGeometry.DisplayScreen(Monitor, work, 1.5);

    private static readonly ScreenMetrics LeftBar = Screen(new DeviceRect(72, 0, 2488, 1440));
    private static readonly ScreenMetrics RightBar = Screen(new DeviceRect(0, 0, 2488, 1440));
    private static readonly ScreenMetrics TopBar = Screen(new DeviceRect(0, 72, 2560, 1368));
    private static readonly ScreenMetrics BottomBar = Screen(new DeviceRect(0, 0, 2560, 1368));
    private static readonly ScreenMetrics AutoHide = Screen(Monitor);

    /// <summary>The view's area on both of the owner's displays, as the host hands it to a gesture on either.</summary>
    private static ScreenMetrics Both(ScreenMetrics on) => GridGeometry.Shared(on, [LeftBar, RightBar]);

    /// <summary>Whether a stored rect is wholly inside a display's own work area.</summary>
    private static bool Inside(FracRect r, ScreenMetrics display)
    {
        var a = display.Allowed;
        return r.X >= a.X - Eps && r.Right <= a.Right + Eps && r.Y >= a.Y - Eps && r.Bottom <= a.Bottom + Eps;
    }

    /// <summary>
    /// [S-11872] Under a DIP past a taskbar's edge is a card's edge put on its whole device pixel (a taskbar's edge is
    /// rarely on a whole DIP: 2488 pixels at 150 % is 1658.67): a pixel's rounding, not a widget under the taskbar.
    /// </summary>
    private const double Rounding = 1;

    /// <summary>Whether a rect, as a display paints it, is wholly on that display's visible desktop (its own DIPs).</summary>
    private static bool OnVisibleDesktop(FracRect r, ScreenMetrics display)
    {
        var painted = GridGeometry.PaintedCell(r, display, 1.5);
        var work = GridGeometry.AllowedDips(display);
        return painted.X >= work.X - Rounding && painted.Right <= work.Right + Rounding && painted.Y >= work.Y - Rounding && painted.Bottom <= work.Bottom + Rounding;
    }

    /// <summary>[S-6608] [S-19624] The visible minimum on <paramref name="s"/> in DIPs: whole cells, at least 32 DIPs.</summary>
    private static (double X, double Y) Keep(ScreenMetrics s) => (GridGeometry.VisibleMinimum(s).X * s.Width, GridGeometry.VisibleMinimum(s).Y * s.Height);

    private static WidgetInstance Widget(string id, FracRect rect) => new() { Id = id, Config = new Card(), Rect = rect };

    /// <summary>
    /// How much of a stored rect a display's work area on the grid holds on each axis, in DIPs: where the visible minimum
    /// is kept ([S-19624], <see cref="ScreenMetrics.GridArea"/>); the work area itself shows up to a cell more.
    /// </summary>
    private static (double X, double Y) Visible(FracRect r, ScreenMetrics display)
    {
        var a = display.GridArea;
        return (
            (Math.Min(r.Right, a.Right) - Math.Max(r.X, a.X)) * display.Width,
            (Math.Min(r.Bottom, a.Bottom) - Math.Max(r.Y, a.Y)) * display.Height);
    }

    // ---- each display begins the layout at the corner of its visible desktop ------------------------------------

    [Fact]
    public void S19100_a_display_begins_the_layout_at_the_corner_of_its_visible_desktop()
    {
        Assert.Equal(new DipPoint(48, 0), LeftBar.Origin);
        Assert.Equal(new DipPoint(0, 48), TopBar.Origin);
        Assert.Equal(default, RightBar.Origin);
        Assert.Equal(default, BottomBar.Origin);
        Assert.Equal(default, AutoHide.Origin);

        // The visible desktop is the allowed area, from the layout's corner.
        Assert.Equal(new FracRect(0, 0, Edge, 1), LeftBar.Allowed);
        Assert.Equal(new FracRect(0, 0, Edge, 1), RightBar.Allowed);
        Assert.Equal(new FracRect(0, 0, 1, 1368.0 / 1440), TopBar.Allowed);
        Assert.Equal(FracRect.Full, AutoHide.Allowed);

        // A bar on the side the work area ends inside the display.
        Assert.Equal(new EdgeHolds(true, false, false, false), LeftBar.Bars);
        Assert.Equal(new EdgeHolds(false, false, true, false), RightBar.Bars);
        Assert.Equal(new EdgeHolds(false, true, false, false), TopBar.Bars);
        Assert.Equal(new EdgeHolds(false, false, false, true), BottomBar.Bars);
    }

    [Fact]
    public void S19100_the_layout_is_never_stretched_and_its_grid_is_the_displays()
    {
        // Owner, 2026-12-12: "never stretch the layout though or change the grid resolution".
        foreach (var display in new[] { LeftBar, RightBar, TopBar, BottomBar })
        {
            Assert.Equal((AutoHide.Width, AutoHide.Height), (display.Width, display.Height));
            Assert.Equal(GridGeometry.GridDims(AutoHide), GridGeometry.GridDims(display));

            var r = new FracRect(0.25, 0.25, 0.2, 0.3);
            var (bare, here) = (GridGeometry.PaintedCell(r, AutoHide, 1.5), GridGeometry.PaintedCell(r, display, 1.5));
            Assert.Equal((bare.Width, bare.Height), (here.Width, here.Height));
            Assert.Equal((bare.X + display.Origin.X, bare.Y + display.Origin.Y), (here.X, here.Y));
        }
    }

    [Fact]
    public void S19100_the_layouts_corner_and_every_painted_edge_are_whole_device_pixels()
    {
        // His dock: 59 pixels at 150 %, 39.33 DIPs.
        var docked = GridGeometry.DisplayScreen(Monitor, new DeviceRect(59, 0, 2501, 1440), 1.5);
        Assert.Equal(59, docked.Origin.X * 1.5, 9);

        foreach (var r in new[] { new FracRect(0, 0, 0.1, 0.1), new FracRect(0.31, 0.47, 0.123, 0.2), new FracRect(0.9, 0.5, 0.0769, 0.25) })
        {
            var cell = GridGeometry.PaintedCell(r, docked, 1.5);
            foreach (var edge in new[] { cell.X, cell.Y, cell.Right, cell.Bottom })
            {
                Assert.Equal(Math.Round(edge * 1.5), edge * 1.5, 6);
            }
        }
    }

    [Fact]
    public void S19101_one_view_fills_two_displays_whose_taskbars_are_on_different_sides_with_no_margin_for_the_others()
    {
        // The regression: with the layout tacked on the whole monitor, both displays kept a taskbar's width free on both sides.
        var shared = Both(LeftBar);
        Assert.Equal(new FracRect(0, 0, Edge, 1), shared.Allowed);
        Assert.Equal(shared.Allowed, Both(RightBar).Allowed);
        Assert.Equal(new EdgeHolds(true, false, true, false), shared.Bars);

        // The origin stays each display's own.
        Assert.Equal(LeftBar.Origin, shared.Origin);
        Assert.Equal(RightBar.Origin, Both(RightBar).Origin);

        // The whole area, as each display paints it, is exactly its visible desktop: flush with the taskbar and the far edge.
        var (onLeft, onRight) = (GridGeometry.PaintedCell(shared.Allowed, Both(LeftBar), 1.5), GridGeometry.PaintedCell(shared.Allowed, Both(RightBar), 1.5));
        Assert.Equal(48, onLeft.X, 6);
        // [S-19621] The far edge is the display's own (1706.67 DIPs), past the layout's whole cells.
        Assert.InRange(onLeft.Right, LeftBar.Display.Width - Rounding, LeftBar.Display.Width + Rounding);
        Assert.Equal(0, onRight.X, 6);
        Assert.InRange(onRight.Right, RightBar.Display.Width - 48 - Rounding, RightBar.Display.Width - 48 + Rounding);

        // Any widget on it is on both visible desktops, the same distance from each one's corner.
        foreach (var r in new[] { new FracRect(0, 0.1, 0.1, 0.12), new FracRect(Edge - 0.1, 0.3, 0.1, 0.12), new FracRect(0.4, 0.5, 0.2, 0.2) })
        {
            Assert.True(OnVisibleDesktop(r, Both(LeftBar)), $"{r} under the left display's taskbar");
            Assert.True(OnVisibleDesktop(r, Both(RightBar)), $"{r} under the right display's taskbar");
            Assert.Equal(GridGeometry.PaintedCell(r, LeftBar, 1.5).X - 48, GridGeometry.PaintedCell(r, RightBar, 1.5).X, 6);
        }
    }

    [Fact]
    public void S19100_a_taskbar_that_hides_or_shows_moves_the_layout_with_the_visible_desktop_and_stores_nothing()
    {
        // Owner, 2026-12-12, asked whether the layout moves with the visible desktop: "Yes, move with it".
        var r = new FracRect(0.1, 0.2, 0.2, 0.2);

        var shown = GridGeometry.PaintedCell(r, LeftBar, 1.5);
        var hidden = GridGeometry.PaintedCell(r, AutoHide, 1.5);

        Assert.Equal(48, shown.X - hidden.X, 6);
        Assert.Equal((hidden.Y, hidden.Width, hidden.Height), (shown.Y, shown.Width, shown.Height));
    }

    [Fact]
    public void S19102_a_point_of_the_display_and_a_place_in_the_layout_are_one_conversion_both_ways()
    {
        var (x, y) = GridGeometry.FractionAt(new DipPoint(48 + 100, 50), LeftBar);
        Assert.Equal((100 / LeftBar.Width, 50 / LeftBar.Height), (x, y));
        Assert.Equal(new DipPoint(148, 50), GridGeometry.PointAt(x, y, LeftBar));

        // The point a card is painted at is the point of its place.
        var r = new FracRect(0.25, 0.5, 0.1, 0.1);
        var painted = GridGeometry.PaintedCell(r, TopBar, 1.5);
        var at = GridGeometry.PointAt(r.X, r.Y, TopBar);
        Assert.InRange(painted.X - at.X, -1, 1);
        Assert.InRange(painted.Y - at.Y, -1, 1);

        var box = GridGeometry.FractionOf(new DipRect(48 + 100, 50, 200, 100), LeftBar);
        Assert.Equal(new FracRect(100 / LeftBar.Width, 50 / LeftBar.Height, 200 / LeftBar.Width, 100 / LeftBar.Height), box);
    }

    [Fact]
    public void S841_S19100_the_allowed_area_in_the_displays_own_dips_is_its_work_area()
    {
        // [S-19621] The work area ends at the display's own edge (1706.67 DIPs), past the layout's whole cells (1700).
        var left = GridGeometry.AllowedDips(LeftBar);
        Assert.Equal((48.0, 0.0), (left.X, left.Y));
        Assert.Equal(LeftBar.Display.Width, left.Right, 6);

        var top = GridGeometry.AllowedDips(TopBar);
        Assert.Equal((0.0, 48.0), (top.X, top.Y));
        Assert.Equal(TopBar.Height, top.Bottom, 6);

        // Counted from the layout's own corner it begins at none.
        Assert.Equal((0.0, 0.0), (GridGeometry.AllowedDips(LeftBar.Local()).X, GridGeometry.AllowedDips(TopBar.Local()).Y));
    }

    // ---- the area a view shown on several displays takes new geometry in ------------------------------------

    [Fact]
    public void S855_a_view_on_two_displays_takes_new_geometry_where_both_visible_desktops_hold_it()
    {
        // A wide taskbar on one, a narrow dock on the other: the smaller extent, from the layout's corner.
        var narrow = GridGeometry.DisplayScreen(Monitor, new DeviceRect(0, 0, 2530, 1440), 1.5);
        var shared = GridGeometry.Shared(narrow, [LeftBar, narrow]);
        Assert.Equal(new FracRect(0, 0, Edge, 1), shared.Allowed);

        Assert.Equal(LeftBar.Allowed, GridGeometry.SharedAllowed([LeftBar.Allowed]));
        Assert.Equal(FracRect.Full, GridGeometry.SharedAllowed([]));

        // A top and a bottom taskbar: each display's own height under or over its taskbar.
        var tall = GridGeometry.Shared(TopBar, [TopBar, BottomBar]);
        Assert.Equal(new FracRect(0, 0, 1, 1368.0 / 1440), tall.Allowed);
        Assert.Equal(new EdgeHolds(false, true, false, true), tall.Bars);
    }

    [Fact]
    public void S855_areas_that_share_nothing_give_the_first_never_an_empty_area()
        => Assert.Equal(new FracRect(0, 0, 0.4, 1), GridGeometry.SharedAllowed([new FracRect(0, 0, 0.4, 1), new FracRect(0.6, 0, 0.4, 1)]));

    [Theory]
    [InlineData(0.995)]
    [InlineData(0.005)]
    public void S855_a_widget_placed_at_either_displays_far_edge_lands_clear_of_both_taskbars(double x)
    {
        foreach (var display in new[] { LeftBar, RightBar })
        {
            var placed = GridGeometry.PlaceAt(x, 0.5, 300, 200, Both(display));

            Assert.True(OnVisibleDesktop(placed, Both(LeftBar)), $"{placed} under the left display's taskbar");
            Assert.True(OnVisibleDesktop(placed, Both(RightBar)), $"{placed} under the right display's taskbar");
        }
    }

    [Fact]
    public void S855_a_placement_is_held_by_a_taskbar_and_still_hangs_over_the_displays_own_edge()
    {
        // The left display alone: its taskbar holds a placement, its right edge is the monitor's own.
        Assert.True(GridGeometry.PlaceAt(0.005, 0.5, 300, 200, LeftBar).X >= -Eps);
        Assert.True(GridGeometry.PlaceAt(0.995, 0.5, 300, 200, LeftBar).Right > Edge);
    }

    [Fact]
    public void S855_placed_at_a_work_areas_centre_a_widget_lands_centred_there()
    {
        foreach (var display in new[] { LeftBar, RightBar })
        {
            var centre = display.Allowed.W / 2;
            var placed = GridGeometry.PlaceAt(centre, 0.5, 300, 200, Both(display));

            // On the grid ([S-06]): within a cell of the visible desktop's centre on that display, not the monitor's.
            var cell = GridGeometry.CellDip;
            var painted = GridGeometry.PaintedCell(placed, display, 1.5);
            var work = GridGeometry.AllowedDips(display);
            Assert.InRange(painted.X + (painted.Width / 2), work.X + (work.Width / 2) - cell, work.X + (work.Width / 2) + cell);
        }
    }

    [Fact]
    public void S6608_S855_a_block_dragged_on_one_display_goes_over_the_other_displays_taskbar_to_the_visible_minimum()
    {
        // Owner, 2026-11-21: "the widgets should be able to go over the screen".
        FracRect[] start = [new(0.6, 0.4, 0.15, 0.2), new(0.75, 0.4, 0.15, 0.2)];
        var screen = Both(LeftBar);

        var delta = BlockGeometry.Move(start, 0.5, 0, screen);
        var right = BlockGeometry.Apply(start[1], delta, screen);

        Assert.True(right.Right > Edge, $"{right} stopped at the taskbar");
        Assert.Equal(Keep(screen).X, Visible(right, screen).X, 6);
        Assert.Equal(0.15, right.X - BlockGeometry.Apply(start[0], delta, screen).X, 9);
    }

    [Fact]
    public void S24500_S855_S19624_a_block_dragged_by_a_taskbars_edge_lands_on_the_nearest_line()
    {
        FracRect[] start = [new(0.6, 0.4, 0.15, 0.2), new(0.75, 0.4, 0.15, 0.2)];
        var screen = Both(LeftBar);

        // The block's right edge 5 DIPs before the right display's taskbar.
        var delta = BlockGeometry.Move(start, Edge - 0.9 - (5 / screen.Width), 0, screen);

        // [S-19624] The taskbar's edge (1658.67 DIPs) is no line: the block stops on line 165 (1650 DIPs: [S-19621] a line
        // every 10 DIPs; until 2026-12-16 line 166 of 171 at 1656.84), the area's edge on the grid.
        Assert.Equal(165.0 / 170, BlockGeometry.Apply(start[1], delta, screen).Right, 9);
        Assert.Equal(165.0 / 170, screen.GridArea.Right, 9);

        // [S-24500] And the next line, over the taskbar's edge, is reached like any other.
        Assert.Equal(166.0 / 170, BlockGeometry.Apply(start[1], BlockGeometry.Move(start, Edge - 0.9 + (3 / screen.Width), 0, screen), screen).Right, 9);
    }

    // ---- a gesture goes over a taskbar's edge as over the monitor's, keeping the visible minimum --------------------

    public static TheoryData<string, ScreenMetrics, FracRect> PushedOntoTaskbars => new()
    {
        { "left", LeftBar, new FracRect(-2, 0.4, 0.15, 0.2) },
        { "right", RightBar, new FracRect(2, 0.4, 0.15, 0.2) },
        { "top", TopBar, new FracRect(0.4, -2, 0.15, 0.2) },
        { "bottom", BottomBar, new FracRect(0.4, 2, 0.15, 0.2) },
    };

    [Theory]
    [MemberData(nameof(PushedOntoTaskbars))]
    public void S6608_S855_a_widget_pushed_onto_a_taskbar_on_any_side_goes_behind_it_keeping_the_visible_minimum(string side, ScreenMetrics screen, FracRect pushed)
    {
        var settled = GridGeometry.Settle(pushed, screen);

        Assert.False(Inside(settled, screen), $"{side}: {settled} stopped at the taskbar");
        var (x, y) = Visible(settled, screen);
        Assert.Equal(side is "left" or "right" ? Keep(screen).X : Keep(screen).Y, side is "left" or "right" ? x : y, 6);
        var snapped = GridGeometry.Snap(pushed, screen);
        Assert.Equal((snapped.W, snapped.H), (settled.W, settled.H));

        // [S-11] [S-855] Placed there instead, it lands wholly clear of the taskbar.
        Assert.True(Inside(GridGeometry.Land(settled, screen), screen), $"{side}: placed under the taskbar");
    }

    [Fact]
    public void S855_S6608_over_the_edge_still_hangs_a_widget_over_the_monitors_own_edge()
    {
        // A bottom taskbar: the top, left and right are the monitor's edges.
        var settled = GridGeometry.Settle(new FracRect(0.4, -2, 0.15, 0.2), BottomBar);
        Assert.Equal(GridGeometry.VisibleMinimum(BottomBar).Y - settled.H, settled.Y, 9);

        // An auto-hidden taskbar reserves nothing: every edge is the monitor's.
        Assert.True(GridGeometry.Strips(AutoHide).None);
        Assert.True(GridGeometry.Settle(new FracRect(0.4, 2, 0.15, 0.2), AutoHide).Bottom > 1);
    }

    [Fact]
    public void S6608_S855_a_resized_edge_passes_a_taskbars_edge_as_the_monitors()
    {
        var start = new FracRect(0.4, 0.4, 0.2, 0.2);

        var overBar = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Left, -0.6, 0, LeftBar), LeftBar, ResizeHandle.Left);
        Assert.True(overBar.X < 0, $"{overBar} stopped at the taskbar");
        Assert.Equal(start.Right, overBar.Right, 12);

        var overEdge = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Right, 0.8, 0, LeftBar), LeftBar, ResizeHandle.Right);
        Assert.True(overEdge.Right > 1);
    }

    // ---- a stored place is never rewritten for a taskbar; only what would be lost slides back ----------------------

    /// <summary>
    /// The owner's view: flush with the layout's left, flush with its right on both displays, a joined pair, a clock in
    /// the middle, and two the area does not hold whole: one flush with a bare monitor's right edge (laid where no
    /// taskbar was) and one the user hung over the left.
    /// </summary>
    private static AppState Owners()
    {
        var state = new AppState();

        // Bound to the displays' grid ([S-19602]: a display shows the view's layout of its own size).
        var view = ViewState.Create("Home", GridGeometry.GridDims(LeftBar));
        view.Id = "home";
        view.AddRange(
        [
            Widget("flush-left", new FracRect(0, 0.10, 0.1, 0.12)),
            Widget("flush-right", new FracRect(0.9 - T, 0.30, 0.1, 0.12)),
            Widget("pair-a", new FracRect(0.5, 0.55, 0.1, 0.12)),
            Widget("pair-b", new FracRect(0.6, 0.55, 0.1, 0.12)),
            Widget("centred", new FracRect((Edge - 0.1) / 2, 0.75, 0.1, 0.12)),
            Widget("past-the-right", new FracRect(0.9, 0.10, 0.1, 0.12)),
            Widget("hung-over-left", new FracRect(-0.03, 0.4, 0.1, 0.12)),
        ]);
        state.Views.Add(view);
        return state;
    }

    private static IReadOnlyList<SurfaceMetrics> OwnersDisplays(bool settled = true)
        => [new SurfaceMetrics("home", LeftBar, 1, settled), new SurfaceMetrics("home", RightBar, 1, Settled: true)];

    [Fact]
    public void S19104_no_stored_place_is_rewritten_for_a_taskbar()
    {
        // Owner, 2026-12-12: "the location of the widgets need to be stable in every circumstance."
        var state = Owners();
        var before = state.Views[0].Design.Widgets.Select(w => w.Rect).ToList();

        Assert.Equal(0, WorkAreaSettle.Apply(state, OwnersDisplays(), (_, _) => true));

        // Shown on one display alone, on a bare one, under a top taskbar: the same.
        foreach (var display in new[] { LeftBar, RightBar, AutoHide, TopBar, BottomBar })
        {
            Assert.Equal(0, WorkAreaSettle.Apply(state, [new SurfaceMetrics("home", display, 1, true)], (_, _) => true));
        }

        Assert.Equal(before, state.Views[0].Design.Widgets.Select(w => w.Rect).ToList());
    }

    [Fact]
    public void S19104_a_taskbar_that_grew_leaves_what_it_now_covers_where_it_is()
    {
        var state = new AppState();
        var view = ViewState.Create("Home");
        view.Id = "home";
        var flush = new FracRect(0.3, (1392.0 / 1440) - 0.1, 0.2, 0.1);
        var hung = new FracRect(0.6, 0.9, 0.2, 0.1);
        view.AddRange([Widget("flush", flush), Widget("hung", hung)]);
        state.Views.Add(view);

        // The taskbar grew from 48 to 72 pixels.
        Assert.Equal(0, WorkAreaSettle.Apply(state, [new SurfaceMetrics("home", BottomBar, 1, true)], (_, _) => true));

        Assert.Equal(flush, view.Design.Widgets[0].Rect);
        Assert.Equal(hung, view.Design.Widgets[1].Rect);
    }

    [Fact]
    public void S6608_S855_one_wholly_behind_a_taskbar_slides_out_only_to_the_visible_minimum()
    {
        var state = Owners();
        var view = state.Views[0];
        view.Add(Widget("hidden", new FracRect(-0.08, 0.5, 0.06, 0.1)));
        var others = view.Design.Widgets.Where(w => w.Id != "hidden").Select(w => w.Rect).ToList();

        Assert.Equal(1, WorkAreaSettle.Apply(state, OwnersDisplays(), (_, _) => true));

        var r = view.Design.Find("hidden")!.Rect;
        Assert.Equal(Keep(Both(LeftBar)).X, Visible(r, Both(LeftBar)).X, 6);
        Assert.True(r.X < 0, "pulled wholly clear: only the visible minimum is the settle's");
        Assert.Equal((0.06, 0.5), (r.W, r.Y));
        Assert.Equal(others, view.Design.Widgets.Where(w => w.Id != "hidden").Select(w => w.Rect).ToList());
    }

    [Fact]
    public void S855_S854_a_view_one_of_whose_displays_has_not_settled_waits()
    {
        var state = Owners();
        state.Views[0].Add(Widget("hidden", new FracRect(-0.08, 0.5, 0.06, 0.1)));
        var before = state.Views[0].Design.Widgets.Select(w => w.Rect).ToList();

        Assert.Equal(0, WorkAreaSettle.Apply(state, OwnersDisplays(settled: false), (_, _) => true));
        Assert.Equal(before, state.Views[0].Design.Widgets.Select(w => w.Rect).ToList());
    }

    [Fact]
    public void S855_S11887_desktop_icons_are_left_to_their_own_settle()
    {
        var state = Owners();
        var icon = new WidgetInstance { Id = "icon", Config = new DeskIconFake { Item = @"C:\Users\a\Desktop\a.txt" }, Rect = new FracRect(-0.08, 0.9, 0.04, 0.08) };
        state.Views[0].Add(icon);

        Assert.Equal(0, WorkAreaSettle.Apply(state, OwnersDisplays(), (_, _) => true));

        Assert.Equal(new FracRect(-0.08, 0.9, 0.04, 0.08), icon.Rect);
    }
}
