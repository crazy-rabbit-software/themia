using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-1308] [S-1311] [S-17700]..[S-17705] [S-21100] The Stocks widget: what it shows (a stock or a rate) and what each asks, its
/// size, what its file keeps and its two presets.
/// </summary>
public sealed class StockTests
{
    [Fact]
    public void S1308_ExtendedBarsAreAskedForOnlyWhereTheyExist()
    {
        Assert.True(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.FiveDays }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.Month }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Market = QuoteMarket.Crypto }.WantsPrePost);
        Assert.False(new StockConfig { Range = QuoteRange.Day }.WantsPrePost);
    }

    [Fact]
    public void S17700_what_it_shows_decides_what_it_asks_waits_for_offers_and_opens()
    {
        var stock = new StockConfig { Symbol = "msft", Range = QuoteRange.FiveDays, ShowExtendedHours = true };
        var rate = new StockConfig { Shows = StockShows.ExchangeRate, Symbol = "msft", BaseCurrency = "CHF", QuoteCurrency = "EUR" };

        var (stockWants, rateWants) = (Wants(stock), Wants(rate));
        Assert.Single(stockWants.Quotes);
        Assert.Null(stockWants.Rates);
        Assert.Empty(rateWants.Quotes);

        // [S-23964] A chosen currency asks for the one table beside the quote.
        var inFrancs = Wants(new StockConfig { Symbol = "msft", Currency = "CHF" });
        Assert.Single(inFrancs.Quotes);
        Assert.Equal(rateWants.Rates, inFrancs.Rates);

        Assert.Equal(new RatesInterest(OnlineCadence.Rates), rateWants.Rates);

        // A stock waits for its symbol; a rate needs no setup.
        Assert.True(((ISetupRule)new StockConfig()).NeedsSetup(FeatureSet.None));
        Assert.False(((ISetupRule)new StockConfig { Shows = StockShows.ExchangeRate }).NeedsSetup(FeatureSet.None));

        // A group's page: a stock's symbol and period, a rate's pair.
        Assert.True(SharedSettings.StockSymbol.Holds(stock) && SharedSettings.StockTimeframe.Holds(stock));
        Assert.False(SharedSettings.ExchangePair.Holds(stock));
        Assert.True(SharedSettings.ExchangePair.Holds(rate));
        Assert.False(SharedSettings.StockSymbol.Holds(rate) || SharedSettings.StockTimeframe.Holds(rate));

        // [S-2039] A stock opens its page; a rate nothing.
        Assert.NotNull(StockModule.Opens(stock));
        Assert.Null(StockModule.Opens(rate));

        // The other subject's settings are kept: a switch back finds them.
        var copy = (StockConfig)rate.Clone();
        Assert.Equal((StockShows.ExchangeRate, "msft", "CHF", "EUR"), (copy.Shows, copy.Symbol, copy.BaseCurrency, copy.QuoteCurrency));
        copy.Shows = StockShows.Stock;
        Assert.Equal("MSFT", copy.Interest()!.Symbol);
    }

    [Fact]
    public void S17705_its_two_presets_are_a_stock_and_an_exchange_rate()
    {
        var kind = ModuleCatalog.Of(new WidgetId("stock"));
        Assert.Equal(["stock", "exchangeRate"], kind.Presets.Select(p => p.Key));
        Assert.Equal(["Stock", "Exchange rate"], kind.Presets.Select(p => p.Label.Text()));

        Assert.True(WidgetPick.TryParse("stock/exchangeRate", out var pick));
        var rate = Assert.IsType<StockConfig>(pick.CreateConfig());
        Assert.Equal(StockShows.ExchangeRate, rate.Shows);
        Assert.Equal("stock/exchangeRate", WidgetPick.Of(rate).Key);
        Assert.Equal("stock/stock", WidgetPick.Of(new StockConfig()).Key);
        Assert.Equal(Glyphs.CurrencyExchange, pick.Glyph);

        // Both at the one item's size.
        Assert.Equal(new WidgetPick(new WidgetId("stock"), "stock").Natural, pick.Natural);
        Assert.False(WidgetPick.TryParse("exchangeRate", out _));
        Assert.False(WidgetPick.TryParse("stockHistory", out _));
        Assert.False(WidgetPick.TryParse("exchangeHistory", out _));
    }

    [Fact]
    public void S21100_a_new_card_is_300_by_130_whatever_it_holds_and_a_hidden_title_bar_takes_its_height()
    {
        var kind = ModuleCatalog.Of(new WidgetId("stock"));
        foreach (var config in new StockConfig[] { new(), new() { SharesOwned = 10, ShowExtendedHours = true }, new() { Shows = StockShows.ExchangeRate } })
        {
            Assert.Equal(new SizeDip(300, 130), kind.Sizing(config).Natural);
            config.Head.Place = HeadPlace.Hidden;
            Assert.Equal(new SizeDip(300, 100), kind.Sizing(config).Natural);
        }
    }

    [Fact]
    public void S17700_the_subject_the_pair_the_title_bar_and_the_graph_round_trip_through_the_file()
    {
        var config = (StockConfig)ConfigJson.Read("stock", """
            { "kind": "stock", "shows": "exchangeRate", "chart": "Candles", "head": { "place": "Hidden" }, "baseCurrency": "CHF", "quoteCurrency": "JPY" }
            """);

        Assert.Equal((StockShows.ExchangeRate, ChartType.Candles, "CHF", "JPY"), (config.Shows, config.Chart, config.BaseCurrency, config.QuoteCurrency));
        Assert.Equal(HeadPlace.Hidden, ((StockConfig)config.Clone()).Head.Place);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S17702_its_graph_is_candles_until_another_type_is_chosen()
    {
        Assert.Equal(ChartType.Candles, new StockConfig().Chart);
        var config = (StockConfig)ConfigJson.Read("stock", """{ "kind": "stock", "chart": "Line", "symbol": "MSFT" }""");
        Assert.Equal((ChartType.Line, "MSFT"), (config.Chart, config.Symbol));
        Assert.Empty(config.Repair());
        Assert.Equal([ChartType.Candles, ChartType.Bars, ChartType.Area, ChartType.Line], ((IChartLooks)config).ChartTypes);
        Assert.IsNotAssignableFrom<IStyled>(config);
    }

    [Theory]
    [InlineData("number")]
    [InlineData("graphBehind")]
    [InlineData("graphBelow")]
    public void S17702_a_saved_style_that_is_gone_loads_as_the_one_design_and_the_rest_is_kept(string style)
    {
        var config = (StockConfig)ConfigJson.Read("stock", $$"""{ "kind": "stock", "style": "{{style}}", "itemBase": "tile", "symbol": "MSFT", "sharesOwned": 10 }""");
        Assert.Equal(("MSFT", 10), (config.Symbol, config.SharesOwned));
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S17702_candles_are_offered_only_where_there_are_periods()
    {
        Assert.Contains(ChartType.Candles, ((IChartLooks)new StockConfig()).ChartTypes);
        foreach (var config in new StockConfig[] { new() { Market = QuoteMarket.Crypto, Chart = ChartType.Candles }, new() { Shows = StockShows.ExchangeRate, Chart = ChartType.Candles } })
        {
            Assert.Equal([ChartType.Bars, ChartType.Area, ChartType.Line], ((IChartLooks)config).ChartTypes);
            Assert.Equal(ChartType.Bars, ChartLooks.Effective(config));

            // Kept for when a stock is shown again.
            Assert.Empty(config.Repair());
            Assert.Equal(ChartType.Candles, config.Chart);
        }
    }

    private static SyncInterests Wants(StockConfig config)
    {
        var view = ViewState.Create("v");
        var widget = WidgetInstance.Create(new WidgetId("stock"), new Themia.Core.Geometry.FracRect(0, 0, 0.2, 0.2));
        widget.Config = config;
        view.Add(widget);
        var state = new AppState();
        state.Views.Clear();
        state.Views.Add(view);
        return SyncInterests.From(state);
    }
}
