using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-1308] [S-1311] [S-17700]..[S-17705] The Stocks widget: what it shows (a stock or a rate) and what each asks, its items
/// and their value blocks, its graph, its size and its two presets.
/// </summary>
public sealed class StockTests
{
    [Fact]
    public void S17702_its_one_style_picker_holds_the_three_bases_and_the_two_graphs_over_the_stored_pair()
    {
        // WR-60: one picker, five choices, stored as Style and Base as before.
        var config = new StockConfig();
        var styled = (IStyled)config;
        Assert.Equal(["row", "thinRow", "tile", "graphBehind", "graphBelow"], styled.Styles.Select(s => s.Name));
        Assert.Equal(0, styled.StyleValue);

        int Of(string name) => styled.Styles.Single(s => s.Name == name).Value;

        // A base choice is the Number style in that base.
        Assert.True(WidgetStyles.Set(config, Of("tile")));
        Assert.Equal((StockStyle.Number, Themia.Sdk.Bases.ItemBase.Tile), (config.Style, config.Base));
        Assert.Equal(Of("tile"), styled.StyleValue);

        // A graph choice leaves the base as stored; the graph keeps the row item whatever it is.
        Assert.True(WidgetStyles.Set(config, Of("graphBelow")));
        Assert.Equal((StockStyle.GraphBelow, Themia.Sdk.Bases.ItemBase.Tile), (config.Style, config.Base));
        Assert.Equal(Of("graphBelow"), styled.StyleValue);
        Assert.Equal(StockLayout.Sizing(new StockConfig { Style = StockStyle.GraphBelow }), StockLayout.Sizing(config));

        Assert.True(WidgetStyles.Set(config, Of("thinRow")));
        Assert.Equal((StockStyle.Number, Themia.Sdk.Bases.ItemBase.Thin), (config.Style, config.Base));
        Assert.True(WidgetStyles.Set(config, Of("row")));
        Assert.Equal((StockStyle.Number, Themia.Sdk.Bases.ItemBase.Row), (config.Style, config.Base));

        // Its base is never the shared base line (a second line called Style).
        Assert.False(((Themia.Sdk.Bases.IItemBase)config).OffersBase);

        // A stored style this build does not know is repaired to the first choice.
        styled.StyleValue = 9;
        Assert.NotNull(WidgetStyles.Repair(config));
        Assert.Equal((StockStyle.Number, Themia.Sdk.Bases.ItemBase.Row), (config.Style, config.Base));
    }

    [Fact]
    public void S1308_ExtendedBarsAreAskedForOnlyWhereTheyExist()
    {
        Assert.True(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.FiveDays }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.Month }.WantsPrePost);
        Assert.False(new StockConfig { ShowExtendedHours = true, Market = QuoteMarket.Crypto }.WantsPrePost);
        Assert.False(new StockConfig { Range = QuoteRange.Day }.WantsPrePost);
    }

    [Fact]
    public void S17704_a_stock_is_one_item_and_one_more_each_for_the_holding_and_the_extended_print_a_rate_one()
    {
        WidgetSizing Of(StockConfig c) => StockLayout.Sizing(c);

        Assert.Equal(60, Of(new StockConfig()).Natural.Height);
        Assert.Equal(120, Of(new StockConfig { SharesOwned = 10 }).Natural.Height);
        Assert.Equal(180, Of(new StockConfig { SharesOwned = 10, ShowExtendedHours = true, Range = QuoteRange.Day }).Natural.Height);
        Assert.Equal(60, Of(new StockConfig { ShowExtendedHours = true, Range = QuoteRange.Year }).Natural.Height);
        Assert.Equal(60, Of(new StockConfig { HiddenParts = [] }).Natural.Height);

        // A rate keeps none of a stock's items, whatever the stock's settings it keeps for later say.
        Assert.Equal(60, Of(new StockConfig { Shows = StockShows.ExchangeRate, SharesOwned = 10, ShowExtendedHours = true }).Natural.Height);
        foreach (var config in new[] { new StockConfig(), new StockConfig { SharesOwned = 10 }, new StockConfig { Shows = StockShows.ExchangeRate } })
        {
            var sizing = Of(config);
            Assert.True(sizing.FixedHeight);
            Assert.True(sizing.Min.Width >= ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
            Assert.Empty(sizing.Problems());
        }
    }

    [Fact]
    public void S17701_a_stock_and_a_rate_stand_at_one_size_the_memory_reading_s()
    {
        // WR-19: widgets of one base, one size; the item base's one item (60) at the readings' width.
        var memory = ModuleCatalog.Of(new WidgetId("memory")).SizingOf();
        var stock = StockLayout.Sizing(new StockConfig());
        var rate = StockLayout.Sizing(new StockConfig { Shows = StockShows.ExchangeRate });
        Assert.Equal(memory.Natural, stock.Natural);
        Assert.Equal(stock.Natural, rate.Natural);
        Assert.Equal(stock.Min, rate.Min);
    }

    [Fact]
    public void S17708_a_stock_with_a_logo_leads_with_it_live_and_with_the_glyph_otherwise()
    {
        var logo = new Uri("https://s.yimg.com/lb/brands/150x150_microsoft.png");
        var quote = new TickerQuote("MSFT", "Microsoft", 420.27, 1.51, "USD", 2, [], TradingSessions.None) { Logo = logo };

        // Live: the logo's address is the lead's key; the markets glyph stays under it, for until it draws or if it never does.
        var live = StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty, StockLayout.Logo(quote, preview: false));
        Assert.Equal(logo.AbsoluteUri, live.Lead?.Key);
        Assert.Equal(Glyphs.Market, live.Lead?.Glyph);

        // A preview or a render asks nothing: the glyph alone.
        Assert.Null(StockLayout.Logo(quote, preview: true));
        Assert.Null(StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty, StockLayout.Logo(quote, preview: true)).Lead?.Key);

        // No logo sent, no quote yet, a rate: the glyph, never an empty box.
        var none = quote with { Logo = null };
        Assert.Null(StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty, StockLayout.Logo(none, preview: false)).Lead?.Key);
        Assert.Null(StockLayout.Nothing(StockShows.Stock, "MSFT", string.Empty, string.Empty).Lead?.Key);
        Assert.Null(StockLayout.Nothing(StockShows.ExchangeRate, "EUR per CHF", "EUR", string.Empty).Lead?.Key);
        Assert.Equal(Glyphs.Market, StockLayout.Nothing(StockShows.Stock, "MSFT", string.Empty, string.Empty).Lead?.Glyph);
    }

    [Fact]
    public void S1311_the_session_line_is_a_setting_off_by_default_after_the_change()
    {
        Assert.False(Themia.Sdk.Parts.PartRules.Shows(new StockConfig(), Themia.Core.Model.StockPart.MarketState));
        Assert.True(Themia.Sdk.Parts.PartRules.Shows((StockConfig)new StockConfig { HiddenParts = [] }.Clone(), Themia.Core.Model.StockPart.MarketState));
        Assert.False(new StockConfig { HiddenParts = [], Market = QuoteMarket.Crypto }.ShowsSession);
        Assert.Equal("Market open", MarketQuote.SessionLine(Locale.En, MarketPhase.Open));
        Assert.Equal("Market closed", MarketQuote.SessionLine(Locale.En, MarketPhase.Closed));
        Assert.Equal(string.Empty, MarketQuote.SessionLine(Locale.En, MarketPhase.Unknown));

        var item = StockLayout.Price("MSFT", "420.27", "USD", 1.51, "Market closed");
        Assert.Equal($"{MarketQuote.ChangePercent(1.51)} · Market closed", item.Subtitle);
    }

    [Fact]
    public void S17701_the_price_is_the_reading_s_item_its_number_over_its_currency()
    {
        var rising = StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty);
        Assert.Equal("MSFT", rising.Title);
        Assert.Equal(Glyphs.Market, rising.Lead!.Glyph);
        Assert.Equal(MarketQuote.ChangePercent(1.51), rising.Subtitle);
        Assert.Equal(ColourRole.TextSecondary, rising.SubtitleRole);

        // WR-21: the number alone at the end, its unit under it (no space, no code after the number).
        Assert.Equal((ItemEndKind.Reading, "420.27", "USD"), (rising.End!.Kind, rising.End.Value, rising.End.Unit));
        Assert.Null(rising.Bar);
        Assert.Equal(ColourRole.Critical, StockLayout.Price("MSFT", "1", "USD", -0.4, string.Empty).SubtitleRole);

        // [S-12813] No quote: the face stays, "--" and why.
        var nothing = StockLayout.Nothing(StockShows.Stock, "MSFT", string.Empty, "No network");
        Assert.Equal(("--", string.Empty, "No network", Glyphs.Market), (nothing.End!.Value, nothing.End.Unit, nothing.Subtitle, nothing.Lead!.Glyph));

        // [S-12481] A listed symbol by its ticker, a coin by its name.
        Assert.Equal("MSFT", StockLayout.Name(new StockConfig { Symbol = "msft", DisplayName = "Microsoft Corporation" }));
        Assert.Equal("Bitcoin", StockLayout.Name(new StockConfig { Symbol = "bitcoin", Market = QuoteMarket.Crypto, DisplayName = " Bitcoin " }));
        Assert.Equal("MSFT", StockLayout.Name(new StockConfig { Symbol = "msft" }));
    }

    [Fact]
    public void S17704_the_holding_and_the_extended_print_are_items_of_the_same_anatomy()
    {
        var holding = StockLayout.Holding(Locale.En, 10, new Money(4202.70, "USD"), new Money(-82.95, "USD"));
        Assert.Equal(("10 held", "-82.95", ColourRole.Critical), (holding.Title, holding.Subtitle, holding.SubtitleRole));
        Assert.Equal(("4,202.70", "USD"), (holding.End!.Value, holding.End.Unit));
        Assert.Equal(("--", string.Empty), (StockLayout.Holding(Locale.En, 10, null, null).End!.Value, StockLayout.Holding(Locale.En, 10, null, null).End!.Unit));

        var after = StockLayout.Extended("After hours", "16:42", "412.10", "USD", -0.36);
        Assert.Equal(("After hours", "412.10", "USD", ColourRole.Critical), (after.Title, after.End!.Value, after.End.Unit, after.SubtitleRole));
        Assert.StartsWith("16:42 · ", after.Subtitle);
        Assert.Equal("--", StockLayout.Extended("Extended hours", string.Empty, null, "USD", null).End!.Value);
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
    public void S17700_the_subject_the_style_and_the_pair_round_trip_through_the_file()
    {
        var config = (StockConfig)ConfigJson.Read("stock", """
            { "kind": "stock", "shows": "exchangeRate", "style": "graphBelow", "baseCurrency": "CHF", "quoteCurrency": "JPY" }
            """);

        Assert.Equal((StockShows.ExchangeRate, StockStyle.GraphBelow, "CHF", "JPY"), (config.Shows, config.Style, config.BaseCurrency, config.QuoteCurrency));
        Assert.Equal(ItemGraphAt.Under, config.GraphAt);
        Assert.Empty(config.Repair());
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
    public void S17703_a_rising_history_is_its_graph_on_its_own_low_to_high_in_the_accent()
    {
        var graph = StockLayout.Graph([410, 415, 420.5], 1.2);
        Assert.Equal((ItemGraphScale.Values, ColourRole.Accent), (graph.Scale, graph.Role));

        var model = ItemGraphs.Model(graph, 300);
        Assert.Equal((410, 420.5), (model.Low, model.High));
        Assert.Equal(3, model.Series.Count);
        Assert.True(model.Series[0].X < model.Series[^1].X);
        Assert.Equal(420.5, model.Series[^1].Value);
    }

    [Fact]
    public void S17703_a_falling_history_is_critical_a_flat_one_a_level_line_and_none_or_one_its_baseline()
    {
        var falling = StockLayout.Graph([1.08, 1.07, 1.05], -0.8);
        Assert.Equal(ColourRole.Critical, falling.Role);
        Assert.Equal((1.05, 1.08), (ItemGraphs.Model(falling, 300).Low, ItemGraphs.Model(falling, 300).High));

        // An unchanged day is no fall: the accent.
        Assert.Equal(ColourRole.Accent, StockLayout.Graph([1, 2], 0).Role);
        Assert.Equal(ColourRole.Accent, StockLayout.Graph([1, 2], null).Role);

        var flat = ItemGraphs.Model(StockLayout.Graph([5, 5, 5], 0), 300);
        Assert.Equal((5, 5), (flat.Low, flat.High));
        Assert.Equal(3, flat.Series.Count);

        // WR-10: no history, or one point, still draws the plot at its baseline: no series, never no graph.
        Assert.Empty(ItemGraphs.Model(StockLayout.Graph([], 1), 300).Series);
        Assert.Empty(ItemGraphs.Model(StockLayout.Graph([412], 1), 300).Series);

        // A gap is left out, not drawn as zero.
        var gapped = ItemGraphs.Model(StockLayout.Graph([1, double.NaN, 3], 1), 300);
        Assert.Equal(2, gapped.Series.Count);
        Assert.Equal((1, 3), (gapped.Low, gapped.High));
    }

    private static SyncInterests Wants(StockConfig config)
    {
        var view = ViewState.Create("v");
        var widget = WidgetInstance.Create(new WidgetId("stock"), new Themia.Core.Geometry.FracRect(0, 0, 0.2, 0.2));
        widget.Config = config;
        view.Widgets.Add(widget);
        var state = new AppState();
        state.Views.Clear();
        state.Views.Add(view);
        return SyncInterests.From(state);
    }
}
