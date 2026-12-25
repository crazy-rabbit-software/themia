using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-21101]..[S-21110] What the Stocks widget says, before any size: the facts of a quote, a rate or neither.</summary>
public sealed class StockFactsTests
{
    /// <summary>Tuesday 22 December 2026, 10:42 in a zone an hour ahead of UTC.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 42, 0, TimeSpan.FromHours(1));

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(1), "test", "test");

    private static readonly Locale En = Locale.En;

    private static long At(int day, int hour, int minute = 0) => new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(1)).ToUnixTimeSeconds();

    private static TradingSessions Hours(int day) => new(null, new SessionWindow(At(day, 15, 30), At(day, 22)), null);

    /// <summary>Monday's bars, 412.40 the close before them where <paramref name="anchored"/>.</summary>
    private static TickerQuote Quote(double? change = 1.51, bool anchored = true, TradingSessions? sessions = null, double price = 418.62)
    {
        List<QuoteBar> bars = [new(At(21, 15, 30), 413), new(At(21, 17), 410.5), new(At(21, 19), 421.3), new(At(21, 21, 55), price)];
        if (anchored)
        {
            bars.Insert(0, new(At(21, 15, 30), 412.4));
        }

        return new TickerQuote("MSFT", "Microsoft", price, change, "USD", 2, bars, sessions ?? TradingSessions.None);
    }

    private static MeterFacts Of(TickerQuote quote, StockConfig? config = null, DateTimeOffset? now = null)
        => StockFactRules.Stock(En, config ?? new StockConfig { Symbol = "MSFT" }, "MSFT", quote, now ?? Now, Zone);

    [Fact]
    public void S21101_a_price_is_the_headline_and_with_shares_their_worth_is_the_price_smaller_beside()
    {
        var price = Of(Quote());
        Assert.Equal(("MSFT", "418.62", null), (price.Title, price.Figure.Value, price.Detail));
        Assert.Equal(ColourRole.TextPrimary, price.Role);

        // WR-133: the worth leads, one share's price smaller beside it.
        var held = Of(Quote(), new StockConfig { Symbol = "MSFT", SharesOwned = 10 });
        Assert.Equal(("4,186.20", "4,186", "418.62"), (held.Figure.Value, held.Figure.Least, held.Detail!.Value));
    }

    [Fact]
    public void S20091_a_price_quoted_in_pence_reads_in_pounds_as_its_worth_does()
    {
        var listed = MarketQuote.Listed(QuoteRange.Day, "GBp", 2, 412.34, null, null, [])!;
        var quote = new TickerQuote("VOD.L", "Vodafone", listed.Price, listed.ChangePercent, listed.Currency, listed.PriceHint, listed.Bars, TradingSessions.None);
        var held = StockFactRules.Stock(En, new StockConfig { Symbol = "VOD.L", SharesOwned = 1000 }, "VOD.L", quote, Now, Zone);
        Assert.Equal(("4,123.40", "4.1234"), (held.Figure.Value, held.Detail!.Value));
        Assert.Contains("4,123.40 GBP", held.Tooltip);
    }

    [Theory]
    [InlineData(1.51, "+1.51%", ColourRole.Gain)]
    [InlineData(-0.8, "\u22120.80%", ColourRole.Critical)]
    [InlineData(0.0, "0.00%", ColourRole.TextSecondary)]
    [InlineData(-0.004, "0.00%", ColourRole.TextSecondary)]
    [InlineData(0.0049, "0.00%", ColourRole.TextSecondary)]
    public void S21103_a_change_is_signed_and_coloured_by_what_it_reads(double change, string text, ColourRole role)
    {
        // WR-168: the graph takes the change's own colour.
        var facts = Of(Quote(change));
        Assert.Equal((text, role, role), (facts.Change!.Text, facts.Change.Role, facts.Trend!.Role));
    }

    [Fact]
    public void S21103_the_money_is_the_holding_s_or_one_share_s_and_none_without_a_change()
    {
        Assert.Contains("+6.23", Of(Quote()).Tooltip);
        Assert.Contains("+62.27", Of(Quote(), new StockConfig { SharesOwned = 10 }).Tooltip);
        Assert.Null(Of(Quote(change: null)).Change);
        Assert.Null(Of(Quote(double.NaN)).Change);
    }

    [Theory]
    [InlineData(21, "today")]
    [InlineData(22, "yesterday")]
    [InlineData(24, "Monday")]
    [InlineData(29, "Dec 21")]
    public void S21103_a_day_is_named_by_its_last_trade(int today, string span)
    {
        var facts = Of(Quote(), now: Now.AddDays(today - 22));
        Assert.Equal($"+1.51% {span}", facts.Contexts[0].Text);
        Assert.Contains($"+1.51% {span}", facts.Tooltip);
    }

    [Fact]
    public void S21103_a_longer_span_is_its_length_and_a_coin_s_day_is_24_hours()
    {
        Assert.Equal(("in 3 months", "3 months"), StockFactRules.Span(En, QuoteRange.ThreeMonths, coin: false, Now, Now, Zone));
        Assert.Equal(("in 24 hours", "24 hours"), StockFactRules.Span(En, QuoteRange.Day, coin: true, Now, Now, Zone));
        Assert.Equal((string.Empty, string.Empty), StockFactRules.Span(En, QuoteRange.Day, coin: false, null, Now, Zone));
    }

    [Fact]
    public void S21104_no_bar_or_one_draws_no_graph()
    {
        Assert.Null(Of(Quote() with { Bars = [] }).Trend);
        Assert.Null(Of(Quote() with { Bars = [new(At(21, 16), 5)] }).Trend);
    }

    [Fact]
    public void S21104_candles_are_drawn_from_whole_periods_only_and_reach_their_highest()
    {
        var config = new StockConfig { Symbol = "MSFT", Chart = ChartType.Candles };
        Assert.Empty(Of(Quote(), config).Trend!.Periods);

        // The close the service puts in front of the bars is no trade of the span.
        var quote = Quote();
        var whole = quote with { Bars = [.. quote.Bars.Select(b => b with { Ohlc = new Candle(b.Close, b.Close + 1, b.Close - 1, b.Close) })] };
        var trend = Of(whole, config).Trend!;
        Assert.Equal((TrendLook.Candles, 4, 5), (trend.Look, trend.Periods.Count, trend.Values.Count));
        var bars = Of(whole, new StockConfig { Symbol = "MSFT", Chart = ChartType.Bars }).Trend!;
        Assert.Equal((TrendLook.Bars, 0), (bars.Look, bars.Periods.Count));
        Assert.Equal(TrendLook.Area, Of(whole, new StockConfig { Chart = ChartType.Area }).Trend!.Look);
    }

    [Theory]
    [InlineData("en", "+1.51%")]
    [InlineData("de", "+1,51\u00A0%")]
    public void S21103_percentages_times_and_how_long_ago_are_the_app_s_own_wording(string code, string percent)
    {
        var locale = LanguageResolver.FromTag(code)!.Value;
        Assert.Equal(percent, StockFactRules.Percent(locale, 1.51, 2));
        Assert.Equal("+" + LocaleFormat.Percent(locale, 1.51, 2), StockFactRules.Percent(locale, 1.51, 2));
        Assert.Equal("\u2212" + LocaleFormat.Percent(locale, 0.8, 2), StockFactRules.Percent(locale, -0.8, 2));
    }

    /// <summary>One bar without its open, high and low turned the whole graph into bars.</summary>
    [Fact]
    public void S21112_a_bar_without_its_prices_is_a_flat_candle_among_the_others()
    {
        var quote = Quote();
        var mixed = quote with { Bars = [.. quote.Bars.Select((b, i) => i == 2 ? b : b with { Ohlc = new Candle(b.Close, b.Close + 1, b.Close - 1, b.Close) })] };
        var trend = Of(mixed, new StockConfig { Symbol = "MSFT" }).Trend!;
        Assert.Equal((TrendLook.Candles, 4), (trend.Look, trend.Periods.Count));
        Assert.Equal(Candle.Point(quote.Bars[2].Close), trend.Periods[1]);
    }

    /// <summary>Two bars into the day, each was as wide as half the card.</summary>
    [Fact]
    public void S21112_a_day_under_way_leaves_the_room_of_its_bars_to_come()
    {
        var start = At(21, 9);
        QuoteBar Bar(int i) => new(start + (i * 300), 400 + i, new Candle(400, 402, 399, 400 + i));
        var day = Quote() with { Bars = [.. Enumerable.Range(0, 3).Select(Bar)], Sessions = new TradingSessions(null, new SessionWindow(start, start + (78 * 300)), null) };
        var config = new StockConfig { Symbol = "MSFT", Range = QuoteRange.Day };
        Assert.Equal(75, Of(day, config).Trend!.Ahead);
        Assert.Equal(0, Of(day with { Bars = [.. Enumerable.Range(0, 78).Select(Bar)] }, config).Trend!.Ahead);
        Assert.Equal(0, Of(day, new StockConfig { Symbol = "MSFT", Range = QuoteRange.FiveDays }).Trend!.Ahead);
        Assert.Equal(0, Of(day with { Sessions = TradingSessions.None }, config).Trend!.Ahead);
    }

    [Fact]
    public void S21106_without_a_price_the_name_and_why_stand_and_no_graph()
    {
        var facts = StockFactRules.Nothing(["MSFT"], "No network");
        Assert.Equal(("--", ColourRole.TextTertiary, true, "No network"), (facts.Figure.Value, facts.Role, facts.Bare, facts.Contexts[0].Text));
        Assert.Null(facts.Trend);
        Assert.Equal("MSFT · No network", facts.Tooltip);
    }

    [Fact]
    public void S21110_a_moment_pointed_at_is_the_headline_then_and_the_moment_in_the_change_s_place()
    {
        var then = StockFactRules.At(Of(Quote(-1.5), new StockConfig { SharesOwned = 10 }), "4,120.00", "412.00", "14:35");
        Assert.Equal(("4,120.00", "14:35", "412.00", ColourRole.Critical), (then.Figure.Value, then.Change!.Text, then.Detail!.Value, then.Trend!.Role));
        Assert.Equal(ColourRole.TextSecondary, then.Change.Role);
    }

    [Theory]
    [InlineData(4186.2, "4,186")]
    [InlineData(418.62, "418.6")]
    [InlineData(152_300.0, "152k")]
    [InlineData(1_520_000.0, "1.52M")]
    [InlineData(999_700.0, "1.00M")]
    public void S21101_a_narrow_card_s_headline_is_rounded(double sum, string text) => Assert.Equal(text, StockFactRules.Short(En, sum));

    [Fact]
    public void S20746_a_price_that_is_down_is_never_led_by_a_rising_line()
    {
        // No glyph leads it any more: the graph and the change take the direction's colour, the figure none.
        var facts = Of(Quote(-1.57));
        Assert.Equal((ColourRole.Critical, ColourRole.TextPrimary), (facts.Trend!.Role, facts.Role));
    }

    [Fact]
    public void S20093_the_print_outside_the_hours_is_on_the_hover_with_extended_hours_on()
    {
        var sessions = new TradingSessions(null, new SessionWindow(At(22, 15, 30), At(22, 22)), new SessionWindow(At(22, 22), At(23, 2)));
        var quote = Quote(sessions: sessions) with { Bars = [new(At(22, 20), 410), new(At(22, 21, 55), 418.62), new(At(22, 22, 30), 419.1)] };
        Assert.Contains("After hours 419.10 USD", Of(quote, new StockConfig { ShowExtendedHours = true }, Now.AddHours(12)).Tooltip);
        Assert.DoesNotContain("After hours 419.10", Of(quote, new StockConfig(), Now.AddHours(12)).Tooltip);
    }

    [Fact]
    public void S21108_S23960_the_title_bar_says_the_change_then_the_price_with_its_currency_then_less_and_no_text_moves_with_the_value()
    {
        static string[] Said(MeterFacts facts) => [.. MeterLayout.Overview(facts).Words.Select(w => string.Concat(w.Select(r => r.Text)).Trim())];
        var owned = new StockConfig { SharesOwned = 10 };
        Assert.Equal(["+1.51%   418.62   4,186.20 USD", "+1.51%   4,186.20 USD", "+1.51%   4,186 USD", "4,186.20 USD", "4,186 USD"], Said(Of(Quote(), owned)));

        // The change alone stands after the name: a wording without it has nothing there.
        Assert.Equal([1, 1, 1, 0, 0], MeterLayout.Overview(Of(Quote(), owned)).Words.Select(w => w.Count(r => r.AfterName)));
        Assert.All(MeterLayout.Overview(Of(Quote(), owned)).Words.SelectMany(w => w).Where(r => r.AfterName), r => Assert.Equal("+1.51%", r.Text));

        // The widest of every wording is the same for another price and change of as many digits.
        Assert.Equal(Said(MeterLayout.Widest(Of(Quote(), owned))), Said(MeterLayout.Widest(Of(Quote(-0.2, price: 401.11), owned))));

        // An old answer is dimmed, its gain too.
        var old = StockFactRules.Stock(En, new StockConfig(), "MSFT", Quote(), Now, Zone, "38 min ago");
        Assert.DoesNotContain(MeterLayout.Overview(old).Words.SelectMany(w => w), r => r.Role == ColourRole.Gain);
    }
}
