using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-2778] [S-1307] [S-2776] The Stocks widget's options on its page: the symbol as a search, the holding checked as typed.</summary>
public sealed class StockMenuTests
{
    private static readonly SymbolHit Microsoft = new("MSFT", "Microsoft Corporation", QuoteMarket.Listed, AssetClass.Equity, "NASDAQ");

    private int _saves;

    private WidgetMenuLines Build(StockConfig config, params SymbolHit[] hits)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        StockMenu.Lines(lines, config, (_, _) => Task.FromResult<IReadOnlyList<SymbolHit>>(hits));
        return lines;
    }

    [Fact]
    public void S2778_a_listed_symbol_over_a_day_has_every_line_after_appearance_in_two_groups()
    {
        var lines = Build(new StockConfig { Symbol = "MSFT", Market = QuoteMarket.Listed, Range = QuoteRange.Day });

        Assert.Equal(
            [
                StockStr.Stocks_Shows.Text(),
                Str.Stocks_Tab_Symbols.Text(),
                StockStr.WidgetsC_Stocks_Settings_Holding_Label.Text(),
                Str.Online_Rates_Settings_Quote_Label.Text(),
                string.Empty,
                Str.Stocks_Timeframe.Text(),
                Str.Stocks_ExtendedHours.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        Assert.Equal("MSFT", lines.Lines[1].Search!.Value);
    }

    [Fact]
    public void S2778_a_coin_has_neither_the_closed_market_nor_the_extended_hours()
    {
        var texts = Build(new StockConfig { Symbol = "bitcoin", Market = QuoteMarket.Crypto }).Lines.Select(l => l.Text).ToList();

        Assert.DoesNotContain(Str.Stocks_ExtendedHours.Text(), texts);
    }

    [Theory]
    [InlineData(QuoteRange.Month)]
    [InlineData(QuoteRange.Year)]
    public void S2778_extended_hours_are_offered_over_one_or_five_days_only(QuoteRange range)
    {
        Assert.Contains(Build(new StockConfig { Symbol = "MSFT", Range = QuoteRange.FiveDays }).Lines, l => l.Text == Str.Stocks_ExtendedHours.Text());
        Assert.DoesNotContain(Build(new StockConfig { Symbol = "MSFT", Range = range }).Lines, l => l.Text == Str.Stocks_ExtendedHours.Text());
    }

    [Fact]
    public async Task S1307_the_typed_symbol_comes_first_then_the_hits_and_a_pick_sets_symbol_market_and_name()
    {
        var config = new StockConfig();
        var search = Build(config, Microsoft).Lines[1].Search!;

        var answer = await search.Find("msft", CancellationToken.None);
        Assert.Equal([Str.Stocks_Menu_UseTyped.Format(("symbol", "msft")), StockQuoteLines.Describe(Microsoft)], answer.Lines.Select(l => l.Text));

        answer.Lines[1].Action!();
        Assert.Equal("MSFT", config.Symbol);
        Assert.Equal("Microsoft Corporation", config.DisplayName);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public async Task S1307_nothing_typed_offers_the_well_known_ones_and_asks_no_service()
    {
        var config = new StockConfig { Symbol = "AAPL", Market = QuoteMarket.Listed };
        var lines = new WidgetMenuLines(() => _saves++);
        StockMenu.Lines(lines, config, (_, _) => throw new InvalidOperationException("nothing typed asked a service"));
        var answer = await lines.Lines[1].Search!.Find("  ", CancellationToken.None);
        Assert.Empty(answer.Lines);
        Assert.Null(answer.Note);
        Assert.Equal("AAPL", Assert.Single(answer.Tiles, t => t.Holds).Text);

        answer.Tiles.Single(t => t.Text == "NESN").Pick();
        Assert.Equal(("NESN.SW", QuoteMarket.Listed, 1), (config.Symbol, config.Market, _saves));
        answer.Tiles.Single(t => t.Text == "BTC").Pick();
        Assert.Equal(("bitcoin", QuoteMarket.Crypto), (config.Symbol, config.Market));
    }

    [Fact]
    public async Task S1307_a_currency_pair_typed_by_its_codes_is_known_without_a_service()
    {
        var config = new StockConfig();
        var lines = new WidgetMenuLines(() => _saves++);
        StockMenu.Lines(lines, config, (_, _) => throw new SymbolSearchFailedException(FetchStatus.TimedOut));
        var answer = await lines.Lines[1].Search!.Find("eur/chf", CancellationToken.None);
        Assert.Single(answer.Lines).Action!();
        Assert.Equal(("EURCHF=X", QuoteMarket.Listed), (config.Symbol, config.Market));

        // One the service names too stands there once.
        var named = Build(config, new SymbolHit("EURCHF=X", "EUR/CHF", QuoteMarket.Listed, AssetClass.Currency, "CCY"));
        Assert.Single((await named.Lines[1].Search!.Find("eurchf", CancellationToken.None)).Lines);
    }

    [Theory]
    [InlineData("XAU/USD")]
    [InlineData("xauusd")]
    public async Task S1307_issue_116_gold_typed_by_its_code_is_known_without_a_service(string typed)
    {
        var config = new StockConfig();
        var lines = new WidgetMenuLines(() => _saves++);
        StockMenu.Lines(lines, config, (_, _) => throw new SymbolSearchFailedException(FetchStatus.TimedOut));

        // The one answer: the symbol as typed is none the service has a price for.
        var answer = await lines.Lines[1].Search!.Find(typed, CancellationToken.None);
        Assert.Single(answer.Lines).Action!();
        Assert.Equal(("GC=F", QuoteMarket.Listed), (config.Symbol, config.Market));
    }

    [Fact]
    public async Task S1307_issue_187_a_search_no_service_answered_says_why_and_still_offers_the_typed_symbol()
    {
        var config = new StockConfig();
        var lines = new WidgetMenuLines(() => _saves++);
        StockMenu.Lines(lines, config, (_, _) => throw new SymbolSearchFailedException(FetchStatus.TimedOut));
        var search = lines.Lines[1].Search!;

        // Why is the status line's (the answer's note), never a row among the answers.
        var typed = await search.Find("600519.SS", CancellationToken.None);
        Assert.Equal(FetchState.Message(FetchStatus.TimedOut), typed.Note);
        Assert.Equal([Str.Stocks_Menu_UseTyped.Format(("symbol", "600519.SS"))], typed.Lines.Select(l => l.Text));
        Assert.DoesNotContain(typed.Lines, l => l.Note);

        var named = await search.Find("Kweichow Moutai", CancellationToken.None);
        Assert.Empty(named.Lines);
        Assert.Equal(FetchState.Message(FetchStatus.TimedOut), named.Note);
    }

    [Fact]
    public async Task S1307_the_symbol_search_answers_with_every_search_rows_the_one_in_force_dotted()
    {
        var config = new StockConfig { Symbol = "MSFT", Market = QuoteMarket.Listed };
        var lines = Build(config, Microsoft, new SymbolHit("MSF.DE", "Microsoft Corporation", QuoteMarket.Listed, AssetClass.Equity, "XETRA"));

        // Its line leads with the kind's glyph, as the place's, the currency's and the zone's lead with theirs.
        Assert.Equal(Glyphs.Stocks, lines.Lines[1].Glyph);

        var answer = await lines.Lines[1].Search!.Find("MSFT", CancellationToken.None);
        Assert.All(answer.Lines, l =>
        {
            Assert.Null(l.Glyph);
            Assert.IsType<SettingsRadio>(l);
            Assert.NotNull(l.Checked);
        });
        Assert.Equal([false, true, false], answer.Lines.Select(l => l.Checked == true));
    }

    [Fact]
    public async Task S1307_a_typed_symbol_is_a_listed_one_and_text_no_symbol_has_is_refused()
    {
        var config = new StockConfig();
        var search = Build(config).Lines[1].Search!;

        (await search.Find("BTC-USD", CancellationToken.None)).Lines[0].Action!();
        Assert.Equal("BTC-USD", config.Symbol);
        Assert.Equal(QuoteMarket.Listed, config.Market);

        var refused = await search.Find("a/b?c", CancellationToken.None);
        Assert.Empty(refused.Lines);
        Assert.Equal(Str.WidgetsC_Stocks_Settings_SymbolRefused.Text(), refused.Note);
    }

    [Fact]
    public void S2776_S20466_a_holding_is_a_number_box_a_share_a_press_typed_to_eight_decimals()
    {
        var config = new StockConfig { Symbol = "MSFT" };
        SettingsSlider Line() => Assert.IsType<SettingsSlider>(Build(config).Lines.Single(l => l.Text == StockStr.WidgetsC_Stocks_Settings_Holding_Label.Text()));
        void Type(string typed) => Themia.Sdk.WinUI.Typed.Ask(Line()).Done(typed);

        Assert.True(Line().Free);
        Assert.Equal("0", Line().Shown);

        Type("12.5");
        Assert.Equal(12.5, config.SharesOwned);

        // A press of + is a whole share more, the part kept.
        var box = ((SettingsLine)Line()).Slider!;
        box.Commit(box.Value!.Value + box.Step);
        Assert.Equal(13.5, config.SharesOwned);

        Type("0.12345678");
        Assert.Equal(0.12345678, config.SharesOwned);
        Type("123456789.12");
        Assert.Equal(123456789.12, config.SharesOwned);
        Assert.Equal(4, _saves);

        // What is no amount is put back, never read as some other one.
        foreach (var refused in new[] { "lots", "-3", "1,000", "5 shares" })
        {
            Assert.NotNull(Themia.Sdk.WinUI.Typed.Ask(Line()).Refuse(refused));
            Type(refused);
        }

        Assert.Equal(123456789.12, config.SharesOwned);

        // Empty is no holding.
        Type(string.Empty);
        Assert.Null(config.SharesOwned);
        Assert.Equal(5, _saves);
    }
}
