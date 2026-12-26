using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-23966] [S-23967] [S-23968] The candles of a history of prices alone, and what the pointer over a graph is on.</summary>
public sealed class StockHistoryTests
{
    private static readonly Locale En = Locale.En;

    private static readonly StockConfig Rates = new() { Shows = StockShows.ExchangeRate };

    /// <summary>The working days up to Tuesday 22 December 2026, rate i the i-th of <paramref name="rates"/>.</summary>
    private static PairRate Pair(params double[] rates)
    {
        var days = new List<DateOnly>();
        for (var day = new DateOnly(2026, 12, 22); days.Count < rates.Length; day = day.AddDays(-1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                days.Insert(0, day);
            }
        }

        return new PairRate("CHF", "EUR", rates[^1], null, rates, days[^1]) { Days = days };
    }

    private static DateTimeOffset Noon(int month, int day) => new(2026, month, day, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void S23966_a_rate_s_candle_is_a_week_from_the_rate_before_it_to_its_last()
    {
        // Two weeks from Monday the 7th, and the Monday and Tuesday of the one under way.
        var spans = StockHistory.Of(Rates, Pair(1.00, 1.03, 0.99, 1.01, 1.02, 1.05, 1.04, 1.06, 1.01, 1.00, 1.02, 1.03), TimeSpan.Zero);
        Assert.Equal(
            [new Candle(1.00, 1.03, 0.99, 1.02), new Candle(1.02, 1.06, 1.00, 1.00), new Candle(1.00, 1.03, 1.00, 1.03)],
            spans.Select(s => s.Candle));
        Assert.Equal([(Noon(12, 7), Noon(12, 11)), (Noon(12, 14), Noon(12, 18)), (Noon(12, 21), Noon(12, 22))], spans.Select(s => (s.From, s.To)));
        Assert.All(spans, s => Assert.True(s.Days));
    }

    [Fact]
    public void S23966_the_central_bank_s_ninety_days_are_a_quarter_s_weeks_and_end_at_the_rate()
    {
        var rates = Enumerable.Range(0, 63).Select(i => 1 + (Math.Sin(i) / 100)).ToArray();
        var facts = StockFactRules.Rate(En, Rates, Pair(rates));
        Assert.Equal(TrendLook.Candles, facts.Trend!.Look);
        Assert.InRange(facts.Trend.Periods.Count, 13, 14);
        Assert.Equal((rates[0], rates[^1]), (facts.Trend.Periods[0].Open, facts.Trend.Periods[^1].Close));
    }

    [Theory]
    [InlineData(5, 288, 48)] // a day, a price every five minutes: half an hour
    [InlineData(60, 120, 30)] // five days by the hour: four hours
    [InlineData(60, 720, 90)] // a month by the hour: eight hours
    [InlineData(60, 2208, 92)] // three months by the hour: a day
    [InlineData(1440, 364, 52)] // a year by the day: a week
    [InlineData(1440, 1820, 65)] // five years by the day: four weeks
    public void S23966_a_coin_s_period_follows_the_time_between_its_prices(int minutes, int count, int candles)
    {
        var start = new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);
        var spans = StockHistory.Made([.. Enumerable.Range(0, count).Select(i => (start.AddMinutes((double)i * minutes), 100.0 + (i % 7)))], null);
        Assert.InRange(spans.Count, candles, candles + 1);
        Assert.All(spans.Skip(1).Zip(spans), pair => Assert.Equal(pair.Second.Candle.Close, pair.First.Candle.Open));
    }

    /// <summary>The close the service puts before a listed symbol's bars is what the first candle opens at, and no candle.</summary>
    [Fact]
    public void S23966_a_symbol_without_open_high_and_low_has_its_candles_made_from_the_previous_close_on()
    {
        QuoteBar[] bars = [new(0, 95), .. Enumerable.Range(0, 24).Select(i => new QuoteBar(i * 300, 100 + (i % 3)))];
        var quote = new TickerQuote("VTSAX", "Fund", 101, 1, "USD", 2, bars, TradingSessions.None);
        var spans = StockHistory.Of(new StockConfig(), quote, TimeZoneInfo.Utc);
        Assert.Equal(4, spans.Count);
        Assert.Equal(95, spans[0].Candle.Open);
        Assert.Equal(25, StockHistory.Of(new StockConfig { Chart = ChartType.Bars }, quote, TimeZoneInfo.Utc).Count);
    }

    [Fact]
    public void S23968_a_history_too_short_for_periods_has_a_candle_a_price_and_one_price_no_graph()
    {
        var spans = StockHistory.Of(Rates, Pair(1.00, 1.02, 1.01), TimeSpan.Zero);
        Assert.Equal([Candle.Point(1.00), new Candle(1.00, 1.02, 1.00, 1.02), new Candle(1.02, 1.02, 1.01, 1.01)], spans.Select(s => s.Candle));
        Assert.Null(StockFactRules.Rate(En, Rates, Pair(1.02)).Trend);
    }

    [Fact]
    public void S23967_the_pointer_is_on_the_candle_it_is_over_and_a_line_s_point_nearest()
    {
        Assert.Equal([0, 0, 1, 2, 2], new double[] { -5, 99, 101, 299, 400 }.Select(x => StockHistory.Under(TrendLook.Candles, x, 300, 3)!.Value));
        Assert.Equal([0, 1, 2], new double[] { 70, 80, 299 }.Select(x => StockHistory.Under(TrendLook.Line, x, 300, 3)!.Value));
        Assert.Null(StockHistory.Under(TrendLook.Candles, 5, 0, 3));
        Assert.Null(StockHistory.Under(TrendLook.Bars, 5, 300, 0));
    }

    [Fact]
    public void S23967_a_day_pointed_at_elsewhere_is_its_own_week_and_the_caption_names_the_week()
    {
        var spans = StockHistory.Of(Rates, Pair(1.00, 1.03, 0.99, 1.01, 1.02, 1.05, 1.04, 1.06, 1.01, 1.00, 1.02, 1.03), TimeSpan.Zero);

        // Monday the 14th is nearer to the week before's Friday than to its own.
        Assert.Equal(1, StockHistory.Nearest(spans, Noon(12, 14)));
        Assert.Null(StockHistory.Nearest(spans, Noon(12, 6)));
        var now = new DateTimeOffset(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);
        Assert.Equal("Dec 14 – Dec 18", StockHistory.Caption(En, spans[1], now));

        // A day, a bar's moment, and a period inside a day.
        var day = Noon(12, 14);
        Assert.Equal(LocaleFormat.Date(En, new DateOnly(2026, 12, 14), DateStyle.WeekdayMonthDayShort), StockHistory.Caption(En, new(day, day, default, Days: true), now));
        Assert.Contains(LocaleFormat.Time(En, day.DateTime), StockHistory.Caption(En, new(day, day, default), now));
        Assert.Contains($"{LocaleFormat.Time(En, day.DateTime)} – {LocaleFormat.Time(En, day.AddMinutes(25).DateTime)}", StockHistory.Caption(En, new(day, day.AddMinutes(25), default), now));
    }
}
