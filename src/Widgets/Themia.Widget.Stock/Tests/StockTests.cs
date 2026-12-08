using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-1308] [S-1311] [S-11160] [S-11161] The price: what its config asks, its item and its size.
/// </summary>
public sealed class StockTests
{
    private const double ChartWidth = 560;
    private const double ChartHeight = 220;

    [Fact]
    public void S1308_ExtendedBarsAreAskedForOnlyWhereTheyExist()
    {
        Assert.True(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.FiveDays }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.Month }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Market = QuoteMarket.Crypto }.WantsPrePost);
        Assert.False(new StockConfig { Range = QuoteRange.Day }.WantsPrePost);
    }

    [Fact]
    public void S11161_the_price_is_one_item_tall_and_a_row_each_for_the_holding_and_the_extended_print()
    {
        WidgetSizing Of(StockConfig c) => StockLayout.Sizing(c);
        var item = ItemLayout.Face(StockLayout.Shape, 0, 0).Natural.Height;

        Assert.Equal(item, Of(new StockConfig()).Natural.Height);
        Assert.Equal(item + 30, Of(new StockConfig { SharesOwned = 10 }).Natural.Height);
        Assert.Equal(item + 60, Of(new StockConfig { SharesOwned = 10, ShowExtendedHours = true, Range = QuoteRange.Day }).Natural.Height);
        Assert.Equal(item, Of(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.Year }).Natural.Height);
        Assert.Equal(item, Of(new StockConfig { ShowMarketState = true }).Natural.Height);
        foreach (var config in new[] { new StockConfig(), new StockConfig { SharesOwned = 10 } })
        {
            var sizing = Of(config);
            Assert.True(sizing.FixedHeight);
            Assert.True(sizing.Min.Width >= ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
            Assert.Empty(sizing.Problems());
        }
    }

    [Fact]
    public void S1311_the_session_line_is_a_setting_off_by_default_after_the_change()
    {
        Assert.False(new StockConfig().ShowMarketState);
        Assert.True(((StockConfig)new StockConfig { ShowMarketState = true }.Clone()).ShowMarketState);
        Assert.False(new StockConfig { ShowMarketState = true, Market = QuoteMarket.Crypto }.ShowsSession);
        Assert.Equal("Market open", MarketQuote.SessionLine(Themia.Core.Localization.Locale.En, MarketPhase.Open));
        Assert.Equal("Market closed", MarketQuote.SessionLine(Themia.Core.Localization.Locale.En, MarketPhase.Closed));
        Assert.Equal(string.Empty, MarketQuote.SessionLine(Themia.Core.Localization.Locale.En, MarketPhase.Unknown));

        var item = StockLayout.Item("MSFT", "420.27", "USD", 1.51, "Market closed");
        Assert.Equal($"{MarketQuote.ChangePercent(1.51)} · Market closed", item.Subtitle);
    }

    [Fact]
    public void S1311_the_price_is_an_item_its_name_its_change_in_its_role_and_the_price_with_its_currency_at_its_end()
    {
        var rising = StockLayout.Item("MSFT", "420.27", "USD", 1.51, string.Empty);
        Assert.Equal("MSFT", rising.Title);
        Assert.Equal(MarketQuote.ChangePercent(1.51), rising.Subtitle);
        Assert.Equal(ColourRole.TextSecondary, rising.SubtitleRole);
        Assert.Equal((ItemEndKind.Reading, "420.27", " USD"), (rising.End!.Kind, rising.End.Value, rising.End.Unit));
        Assert.Null(rising.Bar);

        Assert.Equal(ColourRole.Critical, StockLayout.Item("MSFT", "1", "USD", -0.4, string.Empty).SubtitleRole);

        // [S-11912] A moment pointed at on a history: the price then, the moment its line, never in the change's role.
        var then = StockLayout.Item("MSFT", "420.27", "USD", -0.4, string.Empty, ("415.00", "Mon 10:30"));
        Assert.Equal(("415.00", "Mon 10:30", ColourRole.TextSecondary), (then.End!.Value, then.Subtitle, then.SubtitleRole));

        // [S-12813] No quote: the face stays, "--" and why.
        var nothing = StockLayout.Nothing("MSFT", "No network");
        Assert.Equal(("--", "No network"), (nothing.End!.Value, nothing.Subtitle));

        // [S-12481] A listed symbol by its ticker, a coin by its name.
        Assert.Equal("MSFT", StockLayout.Name(new StockConfig { Symbol = "msft", DisplayName = "Microsoft Corporation" }));
        Assert.Equal("Bitcoin", StockLayout.Name(new StockConfig { Symbol = "bitcoin", Market = QuoteMarket.Crypto, DisplayName = " Bitcoin " }));
        Assert.Equal("MSFT", StockLayout.Name(new StockConfig { Symbol = "msft" }));
    }

    [Fact]
    public void S11160_the_price_and_its_chart_ask_one_quote_for_one_instrument()
    {
        var price = new StockConfig { Symbol = "msft", Range = QuoteRange.FiveDays, ShowExtendedHours = true };
        var copy = (StockConfig)price.Clone();
        Assert.Equal(price.Interest(), copy.Interest());
        Assert.Equal("MSFT", price.EffectiveSymbol);
    }
}
