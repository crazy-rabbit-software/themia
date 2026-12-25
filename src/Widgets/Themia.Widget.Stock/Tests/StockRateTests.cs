using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-5143] [S-5144] [S-5146] [S-21109] The Stocks widget showing an exchange rate: its pair's defaults and repair, its facts.
/// </summary>
public sealed class StockRateTests
{
    private static StockConfig Rate() => new() { Shows = StockShows.ExchangeRate };

    [Fact]
    public void S5143_an_empty_base_follows_the_region_and_the_quote_defaults_to_the_euro_else_the_dollar()
    {
        var before = RegionCurrency.Country;
        try
        {
            RegionCurrency.Country = "CH";
            var config = Rate();

            Assert.Equal("CHF", config.EffectiveBase);
            Assert.Equal("EUR", config.EffectiveQuote);

            // A euro base: the euro is no quote of itself, so the dollar.
            RegionCurrency.Country = "DE";
            Assert.Equal("EUR", config.EffectiveBase);
            Assert.Equal("USD", config.EffectiveQuote);

            config.QuoteCurrency = "GBP";
            Assert.Equal("GBP", config.EffectiveQuote);

            // The base is never its own quote: the default for that base instead.
            config.BaseCurrency = "GBP";
            Assert.Equal("EUR", config.EffectiveQuote);
        }
        finally
        {
            RegionCurrency.Country = before;
        }
    }

    [Fact]
    public void S5144_repair_drops_unpublished_codes_loudly()
    {
        var config = new StockConfig { Shows = StockShows.ExchangeRate, BaseCurrency = "xyz", QuoteCurrency = "RUB" };
        var repairs = config.Repair();

        Assert.Equal(string.Empty, config.BaseCurrency);
        Assert.Equal(string.Empty, config.QuoteCurrency);
        Assert.Equal(2, repairs.Count);

        var cased = new StockConfig { Shows = StockShows.ExchangeRate, BaseCurrency = " chf ", QuoteCurrency = "usd" };
        Assert.Empty(cased.Repair());
        Assert.Equal(("CHF", "USD"), (cased.BaseCurrency, cased.QuoteCurrency));

        Assert.Empty(Rate().Repair());
    }

    private static MeterFacts Facts(double[] history)
    {
        var last = new DateOnly(2026, 12, 22);
        var days = history.Select((_, i) => last.AddDays(i - history.Length + 1)).ToList();
        var rate = new PairRate("CHF", "EUR", history[^1], history.Length > 1 ? MarketQuote.PercentChange(history[^1], history[^2]) : null, history, last) { Days = days };
        return StockFactRules.Rate(Locale.En, new StockConfig { Shows = StockShows.ExchangeRate }, rate);
    }

    [Fact]
    public void S5146_S21109_the_rate_is_what_one_of_the_base_buys_with_its_change_over_the_table_s_days()
    {
        var facts = Facts([1.05, 1.06, 1.0675]);
        Assert.Equal(("CHF to EUR", "CHF/EUR"), (facts.Title, Assert.Single(facts.ShortTitles)));
        Assert.Equal(ExchangeRules.Format(1.0675), facts.Figure.Value);
        Assert.Equal(("+1.67%", ColourRole.Gain, ColourRole.Gain), (facts.Change!.Text, facts.Change.Role, facts.Trend!.Role));
        Assert.Contains("1 CHF = 1.0675 EUR", facts.Tooltip);
    }

    [Fact]
    public void S21109_a_rate_that_hardly_moved_says_so_and_one_day_alone_has_no_change_and_no_graph()
    {
        var still = Facts([1.0675, 1.0680, 1.0676]);
        Assert.Null(still.Change);
        Assert.StartsWith("Same as ", still.Contexts[0].Text);
        Assert.Equal(ColourRole.TextSecondary, still.Trend!.Role);

        var one = Facts([1.0675]);
        Assert.Null(one.Change);
        Assert.Null(one.Trend);
    }
}
