using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-22631] A history that is over, in the field of a meter's bars.</summary>
public sealed class MeterTrendTests
{
    [Theory]
    [InlineData(5, 276)]
    [InlineData(79, 276)]
    [InlineData(400, 64)]
    public void S22631_the_bars_fill_the_width_the_last_is_the_last_value_and_every_one_stands(int values, double width)
    {
        double[] walk = [.. Enumerable.Range(0, values).Select(i => 400 + (10 * Math.Sin(i / 7.0)))];
        var bars = MeterTrends.Bars(walk, width, 76);
        Assert.Equal((0, width), (bars[0].X, bars[^1].X + bars[^1].Width));
        Assert.All(bars, b => Assert.True(b.Width >= 1 && b.Bottom == 76 && b.Top >= 0 && b.Bottom - b.Top >= Math.Floor(76 * MeterTrends.Foot)));
        Assert.All(bars.Zip(bars.Skip(1)), p => Assert.Equal(MeterBars.Gap, p.Second.X - p.First.X - p.First.Width));
        Assert.Equal(0, bars.Min(b => b.Top));
    }

    [Fact]
    public void S22631_a_price_that_did_not_move_and_one_value_are_drawn_and_none_is_nothing()
    {
        Assert.All(MeterTrends.Bars([5, 5, 5], 100, 40), b => Assert.Equal(20, b.Top));
        Assert.Single(MeterTrends.Bars([5], 100, 40));
        Assert.Empty(MeterTrends.Bars([], 100, 40));
        Assert.All(MeterTrends.Line([5, 5], 100, 40), p => Assert.Equal(20, p.Y));
        Assert.Empty(MeterTrends.Line([5], 100, 40));
    }

    [Fact]
    public void S22631_the_line_and_the_candles_stay_inside_the_field()
    {
        double[] values = [3, 9, 1, 4];
        var line = MeterTrends.Line(values, 120, 50);
        Assert.Equal((0, 120), (line[0].X, line[^1].X));
        Assert.All(line, p => Assert.InRange(p.Y, 0, 50));

        var candles = MeterTrends.Candles([.. values.Select(v => new Candle(v, v + 2, v - 1, v + 1))], 120, 50);
        Assert.Equal((0, 120), (candles[0].BodyLeft, candles[^1].BodyLeft + candles[^1].BodyWidth));
        Assert.All(candles, c => Assert.True(c.WickTop >= 0 && c.WickBottom <= 50 && c.BodyHeight >= 1 && c.Rises));
    }

    /// <summary>A quarter's thirteen weeks stood as thirteen blocks, each as wide as a thirteenth of the card.</summary>
    [Fact]
    public void S23969_a_few_candles_in_a_wide_card_stay_slim_from_side_to_side_each_in_its_own_part()
    {
        var weeks = Enumerable.Range(0, 13).Select(i => new Candle(i, i + 2, i - 1, i + 1)).ToList();
        foreach (var (width, body) in new (double, double)[] { (276, 11), (496, 19) })
        {
            var candles = MeterTrends.Candles(weeks, width, 76);
            Assert.All(candles, c => Assert.Equal((body, c.BodyLeft + (body / 2)), (c.BodyWidth, c.WickX)));
            Assert.Equal((0, width), (candles[0].BodyLeft, candles[^1].BodyLeft + candles[^1].BodyWidth));

            // The pointer over a candle is in that candle's part of the width (a stock's hover, by equal parts).
            Assert.All(candles.Select((c, i) => (c, i)), p => Assert.Equal(p.i, (int)(p.c.WickX / width * 13)));
        }
    }

    [Fact]
    public void S22632_periods_still_to_come_keep_their_room_and_a_wick_stands_on_whole_dips()
    {
        var known = Enumerable.Range(0, 3).Select(i => new Candle(i, i + 2, i - 1, i + 1)).ToList();
        var candles = MeterTrends.Candles(known, 276, 76, ahead: 75);
        Assert.NotEmpty(candles);
        Assert.All(candles, c => Assert.InRange(c.BodyWidth, 1, 16));
        Assert.True(candles[^1].BodyLeft + candles[^1].BodyWidth < 30);
        Assert.All(MeterTrends.Candles(known, 100, 76), c => Assert.Equal(0.5, c.WickX % 1));

        double[] values = [1, 2, 3];
        Assert.True(MeterTrends.Bars(values, 276, 76, 75)[^1].X < 30);
        Assert.Equal(276 * 2 / 77.0, MeterTrends.Line(values, 276, 76, 75)[^1].X, 6);
        Assert.Equal(276, MeterTrends.Line(values, 276, 76)[^1].X, 6);
        Assert.Equal(3 / 78.0, new MeterTrend(values, ColourRole.Gain) { Ahead = 75 }.Filled, 6);

        // Candles are fewer than the values they are of: their own count is what is drawn.
        Assert.Equal(1 / 4.0, new MeterTrend(values, ColourRole.Gain, TrendLook.Candles) { Periods = [known[0]], Ahead = 3 }.Filled, 6);
    }
}
