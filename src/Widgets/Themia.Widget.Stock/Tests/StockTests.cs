using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>
/// [S-1308] [S-1311] [S-17700]..[S-17705] [S-20090]..[S-20094] The Stocks widget: what it shows (a stock or a rate) and what
/// each asks, its one item and its value block, its graph, its size and its two presets.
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
    public void S20746_a_price_that_is_down_is_never_led_by_a_rising_line()
    {
        Assert.Equal((Glyphs.MarketDown, ColourRole.Critical), Led(-1.57));
        Assert.Equal((Glyphs.Market, ColourRole.TextPrimary), Led(0));
        Assert.Equal((Glyphs.Market, ColourRole.TextPrimary), Led(null));

        static (string?, ColourRole) Led(double? change)
        {
            var lead = StockLayout.Price("MSFT", "405.37", "USD", change, string.Empty).Lead!;
            return (lead.Glyph, lead.Role);
        }
    }

    [Fact]
    public void S20090_a_stock_is_one_item_tall_in_every_style_whatever_it_holds_or_prints()
    {
        // WR-133: "it should not show two rows in any of the cases": the holding and the extended print add no height.
        StockConfig[] kinds =
        [
            new() { SharesOwned = 10 },
            new() { ShowExtendedHours = true, Range = QuoteRange.Day },
            new() { SharesOwned = 10, ShowExtendedHours = true, Range = QuoteRange.Day },
            new() { SharesOwned = 10, HiddenParts = [] },
            new() { Shows = StockShows.ExchangeRate, SharesOwned = 10, ShowExtendedHours = true },
        ];
        foreach (var style in ((IStyled)new StockConfig()).Styles)
        {
            var plain = new StockConfig();
            ((IStyled)plain).StyleValue = style.Value;
            var alone = StockLayout.Sizing(plain);
            foreach (var config in kinds)
            {
                ((IStyled)config).StyleValue = style.Value;
                var sizing = StockLayout.Sizing(config);
                Assert.Equal((alone.Min.Height, alone.Natural.Height, alone.Max.Height), (sizing.Min.Height, sizing.Natural.Height, sizing.Max.Height));
                Assert.Empty(sizing.Problems());
            }
        }

        Assert.Equal(60, StockLayout.Sizing(new StockConfig { SharesOwned = 10 }).Natural.Height);
        Assert.Equal(30, StockLayout.Sizing(new StockConfig { SharesOwned = 10, Base = ItemBase.Thin }).Natural.Height);
        Assert.Equal(120, StockLayout.Sizing(new StockConfig { SharesOwned = 10, Style = StockStyle.GraphBelow }).Natural.Height);

        // One tile, never two side by side.
        Assert.Equal(TileLayout.Width, StockLayout.Sizing(new StockConfig { SharesOwned = 10, Base = ItemBase.Tile }).Natural.Width);
    }

    [Fact]
    public void S20091_a_held_stock_s_row_is_as_wide_as_its_price_and_its_move_take()
    {
        var plain = StockLayout.Sizing(new StockConfig());
        var held = StockLayout.Sizing(new StockConfig { SharesOwned = 10 });
        var printed = StockLayout.Sizing(new StockConfig { SharesOwned = 10, ShowExtendedHours = true, Range = QuoteRange.Day });

        // The line under the name holds a number: whole at the least width, never cut to a wrong one; a new card every item's size (WR-19).
        Assert.Equal(plain.Natural, held.Natural);
        var beside = (2 * FamilySpace.Inset) + ItemLayout.LeadSide(ItemDensity.Regular) + FamilySpace.GlyphGap + FamilySpace.S3 + ItemLayout.ValueWidth(StockLayout.WorstValue);
        Assert.True(printed.Natural.Width >= beside + ItemLayout.WidestLine([$"88,888.88 · {StockLayout.WorstChange} · After hours 88,888.88"]));

        // A period without extended hours, and a thin row, which draws no print, keep the width without one.
        Assert.Equal(held, StockLayout.Sizing(new StockConfig { SharesOwned = 10, ShowExtendedHours = true, Range = QuoteRange.Year }));
        Assert.Equal(
            StockLayout.Sizing(new StockConfig { SharesOwned = 10, Base = ItemBase.Thin }),
            StockLayout.Sizing(new StockConfig { SharesOwned = 10, Base = ItemBase.Thin, ShowExtendedHours = true, Range = QuoteRange.Day }));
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
    public void S20091_a_held_stock_reads_what_it_is_worth_with_the_price_and_its_move_smaller()
    {
        var item = Held();
        Assert.Equal(("MSFT", Glyphs.Market), (item.Title, item.Lead!.Glyph));
        Assert.Equal((ItemEndKind.Reading, "4,202.70", "USD"), (item.End!.Kind, item.End.Value, item.End.Unit));
        Assert.Equal($"420.27 · {MarketQuote.ChangePercent(1.51)}", item.Subtitle);
        Assert.Equal(ColourRole.TextSecondary, item.SubtitleRole);
        Assert.Equal(ColourRole.Critical, Held(change: -1.51).SubtitleRole);

        // The session after the move where it is asked for.
        Assert.Equal($"420.27 · {MarketQuote.ChangePercent(1.51)} · Market closed", Held(session: "Market closed").Subtitle);

        // What the line leaves out is on the hover: how many are held and how much they moved.
        Assert.Contains("10 held", item.Tooltip);
        Assert.Contains("+62.52", item.Tooltip);
        Assert.Contains("420.27 USD", item.Tooltip);
    }

    [Fact]
    public void S20091_a_price_quoted_in_pence_reads_in_pounds_as_its_worth_does()
    {
        var quote = MarketQuote.Listed(QuoteRange.Day, "GBp", 2, 412.34, null, null, [])!;
        var held = new StockHeld(1000, StockHolding.Worth(1000, quote.Price, quote.Currency)!.Value, null);
        var item = StockLayout.Holding(Locale.En, held, "VOD.L", MarketQuote.Price(Locale.En, quote.Price, quote.PriceHint), quote.Currency, null, string.Empty);
        Assert.Equal(("4,123.40", "GBP", "4.1234"), (item.End!.Value, item.End.Unit, item.Subtitle));
    }

    [Fact]
    public void S20092_the_thin_row_and_the_tile_keep_the_price_alone()
    {
        var print = new StockPrint("After hours", "16:42", "412.10", -0.36);
        var brief = Held(session: "Market closed", print: print, brief: true);
        Assert.Equal(("MSFT", "420.27", "4,202.70"), (brief.Title, brief.Subtitle, brief.End!.Value));

        // The fall is still told, by the price's colour; the rest by the hover.
        Assert.Equal(ColourRole.Critical, Held(change: -1.51, brief: true).SubtitleRole);
        Assert.Contains("412.10", brief.Tooltip);

        // Without shares the short faces keep the change as before.
        var price = StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty, print: print, brief: true);
        Assert.Equal(MarketQuote.ChangePercent(1.51), price.Subtitle);
        Assert.Contains("412.10", price.Tooltip);

        Assert.True(StockLayout.IsBrief(new StockConfig { Base = ItemBase.Thin }) && StockLayout.IsBrief(new StockConfig { Base = ItemBase.Tile }));
        Assert.False(StockLayout.IsBrief(new StockConfig()) || StockLayout.IsBrief(new StockConfig { Base = ItemBase.Tile, Style = StockStyle.GraphBelow }));
    }

    [Fact]
    public void S20093_the_extended_print_ends_the_line_in_the_session_s_place()
    {
        var print = new StockPrint("After hours", "16:42", "412.10", -0.36);
        var change = MarketQuote.ChangePercent(1.51);
        var price = StockLayout.Price("MSFT", "420.27", "USD", 1.51, "After hours", print: print);
        Assert.Equal(("420.27", $"{change} · After hours 412.10"), (price.End!.Value, price.Subtitle));
        Assert.Equal($"420.27 · {change} · After hours 412.10", Held(session: "After hours", print: print).Subtitle);

        // Its time and its own move are on the hover; the line's colour stays the day's change's.
        Assert.Contains($"16:42 · {MarketQuote.ChangePercent(-0.36)}", price.Tooltip);
        Assert.Equal(ColourRole.TextSecondary, price.SubtitleRole);
    }

    [Fact]
    public void S20094_a_moment_pointed_at_puts_the_worth_then_at_the_end_and_the_price_then_in_its_line()
    {
        var then = StockLayout.At(Held(change: -1.51), "4,120.00", "412.00", "14:35");
        Assert.Equal(("4,120.00", "USD", "412.00 · 14:35", ColourRole.TextSecondary), (then.End!.Value, then.End.Unit, then.Subtitle, then.SubtitleRole));

        // Without shares the price then is the end's; its line the moment alone.
        var price = StockLayout.At(StockLayout.Price("MSFT", "420.27", "USD", 1.51, string.Empty), "412.00", string.Empty, "14:35");
        Assert.Equal(("412.00", "14:35"), (price.End!.Value, price.Subtitle));
    }

    /// <summary>Ten MSFT at 420.27.</summary>
    private static Item Held(double change = 1.51, string session = "", StockPrint? print = null, bool brief = false)
        => StockLayout.Holding(
            Locale.En,
            new StockHeld(10, StockHolding.Worth(10, 420.27, "USD")!.Value, StockHolding.Change(10, 420.27, change, "USD")),
            "MSFT",
            "420.27",
            "USD",
            change,
            session,
            print: print,
            brief: brief);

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
    public void S17703_a_rising_history_is_its_graph_on_its_own_low_to_high()
    {
        var graph = StockLayout.Graph([410, 415, 420.5], 1.2);
        Assert.Equal(ItemGraphScale.Values, graph.Scale);

        var model = ItemGraphs.Model(graph, 300);
        Assert.Equal((410, 420.5), (model.Low, model.High));
        Assert.Equal(3, model.Series.Count);
        Assert.True(model.Series[0].X < model.Series[^1].X);
        Assert.Equal(420.5, model.Series[^1].Value);
    }

    [Fact]
    public void S17703_a_falling_history_keeps_its_scale_a_flat_one_is_a_level_line_and_none_or_one_its_baseline()
    {
        var falling = StockLayout.Graph([1.08, 1.07, 1.05], -0.8);
        Assert.Equal((1.05, 1.08), (ItemGraphs.Model(falling, 300).Low, ItemGraphs.Model(falling, 300).High));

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

    [Theory]
    [InlineData(1.2, ColourRole.Gain)]
    [InlineData(-0.8, ColourRole.Critical)]
    [InlineData(0.0, ColourRole.Accent)]
    [InlineData(null, ColourRole.Accent)]
    [InlineData(double.NaN, ColourRole.Accent)]
    public void S20690_the_graph_takes_the_gain_or_the_loss_of_the_stated_change_and_neither_when_flat_or_unknown(double? change, ColourRole role)
    {
        // By the change alone, whichever way the drawn values run.
        Assert.Equal(role, StockLayout.Graph([1, 2, 3], change).Role);
        Assert.Equal(role, StockLayout.Graph([3, 2, 1], change).Role);
    }

    [Theory]
    [InlineData(1.2)]
    [InlineData(-0.8)]
    [InlineData(null)]
    public void S20693_its_candles_rise_in_the_gain_and_fall_in_the_loss_whatever_the_change(double? change)
    {
        var model = ItemGraphs.Model(StockLayout.Graph([1, 2, 3], change) with { Type = ChartType.Candles }, 300);
        Assert.Equal((ColourRole.Gain, ColourRole.Critical), (model.CandleRole(rises: true), model.CandleRole(rises: false)));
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
