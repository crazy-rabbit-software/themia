using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-5143] [S-5144] [S-5146] [S-17701] The Stocks widget showing an exchange rate: its pair's defaults and repair, its item.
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

    [Fact]
    public void S5146_the_rate_is_the_reading_s_item_its_pair_its_change_in_its_role_and_the_rate_over_its_quote_currency()
    {
        var rising = new PairRate("CHF", "EUR", 1.0675, 0.21, [], new DateOnly(2026, 12, 4));
        var item = StockLayout.Rate(rising, "ECB, 4 December");
        Assert.Equal("EUR per CHF", item.Title);
        Assert.Equal(Glyphs.CurrencyExchange, item.Lead!.Glyph);
        Assert.Equal(StockLayout.Change(0.21), item.Subtitle);
        Assert.Equal(ColourRole.TextSecondary, item.SubtitleRole);

        // [S-17701] WR-21: the rate alone at the end, the quote currency small under it, as a price's currency.
        Assert.Equal((ItemEndKind.Reading, ExchangeRules.Format(1.0675), "EUR"), (item.End!.Kind, item.End.Value, item.End.Unit));
        Assert.Null(item.Bar);

        Assert.Equal(ColourRole.Critical, StockLayout.Rate(rising with { ChangePercent = -0.08 }, "x").SubtitleRole);

        // No earlier day: the rate's day is its line.
        Assert.Equal("ECB, 4 December", StockLayout.Rate(rising with { ChangePercent = null }, "ECB, 4 December").Subtitle);

        // [S-12813] No rate: the face stays, "--" over the quote currency and why.
        var nothing = StockLayout.Nothing(StockShows.ExchangeRate, StockLayout.Pair("CHF", "EUR"), "EUR", "No network");
        Assert.Equal(("EUR per CHF", "--", "EUR", "No network", Glyphs.CurrencyExchange), (nothing.Title, nothing.End!.Value, nothing.End.Unit, nothing.Subtitle, nothing.Lead!.Glyph));
    }
}
