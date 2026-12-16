using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19620] Nothing stands off the grid (owner, 2026-12-16: "i noticed that sometimes the grid or the widgets slightly
/// move a few pixels and are not aligned with the grid anymore. i dont know why, but it should not happen."). Every rule
/// that writes a stored box runs here on the owner's setup: two 3840 x 2160 displays at 150 % (2560 x 1440 DIPs, a grid of
/// 256 x 144 cells of exactly 10 DIPs), his dock 59 pixels wide (39.33 DIPs) on the right of one and the left of the
/// other, Windows' taskbar 72 pixels (48 DIPs) at the foot. His visible desktop is 2520.67 x 1392 DIPs: neither edge is
/// a grid line (2520 and 1390 are). Every stored box must be whole cells of its view's grid after each operation, and
/// every painter must give a grid line and a card's edge on it the same device pixel.
/// </summary>
public sealed class OffTheGridTests
{
    private const double Scale = 1.5;

    private static readonly DeviceRect Monitor = new(0, 0, 3840, 2160);

    private static ScreenMetrics Screen(DeviceRect work) => GridGeometry.DisplayScreen(Monitor, work, Scale);

    /// <summary>His display with the dock on the right and the taskbar at the foot.</summary>
    private static readonly ScreenMetrics DockRight = Screen(new DeviceRect(0, 0, 3781, 2088));

    /// <summary>His other display: the dock on the left (the layout begins 39.33 DIPs in), the taskbar at the foot.</summary>
    private static readonly ScreenMetrics DockLeft = Screen(new DeviceRect(59, 0, 3781, 2088));

    /// <summary>Either display with the dock hidden: the taskbar alone.</summary>
    private static readonly ScreenMetrics DockHidden = Screen(new DeviceRect(0, 0, 3840, 2088));

    /// <summary>Nothing reserved (dock hidden, taskbar set to hide): every edge the monitor's own.</summary>
    private static readonly ScreenMetrics Bare = Screen(Monitor);

    private static ScreenMetrics Named(string name) => name switch
    {
        nameof(DockRight) => DockRight,
        nameof(DockLeft) => DockLeft,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static TheoryData<string> Docks => [nameof(DockRight), nameof(DockLeft)];

    /// <summary>A box in DIPs of his layout (2560 x 1440) as the fraction it is stored as.</summary>
    private static FracRect Dips(double x, double y, double w, double h) => new(x / 2560, y / 1440, w / 2560, h / 1440);

    private static bool OnLine(double frac, int lines) => Math.Abs((frac * lines) - Math.Round(frac * lines)) < 1e-6;

    private static string InDips(FracRect r, ScreenMetrics s)
        => FormattableString.Invariant($"{r.X * s.Width:0.###},{r.Y * s.Height:0.###} {r.W * s.Width:0.###} x {r.H * s.Height:0.###} DIPs");

    /// <summary>[S-19620] Every edge of <paramref name="r"/> on a line of <paramref name="screen"/>'s grid.</summary>
    private static void OnGrid(FracRect r, ScreenMetrics screen)
    {
        var (cols, rows) = GridGeometry.GridDims(screen);
        Assert.True(
            OnLine(r.X, cols) && OnLine(r.Right, cols) && OnLine(r.Y, rows) && OnLine(r.Bottom, rows),
            $"off the {cols} x {rows} grid: {InDips(r, screen)}");
    }

    // ---- writers: every stored box whole cells -------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Docks))]
    public void S19620_a_drag_ending_by_the_visible_desktops_right_edge_lands_on_the_grid_not_flush_on_it(string display)
    {
        // [S-6609] magnet: the right edge dragged 3 DIPs past the visible desktop's right edge (2520.67) lands flush on it,
        // its left edge at 2320.67. On the dock-left display that edge is the monitor's own (2560 - 39.33).
        var screen = Named(display);
        var raw = new FracRect(screen.Allowed.Right + (3.0 / 2560) - (200.0 / 2560), 500.0 / 1440, 200.0 / 2560, 100.0 / 1440);

        OnGrid(GridGeometry.Settle(raw, screen), screen);
    }

    [Fact]
    public void S19620_a_resized_edge_ending_by_the_docks_edge_lands_on_the_grid()
    {
        // [S-6609] on a resize: the right edge of a box at 2300..2500 dragged to 2523 lands flush on 2520.67.
        var start = Dips(2300, 500, 200, 100);
        var resized = GridGeometry.Resize(start, ResizeHandle.Right, 23.0 / 2560, 0, DockRight);

        OnGrid(GridGeometry.Settle(resized, DockRight, ResizeHandle.Right), DockRight);
    }

    [Fact]
    public void S19620_a_block_dragged_onto_the_taskbars_top_lands_on_the_grid()
    {
        // [S-6609] on a block: its foot dragged from 1300 to 1395, 3 DIPs past the taskbar's top (1392), lands flush on it:
        // every member 2 DIPs (3 pixels) off its row lines.
        FracRect[] start = [Dips(1000, 1200, 200, 100), Dips(1200, 1200, 100, 100)];
        var delta = BlockGeometry.Move(start, 0, 95.0 / 1440, DockRight);

        foreach (var r in start)
        {
            OnGrid(BlockGeometry.Apply(r, delta, DockRight), DockRight);
        }
    }

    [Fact]
    public void S19620_a_widget_pushed_past_the_monitors_edge_stops_at_the_visible_minimum_on_the_grid()
    {
        // [S-6608] the visible minimum is 32 DIPs, no whole number of 10-DIP cells: a 200-DIP card pushed far over the
        // left edge stops at -168. Nothing reserved here: the monitor's own edge does it.
        OnGrid(GridGeometry.Settle(Dips(-1000, 500, 200, 100), Bare), Bare);
    }

    [Fact]
    public void S19620_a_block_pushed_past_the_monitors_edge_stops_at_the_visible_minimum_on_the_grid()
    {
        FracRect[] start = [Dips(400, 500, 200, 100)];
        var delta = BlockGeometry.Move(start, -1500.0 / 2560, 0, Bare);

        OnGrid(BlockGeometry.Apply(start[0], delta, Bare), Bare);
    }

    [Fact]
    public void S19620_an_arrow_key_a_cell_at_a_time_stops_at_the_visible_minimum_on_the_grid()
    {
        // At -160 the card shows 40 DIPs; one cell more would leave 30, so the key stops it at -168.
        var moved = KeyboardNudge.Move([Dips(-160, 500, 200, 100)], NudgeDirection.Left, NudgeStep.Cell, Bare);

        OnGrid(moved[0], Bare);
    }

    [Fact]
    public void S19620_a_widget_placed_by_the_taskbar_lands_clear_of_it_on_the_grid()
    {
        // [S-11] [S-855] a placement lands wholly clear of the taskbar: dropped low, a 100-DIP card's foot is held at 1392,
        // its top at 1292.
        OnGrid(GridGeometry.PlaceAt(0.5, 1420.0 / 1440, 200, 100, DockRight), DockRight);
    }

    [Fact]
    public void S19620_a_widget_placed_by_the_dock_lands_clear_of_it_on_the_grid()
    {
        OnGrid(GridGeometry.PlaceAt(2540.0 / 2560, 0.5, 200, 100, DockRight), DockRight);
    }

    [Fact]
    public void S19620_a_block_placed_by_the_taskbar_lands_clear_of_it_on_the_grid()
    {
        // [S-855] a paste, a ready-made group, a gallery drop: BlockGeometry.PlaceAt, then each member landed.
        FracRect[] rects = [Dips(0, 0, 200, 100), Dips(200, 0, 100, 100)];
        var delta = BlockGeometry.PlaceAt(rects, BlockGeometry.Bounds(rects), 0.5, 1420.0 / 1440, DockRight);

        foreach (var r in rects)
        {
            OnGrid(BlockGeometry.Land(r, delta, DockRight), DockRight);
        }
    }

    [Fact]
    public void S19620_the_work_area_settle_keeps_a_widget_on_the_grid_when_the_dock_comes_back()
    {
        // [S-855] (3): a card hung over the right edge at 2520 (on the grid, 40 DIPs showing) is in reach while the dock
        // hides; when it comes back it shows 0.67, and the settle slides it to 2520.67 - 32 = 2488.67.
        IReadOnlyList<FracRect> rects = [Dips(2520, 500, 200, 100)];
        Assert.Same(rects, WorkAreaSettle.Settle(rects, DockHidden));

        OnGrid(WorkAreaSettle.Settle(rects, DockRight)[0], DockRight);
    }

    [Fact]
    public void S19620_a_card_dragged_against_the_screens_right_edge_does_not_move_when_the_dock_hides()
    {
        // The whole symptom on his dock-left display: dragged to the right edge, the card lands flush on it (2520.67,
        // [S-6609]); the dock hides, the edge is no longer the area's, and the grid settle ([S-11892]) takes it for drift
        // and moves it 0.67 DIP (one pixel) onto 2520; when the dock returns its right edge stands a pixel short of the
        // screen's.
        var raw = new FracRect(DockLeft.Allowed.Right + (3.0 / 2560) - (200.0 / 2560), 500.0 / 1440, 200.0 / 2560, 100.0 / 1440);
        var dragged = GridGeometry.Settle(raw, DockLeft);

        var afterHide = GridSettle.Settle([dragged], [false], DockHidden)[0];

        Assert.True(afterHide == dragged, $"moved when the dock hid: {InDips(dragged, DockLeft)} -> {InDips(afterHide, DockHidden)}");
    }

    [Fact]
    public void S19620_a_card_grown_by_the_taskbars_kept_clear_side_stays_on_the_grid()
    {
        // [S-2447] [S-855] what SizeFit.Refit does to a card that grows while clear of the taskbar: it keeps it clear
        // (GridGeometry.Clamp with its ClearSides), its foot on 1392, its top 2 DIPs off the row lines. (The refit itself,
        // over a real kind: Modules' OffTheGridRefitTests.)
        var was = Dips(1000, 1200, 300, 180);
        var grown = was with { H = 300.0 / 1440 };

        OnGrid(GridGeometry.Clamp(grown, DockRight, GridGeometry.ClearSides(was, DockRight)), DockRight);
    }

    // ---- the owner's live state, 2026-12-16 ---------------------------------------------------------------------------

    /// <summary>The three writers that store his "Work" clock exactly where his state file has it: 2290.67, 0, 230 x 120.</summary>
    public static TheoryData<string> ClockWriters => ["drag flush on the dock [S-6609]", "placed by the dock [S-11]", "refit kept clear [S-2447]"];

    [Theory]
    [MemberData(nameof(ClockWriters))]
    public void S19620_his_work_clock_lands_on_the_grid_not_flush_on_the_docks_edge(string writer)
    {
        // His state file: view "Work", a clock at x 2290.67, y 0, 230 x 120: its right edge on 2520.67 = 2560 - 39.33, the
        // visible desktop's right edge, 0.67 DIP past column line 252. Each of these writers stored exactly that; now each
        // stops it on line 252 (2520), the last line before the dock ([S-19624]), its left edge on 2290.
        var clock = Dips(2290, 0, 230, 120);
        var stored = writer switch
        {
            "drag flush on the dock [S-6609]" => GridGeometry.Settle(clock with { X = clock.X + (3.0 / 2560) }, DockRight),
            "placed by the dock [S-11]" => GridGeometry.PlaceAt(2500.0 / 2560, 60.0 / 1440, 230, 120, DockRight),
            _ => GridGeometry.Clamp(Dips(2300, 0, 230, 120), DockRight, GridGeometry.ClearSides(Dips(2300, 0, 220, 120), DockRight)),
        };

        Assert.Equal(2290, stored.X * 2560, 3);
        OnGrid(stored, DockRight);
    }

    // ---- painters: a grid line and a card's edge on it, the same device pixel -------------------------------------

    /// <summary>
    /// Screens the painters are checked on: his two displays, a 1920 x 1080 display at 125 % (1536 x 864 DIPs, a pitch of
    /// 9.974 DIPs, no whole number of pixels) with his dock, and a layout made on 2560 x 1440 shown a pixel row short
    /// (the zoom a hair off 1, [S-840], [S-19304]).
    /// </summary>
    public static TheoryData<string> Painted => ["DockRight", "DockLeft", "125 % dock left", "a row short"];

    private static (ScreenMetrics Screen, double Scale) PaintedOn(string name) => name switch
    {
        "125 % dock left" => (GridGeometry.DisplayScreen(new DeviceRect(0, 0, 1920, 1080), new DeviceRect(59, 0, 1861, 1032), 1.25), 1.25),
        "a row short" => (GridGeometry.ViewScreen(GridGeometry.DisplayScreen(new DeviceRect(0, 0, 3840, 2159), new DeviceRect(59, 0, 3781, 2087), Scale), new SizeDip(2560, 1440)), Scale),
        _ => (Named(name), Scale),
    };

    [Theory]
    [MemberData(nameof(Painted))]
    public void S19620_every_grid_line_the_overlays_draw_covers_the_pixel_edge_a_card_on_it_is_painted_at(string name)
    {
        var (screen, scale) = PaintedOn(name);
        var (cols, rows) = GridGeometry.GridDims(screen);
        var (minorPx, majorPx) = GridGeometry.LineWidthsPx(scale);

        // The layers stand at the layout's corner ([S-19103]): a whole device pixel, as every card's corner.
        Assert.Equal(Math.Round(screen.Origin.X * scale), screen.Origin.X * scale, 6);

        void Check(int i, int lines, double shown, bool across)
        {
            var cell = across ? new FracRect(i / (double)lines, 0, 1.0 / lines, 1.0 / rows) : new FracRect(0, i / (double)lines, 1.0 / cols, 1.0 / lines);
            var painted = GridGeometry.PaintedCell(cell, screen, scale);
            var edgePx = ((across ? painted.X - screen.Origin.X : painted.Y - screen.Origin.Y) * scale);
            Assert.Equal(Math.Round(edgePx), edgePx, 6);

            var width = GridGeometry.IsMajorLine(i) ? majorPx : minorPx;
            var centrePx = GridGeometry.CrispLine(GridFit.LineDip(i, lines, shown), scale, width) * scale;
            Assert.True(
                edgePx >= centrePx - (width / 2.0) - 1e-6 && edgePx <= centrePx + (width / 2.0) + 1e-6,
                $"{(across ? "column" : "row")} line {i}: card edge at pixel {edgePx:0.###}, line {width} px about {centrePx:0.###}");
        }

        for (var c = 0; c < cols; c++)
        {
            Check(c, cols, screen.Shown.Width, across: true);
        }

        for (var r = 0; r < rows; r++)
        {
            Check(r, rows, screen.Shown.Height, across: false);
        }
    }

    [Theory]
    [MemberData(nameof(Painted))]
    public void S19620_the_local_grids_lit_box_stands_on_the_pixels_of_the_card_it_lights(string name)
    {
        // [S-11874] The lit box at the display's scale. Regression: LocalGrid.Lit rounded to whole DIPs only, a card's edge
        // is then put on its device pixel (PaintedCell): at 125 % column 1 was lit at 12.5 px, the card at 13.
        var (screen, scale) = PaintedOn(name);
        var local = screen.Local();
        var (cols, rows) = GridGeometry.GridDims(screen);
        for (var c = 0; c < cols; c++)
        {
            var target = new FracRect(c / (double)cols, 0, 3.0 / cols, 3.0 / rows);
            var lit = LocalGrid.Lit(target, local, scale);
            var painted = GridGeometry.PaintedCell(target, local, scale);
            Assert.True(Math.Abs(lit.X - painted.X) < 1e-6, $"column {c}: lit box at {lit.X:0.###} DIPs ({lit.X * scale:0.###} px), the card at {painted.X:0.###} ({painted.X * scale:0.###} px)");
        }
    }
}
