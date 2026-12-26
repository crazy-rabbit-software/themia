using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-23961]..[S-23964] The currency a stock's figures are shown in: today's rate, for the title bar alone, its own where there is none.</summary>
public sealed class StockCurrencyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 10, 42, 0, TimeSpan.Zero);

    private static readonly RateDay Today = new(new(2026, 12, 21), new Dictionary<string, double> { ["USD"] = 1.25, ["CHF"] = 1, ["GBP"] = 0.8, ["JPY"] = 200 });

    /// <summary>The day before every currency was worth half: a figure converted by its history would show it.</summary>
    private static readonly RateTable Table = new([Today, new(new(2026, 12, 18), new Dictionary<string, double> { ["USD"] = 2.5, ["CHF"] = 1, ["GBP"] = 0.8, ["SEK"] = 10 })]);

    private static TickerQuote Quote(string currency = "USD", double price = 400) => new(
        "MSFT", "Microsoft", price, 2, currency, 2,
        [new(Now.AddHours(-20).ToUnixTimeSeconds(), 392), new(Now.AddHours(-19).ToUnixTimeSeconds(), 396), new(Now.AddHours(-18).ToUnixTimeSeconds(), price)],
        TradingSessions.None);

    private static Themia.Sdk.Readings.MeterFacts Facts(StockConfig config, TickerQuote quote, RateTable? table)
        => StockFactRules.Stock(Locale.En, config, "MSFT", quote, Now, TimeZoneInfo.Utc, rates: table);

    [Theory]
    [InlineData("CHF", "USD", "CHF", 0.8)] // through the euro
    [InlineData("EUR", "USD", "EUR", 0.8)]
    [InlineData("USD", "EUR", "USD", 1.25)]
    [InlineData("USD", "GBP", "USD", 1.5625)] // a quote in pence is in pounds by here
    [InlineData("", "USD", "USD", 1.0)]
    [InlineData("USD", "USD", "USD", 1.0)]
    public void S23961_today_s_rate_is_the_one_used(string chosen, string own, string code, double rate)
    {
        var shown = StockCurrency.Of(chosen, own, Table);
        Assert.Equal((code, rate), (shown.Code, Math.Round(shown.Rate, 6)));
        Assert.Equal(rate == 1 ? null : Today.Date, shown.Day);
    }

    [Theory]
    [InlineData("CHF", "TWD")] // the stock's own is not published
    [InlineData("SEK", "USD")] // no rate for it today, though there was one before
    [InlineData("CHF", "")]
    public void S23963_without_a_rate_the_stock_s_own_currency_stands(string chosen, string own)
    {
        var shown = StockCurrency.Of(chosen, own, Table);
        Assert.Equal((own, 1.0, null), (shown.Code, shown.Rate, shown.Day));
        Assert.Equal(own.Length == 0 ? string.Empty : " " + own, shown.Unit);
        Assert.Equal(400, shown.In(400));
        Assert.Equal(("USD", 1.0), (StockCurrency.Of("CHF", "USD", null).Code, StockCurrency.Of("CHF", "USD", null).Rate));
        Assert.Null(StockCurrency.Of("CHF", "USD", Table).In(null));
    }

    [Fact]
    public void S23961_the_price_is_converted_the_change_and_the_graph_are_not()
    {
        var own = Facts(new StockConfig { Symbol = "MSFT" }, Quote(), Table);
        var facts = Facts(new StockConfig { Symbol = "MSFT", Currency = "CHF" }, Quote(), Table);
        Assert.Equal(("400.00", " USD"), (own.Figure.Value, own.Figure.Unit));
        Assert.Equal(("320.00", " CHF"), (facts.Figure.Value, facts.Figure.Unit));
        Assert.Equal(own.Change, facts.Change);
        Assert.Equal(own.Trend!.Values, facts.Trend!.Values);

        // The hover keeps the stock's own and says the rate.
        Assert.Contains("400.00 USD", facts.Tooltip);
        Assert.Contains("1 USD = 0.8000 CHF", facts.Tooltip);
        Assert.DoesNotContain("1 USD", own.Tooltip);
    }

    [Fact]
    public void S23962_the_worth_and_a_moment_s_figures_are_in_the_same_currency_at_the_same_rate()
    {
        var config = new StockConfig { Symbol = "MSFT", Currency = "CHF", SharesOwned = 10 };
        var facts = Facts(config, Quote(), Table);
        Assert.Equal(("3,200.00", " CHF", "320.00"), (facts.Figure.Value, facts.Figure.Unit, facts.Detail!.Value));

        var shown = StockCurrency.Of("CHF", "USD", Table);
        var (value, price) = StockFactRules.Said(Locale.En, 10, 200, Quote(), shown);
        var then = StockFactRules.At(facts, value, price, "14:35");
        Assert.Equal(("1,600.00", " CHF", "160.00"), (then.Figure.Value, then.Figure.Unit, then.Detail!.Value));
        Assert.Equal(("160.00", string.Empty), StockFactRules.Said(Locale.En, null, 200, Quote(), shown));
    }

    [Fact]
    public void S23964_the_rates_are_asked_for_only_by_a_stock_in_a_chosen_currency()
    {
        Assert.False(new StockConfig { Symbol = "MSFT" }.WantsRates);
        Assert.False(new StockConfig { Currency = "CHF" }.WantsRates);
        var chosen = new StockConfig { Symbol = "MSFT", Currency = "CHF" };
        Assert.True(chosen.WantsRates);
        Assert.Equal(2, StockModule.Sources(chosen).Count);
        Assert.Single(StockModule.Sources(new StockConfig { Symbol = "MSFT" }));
        Assert.Single(StockModule.Sources(new StockConfig { Symbol = "MSFT", Shows = StockShows.ExchangeRate }));
    }

    [Fact]
    public async Task S23961_the_currency_is_picked_from_the_published_ones_its_own_first()
    {
        var config = new StockConfig { Symbol = "MSFT" };
        var saves = 0;
        var menu = new WidgetMenuLines(() => saves++);
        StockMenu.Lines(menu, config);
        var search = menu.Lines.Single(l => l.Text == Str.Online_Rates_Settings_Quote_Label.Text()).Search!;
        Assert.Equal(StockStr.Stocks_Currency_Own.Text(), search.Value);

        var all = await search.Find(string.Empty, CancellationToken.None);
        Assert.Equal(ExchangeRules.Published.Count + 1, all.Lines.Count);
        Assert.True(all.Lines[0].Checked);
        (await search.Find("ch", CancellationToken.None)).Lines[0].Action!();
        Assert.Equal(("CHF", 1), (config.Currency, saves));
    }

    [Fact]
    public void S23961_it_is_kept_in_the_file_and_a_clone_and_one_that_is_not_published_goes()
    {
        var config = (StockConfig)ConfigJson.Read("stock", """{ "kind": "stock", "symbol": "MSFT", "currency": "chf" }""");
        Assert.Empty(config.Repair());
        Assert.Equal("CHF", ((StockConfig)config.Clone()).Currency);

        config.Currency = "RUB";
        Assert.Single(config.Repair());
        Assert.Empty(config.Currency);
    }

    /// <summary>The preview's own table has a rate for the sample stock, so its pictures show one.</summary>
    [Fact]
    public void S23961_the_sample_stock_has_a_sample_rate() => Assert.NotNull(StockCurrency.Of("CHF", "USD", SampleRates.Table().Value).Day);
}
