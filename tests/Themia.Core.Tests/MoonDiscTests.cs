using Themia.Core.Astronomy;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-13] The lit part of the moon as an outline: pure geometry, which the disc only hands to a shape.</summary>
public class MoonDiscTests
{
    [Fact]
    public void S_13_The_moon_is_empty_at_new_and_a_full_disc_at_full()
    {
        var (newMin, newMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0));
        Assert.Equal(0, newMin, 2);
        Assert.Equal(10, newMax, 2);

        var (fullMin, fullMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0.5));
        Assert.Equal(-10, fullMin, 2);
        Assert.Equal(10, fullMax, 2);
    }

    [Fact]
    public void S_13_The_right_half_is_lit_at_first_quarter_and_the_left_at_last()
    {
        var (firstMin, firstMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0.25));
        Assert.Equal(0, firstMin, 2);
        Assert.Equal(10, firstMax, 2);

        var (lastMin, lastMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0.75));
        Assert.Equal(-10, lastMin, 2);
        Assert.Equal(0, lastMax, 2);
    }

    /// <summary>
    /// A waxing moon is lit on the right from Zurich and on the left from Sydney. The original's
    /// issue #105 came from a southern-hemisphere user, so this is not a detail to get wrong.
    /// [S-13]
    /// </summary>
    [Fact]
    public void S_13_The_disc_is_mirrored_below_the_equator()
    {
        var (northMin, northMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0.25));
        var (southMin, southMax) = Span(MoonDisc.LitLimb(0, 0, 10, 0.25, southern: true));

        Assert.Equal(-northMax, southMin, 4);
        Assert.Equal(-northMin, southMax, 4);
    }

    [Fact]
    public void S_13_The_terminator_bows_toward_the_lit_edge_for_a_crescent_and_past_centre_for_a_gibbous()
    {
        var (crescentLimb, crescentTerminator) = Widest(MoonDisc.LitLimb(0, 0, 10, 0.1));
        Assert.Equal(10, crescentLimb, 2);
        Assert.True(crescentTerminator > 0, $"a crescent's terminator bowed to {crescentTerminator:F2}");

        var (gibbousLimb, gibbousTerminator) = Widest(MoonDisc.LitLimb(0, 0, 10, 0.4));
        Assert.Equal(10, gibbousLimb, 2);
        Assert.True(gibbousTerminator < 0, $"a gibbous terminator bowed to {gibbousTerminator:F2}");
    }

    [Fact]
    public void S_13_Every_phase_stays_inside_the_disc()
    {
        for (var phase = 0.0; phase < 1; phase += 0.02)
        {
            foreach (var point in MoonDisc.LitLimb(0, 0, 10, phase))
            {
                Assert.True(double.Hypot(point.X, point.Y) <= 10 + 1e-9, $"phase {phase:F2} left the disc");
            }
        }
    }

    [Fact]
    public void S_13_The_outline_is_closed_and_symmetric_top_to_bottom()
    {
        var points = MoonDisc.LitLimb(0, 0, 10, 0.3, samples: 16);

        Assert.Equal(34, points.Count); // two arcs of 17 points
        Assert.Equal(points[0].Y, points[^1].Y, 9);
        Assert.Equal(points[16].Y, points[17].Y, 9);
    }

    private static (double Min, double Max) Span(IReadOnlyList<PlotPoint> points)
    {
        var min = double.MaxValue;
        var max = double.MinValue;

        foreach (var point in points)
        {
            min = Math.Min(min, point.X);
            max = Math.Max(max, point.X);
        }

        return (min, max);
    }

    /// <summary>
    /// The limb and the terminator where the disc is widest, i.e. on the centre line. The outline is
    /// two arcs of <c>steps + 1</c> points, each running top to bottom, so the halfway index of each
    /// is the point at the equator.
    /// </summary>
    private static (double Limb, double Terminator) Widest(IReadOnlyList<PlotPoint> points)
    {
        var steps = (points.Count / 2) - 1;
        return (points[steps / 2].X, points[steps + 1 + (steps / 2)].X);
    }
}
