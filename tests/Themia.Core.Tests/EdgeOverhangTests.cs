using Themia.Core.Geometry;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-6608]..[S-6610] Widgets may hang over any edge of the display, but always keep the visible
/// minimum on its work area; the work area's edges stay a magnet while the snap aid is on; the
/// selection's page anchors to what shows.
/// </summary>
public class EdgeOverhangTests
{
    private static readonly ScreenMetrics Screen = new(1920, 1080);

    private const double Eps = 1e-9;

    private static double KeepX(ScreenMetrics s) => GridGeometry.VisibleMinimum(s).X;

    private static double KeepY(ScreenMetrics s) => GridGeometry.VisibleMinimum(s).Y;

    /// <summary>[S-19624] The visible minimum in DIPs on each axis: whole cells, at least <see cref="GridGeometry.MinVisibleDip"/>.</summary>
    private static (double X, double Y) KeepDips(ScreenMetrics s) => (KeepX(s) * s.Width, KeepY(s) * s.Height);

    /// <summary>The overlap with the allowed area on each axis, in DIPs.</summary>
    private static (double X, double Y) Visible(FracRect r, ScreenMetrics s)
    {
        var a = s.Allowed;
        return (
            (Math.Min(r.Right, a.Right) - Math.Max(r.X, a.X)) * s.Width,
            (Math.Min(r.Bottom, a.Bottom) - Math.Max(r.Y, a.Y)) * s.Height);
    }

    public static TheoryData<string, FracRect, FracRect> Edges => new()
    {
        // Pushed far past each edge, and where it settles: the visible minimum left on the screen, 4 cells of 10 DIPs
        // ([S-19624]: the fewest whole cells that hold 32 DIPs).
        { "left", new FracRect(-3, 0.4, 0.2, 0.2), new FracRect((40.0 / 1920) - 0.2, 0.4, 0.2, 0.2) },
        { "right", new FracRect(3, 0.4, 0.2, 0.2), new FracRect(1 - (40.0 / 1920), 0.4, 0.2, 0.2) },
        { "top", new FracRect(0.4, -3, 0.2, 0.2), new FracRect(0.4, (40.0 / 1080) - 0.2, 0.2, 0.2) },
        { "bottom", new FracRect(0.4, 3, 0.2, 0.2), new FracRect(0.4, 1 - (40.0 / 1080), 0.2, 0.2) },
    };

    [Theory]
    [MemberData(nameof(Edges))]
    public void S6608_a_widget_pushed_past_an_edge_keeps_exactly_the_visible_minimum(string edge, FracRect pushed, FracRect expected)
    {
        var settled = GridGeometry.Clamp(pushed, Screen);

        Assert.Equal(expected.X, settled.X, 9);
        Assert.Equal(expected.Y, settled.Y, 9);
        Assert.Equal(expected.W, settled.W, 9);
        Assert.Equal(expected.H, settled.H, 9);
        Assert.False(string.IsNullOrEmpty(edge));
    }

    [Theory]
    [MemberData(nameof(Edges))]
    public void S6608_a_widget_over_an_edge_by_less_than_the_limit_stays_where_it_is(string edge, FracRect pushed, FracRect expected)
    {
        // Halfway between where it would have been clamped before (flush) and the limit.
        var flushX = Math.Clamp(expected.X, 0, 1 - expected.W);
        var flushY = Math.Clamp(expected.Y, 0, 1 - expected.H);
        var halfway = expected with { X = (expected.X + flushX) / 2, Y = (expected.Y + flushY) / 2 };

        Assert.Equal(halfway, GridGeometry.Clamp(halfway, Screen));
        Assert.NotEqual(pushed, expected);
        Assert.False(string.IsNullOrEmpty(edge));
    }

    [Theory]
    [InlineData(-5.0, -5.0)]
    [InlineData(5.0, -5.0)]
    [InlineData(-5.0, 5.0)]
    [InlineData(5.0, 5.0)]
    public void S6608_a_widget_pushed_past_a_corner_keeps_a_visible_minimum_square_in_it(double x, double y)
    {
        var settled = GridGeometry.Settle(new FracRect(x, y, 0.3, 0.3), Screen);

        var (vx, vy) = Visible(settled, Screen);
        Assert.Equal(40, vx, 6);
        Assert.Equal(40, vy, 6);
    }

    [Fact]
    public void S6608_a_floor_sized_widget_is_never_cut_at_all()
    {
        var (minW, minH) = GridGeometry.MinFraction(Screen);

        var settled = GridGeometry.Clamp(new FracRect(-1, 2, minW, minH), Screen);

        Assert.Equal(0, settled.X, 9);
        Assert.Equal(1 - minH, settled.Y, 9);
    }

    [Fact]
    public void S6608_a_widget_larger_than_the_screen_shrinks_to_it_and_stays_in_reach()
    {
        var settled = GridGeometry.Clamp(new FracRect(-2, 0.5, 3, 4), Screen);

        Assert.Equal(1, settled.W, 9);
        Assert.Equal(1, settled.H, 9);
        Assert.Equal(KeepX(Screen) - 1, settled.X, 9);
        Assert.Equal(0.5, settled.Y, 9);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void S6608_S19624_the_visible_minimum_is_the_fewest_whole_cells_that_hold_32_dips_at_any_display_scale(double rasterScale)
    {
        // A 2560 × 1440 panel at each scale: fewer DIPs, at least 32 of them on screen, and whole cells of its grid, so the
        // widget slid back to it stands on a line.
        var screen = new ScreenMetrics(2560 / rasterScale, 1440 / rasterScale);
        var pitch = GridGeometry.CellPitch(screen);

        var settled = GridGeometry.Clamp(new FracRect(5, -5, 0.2, 0.2), screen);

        var (vx, vy) = Visible(settled, screen);
        Assert.Equal(KeepDips(screen).X, vx, 6);
        Assert.Equal(KeepDips(screen).Y, vy, 6);
        Assert.InRange(vx, GridGeometry.MinVisibleDip, GridGeometry.MinVisibleDip + pitch);
        Assert.Equal(Math.Round(vx / pitch), vx / pitch, 6);
    }

    [Fact]
    public void S6608_S855_a_widget_goes_under_the_taskbar_keeping_the_visible_minimum_and_a_placed_one_lands_clear()
    {
        // Owner, 2026-11-21: "the widgets should be able to go over the screen": a taskbar's edge too.
        var screen = Screen with { Allowed = new FracRect(0, 0, 1, 1032.0 / 1080), Bars = new EdgeHolds(false, false, false, true) };

        // [S-19624] The taskbar's top (1032) is no line: the area on the grid ends on 1030.
        var settled = GridGeometry.Clamp(new FracRect(0.4, 0.99, 0.2, 0.2), screen);
        Assert.Equal((1030.0 - 40) / 1080, settled.Y, 9);

        // [S-11] [S-855] Placed there, it lands wholly above the taskbar.
        Assert.Equal((1030.0 / 1080) - 0.2, GridGeometry.Land(new FracRect(0.4, 0.99, 0.2, 0.2), screen).Y, 9);
    }

    [Fact]
    public void S6608_an_allowed_area_narrower_than_the_minimum_keeps_what_it_can_hold()
    {
        var screen = Screen with { Allowed = new FracRect(0.99, 0, 0.005, 1) };

        var settled = GridGeometry.Clamp(new FracRect(0.5, 0.5, 0.0001, 0.2), screen);

        var (vx, _) = Visible(settled, screen);
        Assert.Equal(0.005 * 1920, vx, 6);
    }

    [Theory]
    [InlineData(ResizeHandle.Left, 0.9, 0)]
    [InlineData(ResizeHandle.Right, -0.9, 0)]
    [InlineData(ResizeHandle.Top, 0, 0.9)]
    [InlineData(ResizeHandle.Bottom, 0, -0.9)]
    public void S6608_a_resize_cannot_drag_a_widget_out_of_reach(ResizeHandle handle, double dx, double dy)
    {
        // A wide widget hanging over the opposite edge; its moved edge is dragged off the screen.
        var start = handle switch
        {
            ResizeHandle.Left => new FracRect(0.7, 0.4, 0.6, 0.2),
            ResizeHandle.Right => new FracRect(-0.3, 0.4, 0.6, 0.2),
            ResizeHandle.Top => new FracRect(0.4, 0.7, 0.2, 0.6),
            _ => new FracRect(0.4, -0.3, 0.2, 0.6),
        };

        // [S-06] On the grid, the one path.
        {
            var settled = GridGeometry.Settle(GridGeometry.Resize(start, handle, dx, dy, Screen), Screen, handle);

            var (vx, vy) = Visible(settled, Screen);
            Assert.True(vx >= GridGeometry.MinVisibleDip - 1e-6);
            Assert.True(vy >= GridGeometry.MinVisibleDip - 1e-6);
            Assert.True(settled.W * 1920 >= GridGeometry.MinWidgetDip - 1e-6);
            Assert.True(settled.H * 1080 >= GridGeometry.MinWidgetDip - 1e-6);
        }
    }

    [Fact]
    public void S6608_a_resize_may_carry_an_edge_past_the_screen_without_moving_the_anchored_one()
    {
        var start = new FracRect(0.1, 0.1, 0.2, 0.2);

        var settled = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.TopLeft, -0.2, -0.2, Screen), Screen, ResizeHandle.TopLeft);

        // [S-06] The moved corner on the grid line nearest -0.1, past the screen's edge.
        Assert.InRange(settled.X, -0.1 - (1.0 / 192), -0.1 + (1.0 / 192));
        Assert.InRange(settled.Y, -0.1 - (1.0 / 108), -0.1 + (1.0 / 108));
        Assert.True(settled.X < 0 && settled.Y < 0);
        Assert.Equal(start.Right, settled.Right, 12);
        Assert.Equal(start.Bottom, settled.Bottom, 12);
    }

    // ---- [S-6609] the edge magnet ----------------------------------------------------------------

    [Theory]
    [InlineData(-6.0)]
    [InlineData(-1.0)]
    [InlineData(4.0)]
    [InlineData(7.5)]
    public void S6609_a_drag_within_the_magnet_of_an_edge_lands_flush_on_it(double offsetPx)
    {
        var w = 200.0 / 1920;

        var left = GridGeometry.Settle(new FracRect(offsetPx / 1920, 0.4, w, 0.1), Screen);
        var right = GridGeometry.Settle(new FracRect(1 - w - (offsetPx / 1920), 0.4, w, 0.1), Screen);

        Assert.Equal(0, left.X, 12);
        Assert.Equal(1, right.Right, 9);
    }

    [Fact]
    public void S6609_past_the_magnet_the_drag_goes_over_the_edge()
    {
        var settled = GridGeometry.Settle(new FracRect(-30.0 / 1920, 0.4, 200.0 / 1920, 0.1), Screen);

        Assert.Equal(-30.0 / 1920, settled.X, 9);
    }


    [Fact]
    public void S6609_S19624_a_resized_edge_within_the_magnet_of_a_taskbar_off_the_grid_lands_on_the_last_line_before_it()
    {
        // 1032 is not a line of the 10-DIP grid; the magnet puts the edge dragged to 1035 on 1030, the area's edge on the
        // grid (until 2026-12-16 on 1032 itself, 2 DIPs off the lines).
        var screen = Screen with { Allowed = new FracRect(0, 0, 1, 1032.0 / 1080), Bars = new EdgeHolds(false, false, false, true) };
        var start = new FracRect(0.2, 0.7, 0.2, 0.15);
        var dy = (1035.0 / 1080) - start.Bottom;

        var settled = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Bottom, 0, dy, screen), screen, ResizeHandle.Bottom);

        Assert.Equal(1030.0 / 1080, settled.Bottom, 12);
        Assert.Equal(start.Y, settled.Y, 12);
    }

    [Fact]
    public void S6609_a_block_lands_flush_when_its_box_edge_is_within_the_magnet()
    {
        var screen = new ScreenMetrics(1000, 1000);
        FracRect[] start = [new(0.5, 0.5, 0.1, 0.1), new(0.65, 0.5, 0.1, 0.1)];

        // The block's right edge (0.75) dragged to 1.005: 5 DIPs over, inside the magnet.
        var delta = BlockGeometry.Move(start, 0.255, 0, screen);

        Assert.Equal(1, BlockGeometry.Apply(start[1], delta, screen).Right, 9);
        Assert.Equal(0.15, BlockGeometry.Apply(start[1], delta, screen).X - BlockGeometry.Apply(start[0], delta, screen).X, 9);
    }

    // ---- [S-2330] No Over the edge setting: every gesture may go over every edge, a taskbar's too ----

    private static readonly ScreenMetrics Taskbar = new(1920, 1080) { Allowed = new FracRect(0, 0, 1, 1000.0 / 1080), Bars = new EdgeHolds(false, false, false, true) };

    [Fact]
    public void S2330_a_resized_edge_always_goes_over_the_monitors_edge_and_stops_at_the_visible_minimum()
    {
        // Owner, 2026-11-20: "widgets can go over screen edge should not be a setting anymore, they should always be
        // able to go over the screen"; 2026-11-21: "the widgets should be able to go over the screen": the taskbar's too.
        var start = new FracRect(0.7, 0.7, 0.2, 0.2);

        var over = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.BottomRight, 0.5, 0.5, Taskbar), Taskbar, ResizeHandle.BottomRight);
        Assert.True(over.Right > 1);
        Assert.True(over.Bottom > 1);
        Assert.Equal((0.7, 0.7), (over.X, over.Y));

        // A top-left edge dragged far past the screen's corner: over it, and never so far the widget is lost.
        var left = GridGeometry.Settle(GridGeometry.Resize(new FracRect(0.1, 0.1, 0.2, 0.2), ResizeHandle.TopLeft, -0.5, -0.5, Taskbar), Taskbar, ResizeHandle.TopLeft);
        Assert.True(left.X < 0 && left.Y < 0);
        Assert.True(Visible(left, Taskbar).X >= GridGeometry.MinVisibleDip - 1e-6);
    }

    [Fact]
    public void S2330_a_block_always_goes_over_the_edge_until_a_widget_would_keep_less_than_the_visible_minimum()
    {
        FracRect[] start = [new FracRect(0.5, 0.4, 0.2, 0.2), new FracRect(0.72, 0.4, 0.2, 0.2)];

        var delta = BlockGeometry.Move(start, 0.5, 0, Taskbar);
        var right = BlockGeometry.Apply(start[1], delta, Taskbar);

        Assert.True(right.Right > 1);
        Assert.Equal(KeepDips(Taskbar).X, Visible(right, Taskbar).X, 6);
        Assert.Equal(0.22, right.X - BlockGeometry.Apply(start[0], delta, Taskbar).X, 9);
    }
}
