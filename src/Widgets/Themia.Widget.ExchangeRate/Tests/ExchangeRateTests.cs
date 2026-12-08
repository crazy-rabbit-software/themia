using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.ExchangeRate.Tests;

/// <summary>
/// [S-5143] [S-5144] [S-5146] [S-11151] The exchange rate: its pair's defaults and repair, its item and size.
/// </summary>
public sealed class ExchangeRateTests
{
    [Fact]
    public void S5143_an_empty_base_follows_the_region_and_the_quote_defaults_to_the_euro_else_the_dollar()
    {
        var before = RegionCurrency.Country;
        try
        {
            RegionCurrency.Country = "CH";
            var config = new ExchangeRateConfig();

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
        var config = new ExchangeRateConfig { BaseCurrency = "xyz", QuoteCurrency = "RUB" };
        var repairs = config.Repair();

        Assert.Equal(string.Empty, config.BaseCurrency);
        Assert.Equal(string.Empty, config.QuoteCurrency);
        Assert.Equal(2, repairs.Count);

        var cased = new ExchangeRateConfig { BaseCurrency = " chf ", QuoteCurrency = "usd" };
        Assert.Empty(cased.Repair());
        Assert.Equal(("CHF", "USD"), (cased.BaseCurrency, cased.QuoteCurrency));

        Assert.Empty(new ExchangeRateConfig().Repair());
    }

    [Fact]
    public void S5144_a_pair_round_trips_through_the_file()
    {
        var config = (ExchangeRateConfig)ConfigJson.Read("exchangeRate", """
            { "kind": "exchangeRate", "baseCurrency": "CHF", "quoteCurrency": "JPY" }
            """);

        Assert.Equal(("CHF", "JPY"), (config.BaseCurrency, config.QuoteCurrency));
        Assert.Equal("JPY", config.EffectiveQuote);
    }

    [Fact]
    public void S11151_one_item_tall_from_its_least_width_to_a_relaxed_most()
    {
        var sizing = RatesLayout.Sizing();

        Assert.Equal(ItemLayout.Face(RatesLayout.Shape, 0, 0).Natural.Height, sizing.Natural.Height);
        Assert.Equal(sizing.Min.Height, sizing.Max.Height);
        Assert.True(sizing.Min.Width >= ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S5146_the_rate_is_an_item_its_pair_its_change_in_its_role_and_the_rate_at_its_end()
    {
        var rising = new PairRate("CHF", "EUR", 1.0675, 0.21, [], new DateOnly(2026, 12, 4));
        var item = RatesLayout.Item(rising, "ECB, 4 December");
        Assert.Equal("EUR per CHF", item.Title);
        Assert.Equal(RatesText.Change(0.21), item.Subtitle);
        Assert.Equal(ColourRole.TextSecondary, item.SubtitleRole);
        Assert.Equal(ItemEndKind.Reading, item.End!.Kind);
        Assert.Null(item.Bar);

        Assert.Equal(ColourRole.Critical, RatesLayout.Item(rising with { ChangePercent = -0.08 }, "x").SubtitleRole);

        // No earlier day: the rate's day is its line.
        Assert.Equal("ECB, 4 December", RatesLayout.Item(rising with { ChangePercent = null }, "ECB, 4 December").Subtitle);

        // A day pointed at on a history: that day's rate, the day its line, never in the change's role.
        var then = RatesLayout.Item(rising with { ChangePercent = -1 }, "x", ("1.0500", "Tue 1 Dec"));
        Assert.Equal(("1.0500", "Tue 1 Dec", ColourRole.TextSecondary), (then.End!.Value, then.Subtitle, then.SubtitleRole));

        // [S-12813] No rate: the face stays, "--" and why.
        var nothing = RatesLayout.Nothing("CHF", "EUR", "No network");
        Assert.Equal(("EUR per CHF", "--", "No network"), (nothing.Title, nothing.End!.Value, nothing.Subtitle));
    }
}
