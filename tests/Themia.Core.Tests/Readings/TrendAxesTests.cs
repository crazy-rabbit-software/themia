using Themia.Core.Localization;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-24230]..[S-24233] The prices beside a history and the times under it.</summary>
public sealed class TrendAxesTests
{
    private static void Same(string[] expected, string[] said) => Assert.True(expected.SequenceEqual(said), $"{string.Join(" ", expected)}, said {string.Join(" ", said)}");

    private static double Ruler(string text) => text.Length * 6;

    private static readonly TrendLook[] Looks = Enum.GetValues<TrendLook>();

    /// <summary>Every span of a stock as its bars come: their spacing and how many, weekends and nights left out.</summary>
    private static readonly (string Name, TimeSpan Step, int Count, bool Trades)[] Spans =
    [
        ("day", TimeSpan.FromMinutes(5), 72, true), ("five days", TimeSpan.FromMinutes(30), 65, true), ("month", TimeSpan.FromDays(1), 22, true),
        ("three months", TimeSpan.FromDays(1), 64, true), ("half a year", TimeSpan.FromDays(1), 128, true), ("year", TimeSpan.FromDays(1), 252, true),
        ("two years", TimeSpan.FromDays(7), 104, false), ("five years", TimeSpan.FromDays(7), 260, false), ("ten years", TimeSpan.FromDays(30), 121, false),
        ("a coin's day", TimeSpan.FromMinutes(30), 48, false),
    ];

    private static List<DateTimeOffset> Moments(TimeSpan step, int count, bool trades)
    {
        List<DateTimeOffset> found = [];
        for (var at = new DateTimeOffset(2026, 12, 23, 21, 30, 0, TimeSpan.FromHours(1)); found.Count < count; at -= step)
        {
            var open = at.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && (step.TotalDays >= 1 || at.TimeOfDay is { TotalHours: >= 15.5 and <= 22 });
            if (open || !trades)
            {
                found.Add(at);
            }
        }

        found.Reverse();
        return found;
    }

    private static MeterTrend Trend(TrendLook look, IReadOnlyList<DateTimeOffset> times, double low = 400, double high = 430, Locale locale = Locale.En, double rate = 1, int ahead = 0)
    {
        double[] values = [.. times.Select((_, i) => low + ((high - low) * ((Math.Sin(i / 9.0) + 1) / 2)))];
        return new MeterTrend(values, ColourRole.Gain, look)
        {
            Periods = look == TrendLook.Candles ? [.. values.Select(v => new Candle(v, v + ((high - low) / 20), v - ((high - low) / 20), v + ((high - low) / 50)))] : [],
            Ahead = ahead,
            Axis = new TrendAxis(times, locale, rate, "418.62"),
        };
    }

    [Fact]
    public void S24230_nothing_written_is_on_the_graph_out_of_the_field_or_on_another_in_any_span_look_or_size()
    {
        foreach (var (name, step, count, trades) in Spans)
        {
            var times = Moments(step, count, trades);
            foreach (var look in Looks)
            {
                foreach (var alone in new[] { false, true })
                {
                    var trend = Trend(look, times, ahead: count == 72 ? 20 : 0);
                    for (var width = 20; width <= 800; width += 13)
                    {
                        for (var height = 20; height <= 400; height += 9)
                        {
                            var at = $"{name} {look} {width}x{height}";
                            var frame = TrendAxes.Of(trend, width, height, Ruler, alone);
                            Assert.True(frame.Width <= width && frame.Height <= height, at);
                            Assert.True(frame.Prices.Count == 0 && frame.Times.Count == 0 || (frame.Width >= TrendAxes.LeastWidth && frame.Height >= TrendAxes.LeastHeight), at);
                            Assert.True(frame.Prices.All(p => width - Ruler(p.Text) >= frame.Width + FamilySpace.S2 && p.Top >= 0 && p.Top + FamilyType.CaptionLine <= frame.Height), at);
                            Assert.True(frame.Prices.OrderByDescending(p => p.Top).Zip(frame.Prices.OrderByDescending(p => p.Top).Skip(1)).All(p => p.First.Top - p.Second.Top >= FamilyType.CaptionLine), at);
                            Assert.True(frame.Times.Count == 0 || frame.Height + FamilySpace.S1 + FamilyType.CaptionLine <= height, at);
                            Assert.True(frame.Times.All(t => t.Left >= 0 && t.Left + t.Width <= frame.Width), at);
                            Assert.True(frame.Times.Zip(frame.Times.Skip(1)).All(p => p.Second.Left >= p.First.Left + p.First.Width + FamilySpace.S4 && p.First.Text != p.Second.Text), at);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S24230_the_new_card_has_both_in_every_span_and_look_and_a_smaller_one_loses_the_times_first()
    {
        foreach (var (name, step, count, trades) in Spans)
        {
            foreach (var look in Looks)
            {
                var trend = Trend(look, Moments(step, count, trades));
                var whole = TrendAxes.Of(trend, 276, 78, Ruler);
                Assert.True(whole.Prices.Count >= (look == TrendLook.Bars ? 1 : 2) && whole.Times.Count >= 2, $"{name} {look}: {whole.Prices.Count} prices, {whole.Times.Count} times");
                var low = TrendAxes.Of(trend, 276, 58, Ruler);
                Assert.True(low.Prices.Count >= 1 && low.Times.Count == 0 && low.Height == 58, $"{name} {look}");
            }
        }

        var tiny = TrendAxes.Of(Trend(TrendLook.Candles, Moments(TimeSpan.FromDays(1), 22, true)), 90, 30, Ruler);
        Assert.Equal((90d, 30d, 0, 0), (tiny.Width, tiny.Height, tiny.Prices.Count, tiny.Times.Count));
    }

    [Fact]
    public void S24231_a_price_stands_where_the_graph_has_it()
    {
        // A candle's highest, a line's point and a bar's top of a value stand on the line of the same price.
        double[] values = [400, 410, 420, 430];
        var times = Moments(TimeSpan.FromDays(1), 4, false);
        foreach (var look in Looks)
        {
            var trend = new MeterTrend(values, ColourRole.Gain, look) { Periods = look == TrendLook.Candles ? [.. values.Select(Candle.Point)] : [], Axis = new(times, Locale.En) };
            var frame = TrendAxes.Of(trend, 300, 200, Ruler);
            var price = frame.Prices.Single(p => p.Text == "420");
            var drawn = look switch
            {
                TrendLook.Candles => MeterTrends.Candles(trend.Periods, frame.Width, frame.Height)[2].WickTop,
                TrendLook.Bars => MeterTrends.Bars(values, frame.Width, frame.Height)[2].Top,
                _ => MeterTrends.Line(values, frame.Width, frame.Height)[2].Y,
            };
            Assert.Equal(drawn, price.Line, 0.51);
            Assert.InRange(price.Top + (FamilyType.CaptionLine / 2) - price.Line, -5, 5);
        }
    }

    [Fact]
    public void S24231_the_prices_are_round_in_the_currency_shown_and_in_the_languages_own_figures()
    {
        var times = Moments(TimeSpan.FromDays(1), 64, true);
        string[] Of(double low, double high, double rate = 1, Locale locale = Locale.En) => [.. TrendAxes.Of(Trend(TrendLook.Line, times, low, high, locale, rate), 400, 120, Ruler).Prices.Select(p => p.Text)];
        Same(["400", "410", "420", "430"], Of(398, 431));
        Same(["90,000", "95,000", "100,000"], Of(88_000, 102_000));
        Same(["0.9200", "0.9250", "0.9300"], [.. Of(0.9181, 0.9312).Select(t => t.PadRight(6, '0'))]);
        Same(["1,20", "1,40", "1,60"], Of(1.15, 1.7, locale: Locale.De));

        // 398 to 431 dollars at 0.8 a dollar: 318 to 345 in the currency the card says.
        Same(["320", "330", "340"], Of(398, 431, 0.8));
        Assert.Empty(Of(5, 5));
    }

    [Fact]
    public void S24231_without_a_title_bar_the_newest_price_is_marked_and_no_round_one_touches_it()
    {
        var trend = Trend(TrendLook.Candles, Moments(TimeSpan.FromDays(1), 64, true));
        Assert.DoesNotContain(TrendAxes.Of(trend, 400, 120, Ruler).Prices, p => p.Last);
        var mark = Assert.Single(TrendAxes.Of(trend, 400, 120, Ruler, alone: true).Prices, p => p.Last);
        Assert.Equal("418.62", mark.Text);
    }

    [Fact]
    public void S24232_the_times_fit_the_span_hours_weekdays_dates_months_and_years()
    {
        string[] Of(string name, double width = 500, Locale locale = Locale.En)
        {
            var (_, step, count, trades) = Spans.Single(s => s.Name == name);
            return [.. TrendAxes.Of(Trend(TrendLook.Candles, Moments(step, count, trades), locale: locale), width, 120, Ruler).Times.Select(t => t.Text)];
        }

        Same(["4 PM", "5 PM", "6 PM", "7 PM", "8 PM", "9 PM"], Of("day"));
        Same(["16:00", "17:00", "18:00", "19:00", "20:00", "21:00"], Of("day", locale: Locale.De));
        Same(["Thu", "Fri", "Mon", "Tue", "Wed"], Of("five days"));
        Same(["Nov 30", "Dec 7", "Dec 14", "Dec 21"], Of("month"));
        Same(["Oct", "Nov", "Dec"], Of("three months"));
        Same(["Mar", "May", "Jul", "Sep", "Nov"], Of("year"));
        Same(["2023", "2024", "2025", "2026"], Of("five years"));
        Assert.All(Of("ten years"), t => Assert.Equal(4, t.Length));
        Assert.Contains("2026", Of("two years"));
    }

    [Fact]
    public void S24232_a_time_stands_under_the_first_bar_of_it()
    {
        var times = Moments(TimeSpan.FromDays(7), 260, false);
        foreach (var look in Looks)
        {
            var trend = Trend(look, times);
            var frame = TrendAxes.Of(trend, 600, 120, Ruler);
            foreach (var said in frame.Times)
            {
                var first = times.ToList().FindIndex(t => t.Year == int.Parse(said.Text, System.Globalization.CultureInfo.InvariantCulture));
                Assert.InRange(said.Left + (said.Width / 2) - MeterTrends.Middle(trend, first, frame.Width), -1, 1);
            }
        }
    }

    [Fact]
    public void S24233_a_history_without_an_axis_has_the_whole_field()
        => Assert.Equal(new TrendFrame(300, 80, [], []) with { Prices = [], Times = [] }, TrendAxes.Of(new MeterTrend([1, 2, 3], ColourRole.Gain), 300, 80, Ruler) with { Prices = [], Times = [] });
}
