using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2444]..[S-2447] The host's side of the sizing contract: limits, the layout's fit, the resize's stops.</summary>
public sealed class SizeFitTests
{
    /// <summary>A 1000 × 1000 DIP screen: a fraction of 0.001 is one DIP, so the arithmetic reads plainly.</summary>
    private static readonly ScreenMetrics Screen = new(1000, 1000);

    private static WidgetSizing Meter => WidgetSizing.Of(220, 144);

    private static void Near(double expected, double actual) => Assert.Equal(expected, actual, 6);

    [Fact]
    public void S2444_a_screen_not_measured_yet_has_no_limits_and_shows_the_rect_as_stored()
    {
        Assert.Null(SizeFit.Limits(WidgetSizing.Of(280, 140), new ScreenMetrics(0, 0), 1));
        var stored = new FracRect(0.9, 0.9, 0.9, 0.01);
        Assert.Equal(stored, SizeFit.Shown(stored, null, Screen));
    }

    [Fact]
    public void S2446_the_painted_box_is_the_stored_rect_fitted_into_the_sizing_at_its_top_left()
    {
        var limits = SizeFit.Limits(Meter, Screen, 1);

        // Under the shared least ([S-20601]): grown to it, the top-left kept.
        var shown = SizeFit.Shown(new FracRect(0.1, 0.2, 0.01, 0.005), limits, Screen);
        Assert.Equal(new FracRect(0.1, 0.2, 0.02, 0.02), shown);

        // In range: shown exactly as stored.
        foreach (var inside in new[] { new FracRect(0.1, 0.2, 0.3, 0.15), new FracRect(0.1, 0.2, 0.02, 0.6), new FracRect(0.1, 0.2, 0.7, 0.02) })
        {
            Assert.Equal(inside, SizeFit.Shown(inside, limits, Screen));
        }
    }

    [Fact]
    public void S2446_a_grown_box_that_would_leave_the_work_area_is_kept_in_reach()
    {
        var limits = SizeFit.Limits(Meter, Screen, 1);
        var shown = SizeFit.Shown(new FracRect(0.99, 0.5, 0.01, 0.15), limits, Screen);

        Near(0.02, shown.W);
        Assert.True(shown.X <= 1 - Math.Min(shown.W, GridGeometry.MinVisibleDip / 1000) + 1e-9);
    }

    [Fact]
    public void S2445_a_resized_edge_stops_at_the_shared_least_and_the_work_area_and_the_anchored_edge_stays()
    {
        var limits = SizeFit.Limits(Meter, Screen, 1);
        var start = new FracRect(0.2, 0.2, 0.2, 0.14);

        var grown = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Right, 5, 0, Screen), Screen, ResizeHandle.Right, limits);
        Near(0.2, grown.X);
        Near(1, grown.W);

        var shrunk = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Left, 0.195, 0, Screen), Screen, ResizeHandle.Left, limits);
        Near(0.4, shrunk.Right);
        Near(0.02, shrunk.W);
    }

    [Fact]
    public void S20600_a_resize_on_one_axis_never_moves_the_other()
    {
        // WR-156: each axis on its own, whatever the shape it leaves.
        var limits = SizeFit.Limits(Meter, Screen, 1);
        var start = new FracRect(0.2, 0.2, 0.3, 0.1);
        var taller = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Bottom, 0, 0.5, Screen), Screen, ResizeHandle.Bottom, limits);
        Assert.Equal((0.3, 0.6), (Math.Round(taller.W, 9), Math.Round(taller.H, 9)));
        var narrower = GridGeometry.Settle(GridGeometry.Resize(taller, ResizeHandle.Right, -0.28, 0, Screen), Screen, ResizeHandle.Right, limits);
        Assert.Equal((0.02, 0.6), (Math.Round(narrower.W, 9), Math.Round(narrower.H, 9)));
        Assert.Equal((0.2, 0.2), (Math.Round(narrower.X, 9), Math.Round(narrower.Y, 9)));
    }

    [Fact]
    public void S20600_a_desktop_icon_does_not_move_under_a_corner()
    {
        var limits = SizeFit.Limits(WidgetSizing.Fixed(new(80, 100)), Screen, 1)!;
        Assert.True(limits.Width.Fixed && limits.Height.Fixed);

        var start = new FracRect(0.2, 0.2, 0.08, 0.1);
        var dragged = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.BottomRight, 0.05, 0.2, Screen), Screen, ResizeHandle.BottomRight, limits);
        Assert.Equal((0.08, 0.1), (Math.Round(dragged.W, 9), Math.Round(dragged.H, 9)));
    }

    [Fact]
    public void S2444_a_fixed_axis_has_no_handle_and_a_corner_moves_the_free_axis_alone()
    {
        Assert.Equal((false, false), EditMarkers.Moves(ResizeHandle.Top, freeWidth: true, freeHeight: false));
        Assert.Equal((true, false), EditMarkers.Moves(ResizeHandle.Right, freeWidth: true, freeHeight: false));
        Assert.Equal((true, false), EditMarkers.Moves(ResizeHandle.BottomRight, freeWidth: true, freeHeight: false));
        Assert.Equal((false, false), EditMarkers.Moves(ResizeHandle.TopLeft, freeWidth: false, freeHeight: false));
        Assert.Equal((true, true), EditMarkers.Moves(ResizeHandle.TopLeft, freeWidth: true, freeHeight: true));
    }

    [Fact]
    public void S14500_a_resized_edge_lands_on_every_whole_cell_from_the_least_up()
    {
        // Owner, 2026-11-20: "the widgets should not have the size increments anymore but should be incrementable in steps
        // of one": the bottom edge stops on each cell from the least up.
        var list = SizeFit.Limits(WidgetSizing.Of(300, 180), Screen, 1);
        var start = new FracRect(0.2, 0.2, 0.3, 0.18);

        foreach (var cells in new[] { 2, 3, 4, 10, 11, 13, 17, 59, 60 })
        {
            var asked = (cells / 100.0) - 0.18;
            var landed = GridGeometry.Settle(GridGeometry.Resize(start, ResizeHandle.Bottom, 0, asked, Screen), Screen, ResizeHandle.Bottom, list);
            Near(cells / 100.0, landed.H);
        }
    }
}
