using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22966] A graph of bars as an area or a line.</summary>
public sealed class MeterTracesTests
{
    private static MeterTrace Trace(ChartType type, params MeterColumn[] bars) => MeterTraces.Of(new MeterColumns(bars, 0, 10), type, 100, 50, smooth: false);

    [Fact]
    public void S22966_a_line_is_the_values_from_side_to_side_on_the_bars_scale()
    {
        var line = Assert.Single(Trace(ChartType.Line, new(0), new(5), new(10)).Lines);
        Assert.Equal((0d, 100d), (line.Points[0].X, line.Points[^1].X));
        var middle = line.Points.Single(p => p.X == 50).Y;
        Assert.True(line.Points[0].Y > middle && middle > line.Points[^1].Y);
        Assert.InRange(middle, 24, 26);
        Assert.Empty(Trace(ChartType.Line, new(0), new(5)).Washes);
        Assert.Single(Trace(ChartType.Area, new(0), new(5), new(10)).Washes);
    }

    [Fact]
    public void S22966_an_unknown_value_is_a_gap_never_a_nought()
    {
        var lines = Trace(ChartType.Line, new(4), new(5), new(double.NaN), new(6), new(7)).Lines;
        Assert.Equal(2, lines.Count);
        Assert.All(lines.SelectMany(l => l.Points), p => Assert.True(p.Y < 40));
    }

    [Fact]
    public void S22966_a_step_in_another_colour_keeps_it_on_the_line()
    {
        var roles = Trace(ChartType.Line, new(4, ColourRole.TextTertiary), new(5, ColourRole.Accent), new(5, ColourRole.Accent), new(4, ColourRole.TextTertiary), new(3, ColourRole.TextTertiary)).Lines.Select(l => l.Role).Distinct();
        Assert.Equal(new HashSet<ColourRole> { ColourRole.Accent, ColourRole.TextTertiary }, roles.Select(r => r).ToHashSet());
    }

    [Fact]
    public void S22966_nothing_known_or_no_room_draws_nothing()
    {
        Assert.Empty(Trace(ChartType.Area, new(double.NaN), new(double.NaN)).Lines);
        Assert.Empty(MeterTraces.Of(MeterColumns.Awaited, ChartType.Line, 100, 50, smooth: false).Lines);
        Assert.Empty(MeterTraces.Of(new MeterColumns([new(1), new(2)], 0, 3), ChartType.Line, 0, 0, smooth: false).Lines);
    }
}
