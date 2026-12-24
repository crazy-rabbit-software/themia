using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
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

    private static StockFacts Of(TickerQuote quote, StockConfig? config = null, DateTimeOffset? now = null)
        => StockFactRules.Stock(En, config ?? new StockConfig { Symbol = "MSFT" }, "MSFT", quote, now ?? Now, Zone);

    [Fact]
    public void S21101_a_price_is_the_headline_and_with_shares_their_worth_is_the_price_smaller_beside()
    {
        var price = Of(Quote());
        Assert.Equal(("MSFT", "Microsoft", "418.62", "USD", string.Empty), (price.Title, price.Name, price.Figure, price.Unit, price.Detail));
        Assert.Equal(ColourRole.TextPrimary, price.FigureRole);

        // WR-133: never two rows that say the same: the worth leads, the price is a detail.
        var held = Of(Quote(), new StockConfig { Symbol = "MSFT", SharesOwned = 10 });
        Assert.Equal(("4,186.20", "10 × 418.62"), (held.Figure, held.Detail));
        Assert.Equal(ColourRole.TextPrimary, held.FigureRole);
    }

    [Fact]
    public void S20091_a_price_quoted_in_pence_reads_in_pounds_as_its_worth_does()
    {
        var listed = MarketQuote.Listed(QuoteRange.Day, "GBp", 2, 412.34, null, null, [])!;
        var quote = new TickerQuote("VOD.L", "Vodafone", listed.Price, listed.ChangePercent, listed.Currency, listed.PriceHint, listed.Bars, TradingSessions.None);
        var held = StockFactRules.Stock(En, new StockConfig { Symbol = "VOD.L", SharesOwned = 1000 }, "VOD.L", quote, Now, Zone);
        Assert.Equal(("4,123.40", "GBP", "1,000 × 4.1234"), (held.Figure, held.Unit, held.Detail));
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
        Assert.Equal((text, role, role), (facts.Change.Percent, facts.Change.Role, facts.Trend));
    }

    [Fact]
    public void S21103_the_money_is_the_holding_s_or_one_share_s_and_none_without_a_change()
    {
        Assert.Equal("+6.23", Of(Quote()).Change.Money);
        Assert.Equal("+62.27", Of(Quote(), new StockConfig { SharesOwned = 10 }).Change.Money);
        Assert.Equal(StockChange.None, Of(Quote(change: null)).Change);
        Assert.Equal("--", Of(Quote(change: null)).Tight);
        Assert.Equal(StockChange.None, Of(Quote(double.NaN)).Change);
    }

    [Theory]
    [InlineData(21, "today", "today")]
    [InlineData(22, "yesterday", "yesterday")]
    [InlineData(24, "Monday", "Mon")]
    [InlineData(29, "Dec 21", "Dec 21")]
    public void S21103_a_day_is_named_by_its_last_trade(int today, string span, string brief)
    {
        var facts = Of(Quote(), now: Now.AddDays(today - 22));
        Assert.Equal((span, brief), (facts.Change.Span, facts.Change.Brief));
    }

    [Fact]
    public void S21103_a_longer_span_is_its_length_and_a_coin_s_day_is_24_hours()
    {
        Assert.Equal(("in 3 months", "3 months"), StockFactRules.Span(En, QuoteRange.ThreeMonths, coin: false, Now, Now, Zone));
        Assert.Equal(("in 24 hours", "24 hours"), StockFactRules.Span(En, QuoteRange.Day, coin: true, Now, Now, Zone));
        Assert.Equal((string.Empty, string.Empty), StockFactRules.Span(En, QuoteRange.Day, coin: false, null, Now, Zone));
    }

    [Fact]
    public void S21102_the_market_s_state_is_said_from_the_hours_the_source_sends_and_never_guessed()
    {
        string State(TickerQuote quote, DateTimeOffset now, StockConfig? config = null) => StockFactRules.State(En, config ?? new StockConfig(), quote, now, Zone);
        var today = Quote(sessions: Hours(22));
        Assert.Equal("Opens 3:30 PM", State(today, Now));
        Assert.Equal("Closes 10:00 PM", State(today, Now.AddHours(6)));
        Assert.Equal("Closed", State(today, Now.AddHours(12)));

        // Tomorrow's opening is not today's: closed. No hours sent: nothing at all.
        Assert.Equal("Closed", State(Quote(sessions: Hours(23)), Now));
        Assert.Equal(string.Empty, State(Quote(), Now));

        // Switched off, and a coin, which never closes.
        Assert.Equal(string.Empty, State(today, Now, new StockConfig { HiddenParts = [StockPart.MarketState] }));
        Assert.Equal(string.Empty, State(today, Now, new StockConfig { Market = QuoteMarket.Crypto }));
    }

    [Fact]
    public void S21104_what_the_change_counts_from_is_known_only_where_the_source_puts_it_in_front()
    {
        var anchored = Of(Quote()).History;
        Assert.Equal((412.4, new StockFact("Previous close", "412.40")), (anchored.Base, anchored.BaseFact));
        Assert.Equal(5, anchored.Values.Count);

        // Its bars alone: the first bar is no previous close.
        var bare = Of(Quote(anchored: false)).History;
        Assert.Null(bare.Base);
        Assert.Null(bare.BaseFact);

        // A longer span counts from its first bar.
        Assert.Equal("3 months ago", Of(Quote(anchored: false), new StockConfig { Range = QuoteRange.ThreeMonths }).History.BaseFact!.Name);
    }

    [Fact]
    public void S21104_the_highest_and_the_lowest_are_the_day_s_own_with_their_time()
    {
        var history = Of(Quote()).History;
        Assert.Equal((421.3, 3, "High 421.30", "High 421.30 at 7:00 PM"), (history.High!.Value, history.High.Index, history.High.Text, history.High.Timed));
        Assert.Equal((410.5, 2, "Low 410.50"), (history.Low!.Value, history.Low.Index, history.Low.Text));

        // Under what the shares are worth the highest says it is one share's; the lowest beside it need not.
        var held = Of(Quote(), new StockConfig { SharesOwned = 10 }).History;
        Assert.Equal(("High 421.30 per share", "Low 410.50"), (held.High!.Text, held.Low!.Text));

        // Nothing moved: no highest and no lowest.
        var flat = Quote() with { Bars = [new(At(21, 16), 5), new(At(21, 17), 5)] };
        Assert.Null(Of(flat).History.High);
        Assert.True(Of(flat).History.Draws);
    }

    [Fact]
    public void S21104_no_bar_or_one_draws_no_graph()
    {
        Assert.False(Of(Quote() with { Bars = [] }).History.Draws);
        Assert.False(Of(Quote() with { Bars = [new(At(21, 16), 5)] }).History.Draws);
    }

    [Fact]
    public void S21104_candles_are_drawn_from_whole_periods_only_and_reach_their_highest()
    {
        var config = new StockConfig { Symbol = "MSFT", Chart = ChartType.Candles };
        Assert.Null(Of(Quote(), config).History.Periods);

        var quote = Quote();
        var whole = quote with { Bars = [.. quote.Bars.Select(b => b with { Ohlc = new Candle(b.Close, b.Close + 1, b.Close - 1, b.Close) })] };
        var history = Of(whole, config).History;
        Assert.Equal((4, 422.3), (history.Periods!.Count, history.High!.Value));
        Assert.Null(Of(whole).History.Periods);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void S21104_the_times_stand_on_full_hours_never_more_than_asked(int most)
    {
        var times = Enumerable.Range(0, 79).Select(i => new DateTime(2026, 12, 21, 15, 30, 0).AddMinutes(5 * i)).ToList();
        var ticks = StockFactRules.Ticks(En, QuoteRange.Day, times, 1, most);
        Assert.InRange(ticks.Count, 2, most);
        Assert.All(ticks, t => Assert.Contains(t.Text, Enumerable.Range(0, 24).Select(h => LocaleFormat.Hour(En, h))));
        Assert.All(ticks, t => Assert.Equal(0, times[(int)t.At - 1].Minute));
        Assert.Empty(StockFactRules.Ticks(En, QuoteRange.Day, [], 0, most));
    }

    [Fact]
    public void S21105_the_named_facts_are_the_ones_the_source_has()
    {
        StockFact[] both =
        [
            new("Trading hours", "3:30 PM to 10:00 PM") { Brief = "Hours", BriefValue = "3:30 PM–10:00 PM", Held = "10:48 AM–10:48 AM" },
            new("Last trade", "yesterday 9:55 PM") { Brief = "Traded", Held = "yesterday 10:48 AM" },
        ];
        Assert.Equal(both, Of(Quote(sessions: Hours(22))).Facts);
        Assert.Equal(["Last trade"], Of(Quote()).Facts.Select(f => f.Name));

        // A year's bars are days, not trades; a coin has no hours and always trades.
        Assert.Empty(Of(Quote(), new StockConfig { Range = QuoteRange.Year }).Facts);
        Assert.Empty(Of(Quote(sessions: Hours(22)), new StockConfig { Market = QuoteMarket.Crypto }).Facts);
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
        var facts = StockFactRules.Stock(locale, new StockConfig { Range = QuoteRange.SixMonths }, "MSFT", Quote(anchored: false), Now, Zone);
        Assert.Equal(LocaleFormat.Relative(locale, RelativeUnit.Month, -6), facts.History.BaseFact!.Name);
        var day = StockFactRules.Stock(locale, new StockConfig(), "MSFT", Quote(), Now, Zone);
        Assert.Contains(day.Facts, f => f.Value.EndsWith(LocaleFormat.Time(locale, new TimeOnly(21, 55)), StringComparison.Ordinal));
    }

    [Fact]
    public void S21111_the_gain_since_the_shares_were_bought_comes_first_in_its_own_colour()
    {
        var up = Of(Quote(-1.51), new StockConfig { SharesOwned = 10, BuyPrice = 356 }).Facts;
        Assert.Equal([new StockFact("Total gain", "+626.20 · +17.59%", ColourRole.Gain) { Brief = "Gain", BriefValue = "+626.20", Held = "−88,888.88" }, new StockFact("Bought at", "356.00")], up.Take(2));
        Assert.Equal(ColourRole.Critical, Of(Quote(), new StockConfig { SharesOwned = 10, BuyPrice = 500 }).Facts[0].Role);

        // One without the other says nothing.
        Assert.DoesNotContain(Of(Quote(), new StockConfig { BuyPrice = 356 }).Facts, f => f.Name == "Total gain");
        Assert.DoesNotContain(Of(Quote(), new StockConfig { SharesOwned = 10 }).Facts, f => f.Name == "Total gain");
    }

    [Fact]
    public void S21111_a_stored_buy_price_is_kept_by_a_copy_and_an_unusable_one_is_none_said()
    {
        Assert.Equal(356, ((StockConfig)new StockConfig { BuyPrice = 356 }.Clone()).BuyPrice);
        var bad = new StockConfig { SharesOwned = 10, BuyPrice = -3 };
        Assert.Single(bad.Repair());
        Assert.Equal((10, null), (bad.SharesOwned, bad.BuyPrice));
    }

    [Fact]
    public void S21106_without_a_price_the_name_and_why_stand_and_no_graph()
    {
        var facts = StockFactRules.Nothing(Locale.En, "MSFT", "MSFT", "MSFT", "Microsoft", "No network");
        Assert.Equal(("--", ColourRole.TextTertiary, "No network"), (facts.Figure, facts.FigureRole, facts.Change.Instead));
        Assert.False(facts.History.Draws);
        Assert.Equal("MSFT · No network", facts.Tooltip);
    }

    [Fact]
    public void S20093_the_print_outside_the_hours_takes_the_state_s_place_with_extended_hours_on()
    {
        var sessions = new TradingSessions(null, new SessionWindow(At(22, 15, 30), At(22, 22)), new SessionWindow(At(22, 22), At(23, 2)));
        var quote = Quote(sessions: sessions) with { Bars = [new(At(22, 20), 410), new(At(22, 21, 55), 418.62), new(At(22, 22, 30), 419.1)] };
        var late = Now.AddHours(12);
        Assert.Equal("After hours 419.10", StockFactRules.State(En, new StockConfig { ShowExtendedHours = true }, quote, late, Zone));
        Assert.Equal("Closed", StockFactRules.State(En, new StockConfig(), quote, late, Zone));
        Assert.Contains("After hours 419.10 USD", Of(quote, new StockConfig { ShowExtendedHours = true }, late).Tooltip);
    }

    [Fact]
    public void S21110_a_moment_pointed_at_is_the_headline_then_and_the_moment_in_the_change_s_place()
    {
        var then = StockFactRules.At(Of(Quote(-1.5), new StockConfig { SharesOwned = 10 }), "4,120.00", "412.00", "14:35");
        Assert.Equal(("4,120.00", "14:35", "412.00", ColourRole.Critical), (then.Figure, then.Change.Instead, then.Detail, then.Trend));
    }

    [Theory]
    [InlineData(0.987, "88,888.88")]
    [InlineData(418.62, "88,888.88")]
    [InlineData(9999.0, "88,888.88")]
    [InlineData(12_345.6, "888,888.88")]
    public void S21125_every_worth_under_100_000_is_held_at_one_width_a_longer_at_its_own(double price, string held)
    {
        var facts = Of(Quote(price: price), new StockConfig { SharesOwned = 10 });
        Assert.Equal(held, facts.FigureHeld);
        Assert.Equal("10 × 88,888.88", facts.DetailHeld);
        Assert.Equal("88,888", facts.ShortHeld);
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
        Assert.Equal((ColourRole.Critical, ColourRole.TextPrimary), (facts.Trend, facts.FigureRole));
    }
}
