using System.Globalization;
using System.Text;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24670] What a graph hands to XAML: few figures, and the same picture.</summary>
public sealed class PathTextTests
{
    private static readonly GraphBox[] Level = [new(12, 40, 6, 60), new(20, 98, 6, 2), new(28, 40, 6, 60), new(44, 10, 6, 90)];
    private static readonly GraphBox[] Uneven = [new(12, 40, 6, 20), new(20, 70, 6, 2), new(28, 40, 6, 30), new(44, 10, 6, 5), new(52, 10, 6, 5)];

    /// <summary>The one outline is filled where a bar is and nowhere else: between two bars, over one and under one there is nothing.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S24670_one_outline_fills_the_bars_alone(bool uneven)
    {
        var bars = uneven ? Uneven : Level;
        var outline = Points(Bars(bars));
        for (var x = 9.5; x < 62; x++)
        {
            for (var y = 5.5; y < 104; y++)
            {
                Assert.Equal(bars.Any(b => x > b.X && x < b.X + b.Width && y > b.Y && y < b.Y + b.Height), Filled(outline, x, y));
            }
        }
    }

    [Fact]
    public void S24670_bars_on_one_foot_are_four_points_each_and_none_are_none()
    {
        Assert.Equal(4 * Level.Length, Points(Bars(Level)).Length);
        Assert.Equal(6 * Uneven.Length, Points(Bars(Uneven)).Length);
        Assert.Equal(string.Empty, Bars([]));
        Assert.Equal("1,5 1,2 3,2 3,5", Bars([new(1, 2, 2, 3)]));
    }

    [Fact]
    public void S24670_a_line_is_one_figure_of_one_segment()
    {
        var into = new StringBuilder();
        PathText.Line(into, [new(0, 1), new(2.5, 3), new(4, 0.125)]);
        PathText.Line(into, [new(5, 5), new(6, 6)], closed: true);
        Assert.Equal("M0,1L2.5,3 4,0.125M5,5L6,6z", into.ToString());
    }

    /// <summary>Numbers are written by hand, and as .NET writes them.</summary>
    [Fact]
    public void S24670_a_number_is_written_to_a_thousandth()
    {
        var random = new Random(24670);
        double[] some = [0, 1, 0.5, 0.05, 0.005, 10.01, 99.999, 0.9996, -3, -0.25, 1234.5, 2.0 / 3];
        foreach (var value in some.Concat(Enumerable.Range(0, 2000).Select(_ => (random.NextDouble() * 4000) - 100)))
        {
            var into = new StringBuilder();
            PathText.Number(into, value);
            Assert.Equal(value.ToString("0.###", CultureInfo.InvariantCulture), into.ToString());
        }
    }

    private static string Bars(IReadOnlyList<GraphBox> bars)
    {
        var into = new StringBuilder();
        PathText.Bars(into, bars);
        return into.ToString();
    }

    private static ChartPoint[] Points(string text)
        => [.. text.Split(' ').Select(p => p.Split(',')).Select(p => new ChartPoint(double.Parse(p[0], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture)))];

    /// <summary>XAML's rule: inside where a ray crosses the outline an odd number of times.</summary>
    private static bool Filled(ChartPoint[] outline, double x, double y)
    {
        var inside = false;
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            if ((a.Y > y) != (b.Y > y) && x < a.X + ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)))
            {
                inside = !inside;
            }
        }

        return inside;
    }
}
