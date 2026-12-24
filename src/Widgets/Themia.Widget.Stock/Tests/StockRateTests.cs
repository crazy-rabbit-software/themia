using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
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

    private static StockFacts Facts(double[] history)
    {
        var last = new DateOnly(2026, 12, 22);
        var days = history.Select((_, i) => last.AddDays(i - history.Length + 1)).ToList();
        var rate = new PairRate("CHF", "EUR", history[^1], history.Length > 1 ? MarketQuote.PercentChange(history[^1], history[^2]) : null, history, last) { Days = days };
        return StockFactRules.Rate(Locale.En, rate, Themia.Sdk.Samples.SampleRates.Table().Value!);
    }

    [Fact]
    public void S5146_S21109_the_rate_is_what_one_of_the_base_buys_with_its_change_over_the_table_s_days()
    {
        var facts = Facts([1.05, 1.06, 1.0675]);
        Assert.Equal(("1 CHF", "1 CHF in EUR", "CHF to EUR"), (facts.Title, facts.Heading, facts.Bar));
        Assert.Equal((ExchangeRules.Format(1.0675), "EUR"), (facts.Figure, facts.Unit));
        Assert.StartsWith("Rate of ", facts.State);

        // [S-21108] A narrow bar says the day whole ("Dec 22"), never its number alone.
        Assert.Equal(facts.State["Rate of ".Length..], facts.StateBrief);
        Assert.Equal(("+1.67%", ColourRole.Gain), (facts.Change.Percent, facts.Change.Role));

        // The day's own move is a named fact, never the change.
        Assert.StartsWith("Since ", Assert.Single(facts.Facts).Name);
        Assert.StartsWith("1 EUR = ", facts.Detail);
        Assert.Equal(4, facts.Others.Count);
        Assert.DoesNotContain(facts.Others, o => o.Name is "Euro" or "Swiss franc");
    }

    [Fact]
    public void S21109_a_rate_that_hardly_moved_says_so_and_one_day_alone_has_no_change_and_no_graph()
    {
        var still = Facts([1.0675, 1.0680, 1.0676]);
        Assert.Equal((ColourRole.TextSecondary, string.Empty), (still.Change.Role, still.Change.Percent));
        Assert.StartsWith("Same as ", still.Change.Instead);

        // Its short words stand by themselves too, wherever a card puts them.
        Assert.Equal("Unchanged", still.Change.InsteadBrief);

        var one = Facts([1.0675]);
        Assert.Equal(StockChange.None, one.Change);
        Assert.False(one.History.Draws);
        Assert.Empty(one.Facts);
    }
}
