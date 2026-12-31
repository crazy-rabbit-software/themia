using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24882] The outline of a bar that melts into the screen's edge.</summary>
public sealed class EdgeMeltTests
{
    private static readonly DipRect Area = new(0, 40, 1000, 700);

    [Theory]
    [InlineData(450, 40, false, true, false, false)]
    [InlineData(0, 40, true, true, false, false)]
    [InlineData(900, 700, false, false, true, true)]
    [InlineData(450, 100, false, false, false, false)]
    public void S24882_a_bar_melts_with_the_sides_that_stand_on_the_edge(double x, double y, bool left, bool top, bool right, bool bottom)
        => Assert.Equal(new EdgeMelt(left, top, right, bottom), EdgeMelt.Of(new DipRect(x, y, 100, 40), Area));

    [Fact]
    public void S24882_on_the_top_edge_the_shape_widens_onto_it_and_its_line_is_open_there()
    {
        var melt = new EdgeMelt(false, true, false, false);
        var fill = Points(melt.Fill(100, 40, 8));
        Assert.Equal((-8d, 108d), (fill.Min(static p => p.X), fill.Max(static p => p.X)));
        Assert.All(fill.Where(static p => p.X is < 0 or > 100), static p => Assert.Equal(0, p.Y));

        var line = Assert.Single(melt.Stroke(100, 40, 8, 1));
        Assert.False(line.Closed);
        Assert.Equal(2, melt.Flares(100, 40, 8, 2).Count);
    }

    [Fact]
    public void S24882_in_a_corner_it_fills_the_corner_and_turns_outward_once_along_each_edge()
    {
        var melt = new EdgeMelt(true, true, false, false);
        var fill = Points(melt.Fill(100, 40, 8));
        Assert.Contains((0d, 0d), fill);
        Assert.Equal((108d, 48d), (fill.Max(static p => p.X), fill.Max(static p => p.Y)));
        Assert.Single(melt.Stroke(100, 40, 8, 1));
    }

    [Fact]
    public void S24882_away_from_every_edge_it_is_the_round_box_it_was()
    {
        var melt = default(EdgeMelt);
        var fill = Points(melt.Fill(100, 40, 8));
        Assert.All(fill, static p => Assert.True(p is { X: >= 0 and <= 100, Y: >= 0 and <= 40 }));
        Assert.True(Assert.Single(melt.Stroke(100, 40, 8, 1)).Closed);
        Assert.Empty(melt.Flares(100, 40, 8, 2));
    }

    /// <summary>Whatever edges and size: no line leaves the shape's own box and its flares, and none is a number no screen can draw.</summary>
    [Fact]
    public void S24882_every_outline_is_finite_and_no_larger_than_its_box_and_radius()
    {
        for (var sides = 0; sides < 16; sides++)
        {
            var melt = new EdgeMelt((sides & 1) != 0, (sides & 2) != 0, (sides & 4) != 0, (sides & 8) != 0);
            foreach (var (w, h) in new[] { (100d, 40d), (40d, 300d), (10d, 10d) })
            {
                Assert.All(melt.Stroke(w, h, 8, 1).Append(melt.Fill(w, h, 8)).SelectMany(Points), p => Assert.True(p.X >= -9 && p.X <= w + 9 && p.Y >= -9 && p.Y <= h + 9, $"{melt} {w}x{h}: {p}"));
            }
        }
    }

    private static List<(double X, double Y)> Points(OutlineFigure figure) => [(figure.StartX, figure.StartY), .. figure.Segments.Select(static s => (s.X, s.Y))];
}
