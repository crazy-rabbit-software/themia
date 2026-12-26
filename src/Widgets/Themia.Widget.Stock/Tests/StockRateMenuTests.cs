using Themia.Core.Localization;
using Themia.App.Shell.Config;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Stock.Tests;

/// <summary>[S-5148] [S-17700] The Stocks widget's options showing a rate: what it shows, then the pair as two searches over the published codes.</summary>
public sealed class StockRateMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(StockConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        config.Shows = StockShows.ExchangeRate;
        new StockModule().MenuLines(lines, config);
        return lines;
    }

    [Fact]
    public void S17700_what_it_shows_heads_the_page_and_a_switch_shows_the_other_subject_s_lines()
    {
        var config = new StockConfig();
        var lines = Build(config);
        Assert.Equal(StockStr.Stocks_Shows.Text(), lines.Lines[0].Text);

        // [S-11753] The pair is the shared setting's line on the rate, and no symbol is offered.
        Assert.All(lines.Lines.Where(l => l.Search is not null), l => Assert.Equal(SharedSettings.ExchangePair.Key, l.Shares));
        Assert.DoesNotContain(lines.Lines, l => l.Text == Str.Stocks_Tab_Symbols.Text());

        // Back to a stock: its symbol, no pair.
        config.Shows = StockShows.Stock;
        var stock = new WidgetMenuLines(() => { });
        new StockModule().MenuLines(stock, config);
        Assert.Contains(stock.Lines, l => l.Text == Str.Stocks_Tab_Symbols.Text());
        Assert.DoesNotContain(stock.Lines, l => l.Text == Str.Online_Rates_Settings_Base_Label.Text());
    }

    [Fact]
    public void S5148_the_base_then_the_currency()
    {
        var lines = Build(new StockConfig());

        Assert.Equal(
            [Str.Online_Rates_Settings_Base_Label.Text(), Str.Online_Rates_Settings_Quote_Label.Text()],
            lines.Lines.Where(l => l.Search is not null).Select(l => l.Text));
    }

    private static string Row(string code) => $"{Currencies.Name(code)} — {code}";

    [Fact]
    public async Task S5148_the_unset_choice_stands_where_nothing_is_typed_and_typing_finds_the_currencies_alone()
    {
        var search = Build(new StockConfig()).Lines[1].Search!;

        var all = await search.Find(string.Empty, CancellationToken.None);
        Assert.True(Assert.Single(all.Lines).Checked);

        // What is typed stands first, so Enter takes it: until 2026-12-26 Enter took "Windows (EUR)" whatever was typed.
        Assert.Equal(Row("CHF"), (await search.Find("chf", CancellationToken.None)).Lines[0].Text);
        Assert.Equal(Row("CHF"), (await search.Find("franc", CancellationToken.None)).Lines[0].Text);
        Assert.Empty((await search.Find("bitcoin", CancellationToken.None)).Lines);
    }

    [Fact]
    public async Task S5148_a_pick_stores_the_code_once_and_the_current_one_nothing()
    {
        var config = new StockConfig { QuoteCurrency = "USD" };
        var search = Build(config).Lines[2].Search!;
        Assert.Equal("USD", search.Value);

        var answer = await search.Find("usd", CancellationToken.None);
        Assert.True(answer.Lines[0].Checked);
        answer.Lines[0].Action!();
        Assert.Equal(0, _saves);

        (await search.Find("jp", CancellationToken.None)).Lines[0].Action!();
        Assert.Equal("JPY", config.QuoteCurrency);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public async Task S5148_the_quick_picks_are_pairs_for_the_base_and_currencies_for_the_price()
    {
        var config = new StockConfig { BaseCurrency = "USD", QuoteCurrency = "CHF" };
        var pairs = await Build(config).Lines[1].Search!.Find(" ", CancellationToken.None);
        Assert.Equal("USD/CHF", Assert.Single(pairs.Tiles, t => t.Holds).Text);

        pairs.Tiles.Single(t => t.Text == "USD/CHF").Pick();
        Assert.Equal(0, _saves);
        pairs.Tiles.Single(t => t.Text == "GBP/USD").Pick();
        Assert.Equal(("GBP", "USD", 1), (config.BaseCurrency, config.QuoteCurrency, _saves));

        // The same answer still stands on the page: back again is a pick too.
        pairs.Tiles.Single(t => t.Text == "USD/CHF").Pick();
        Assert.Equal(("USD", "CHF", 2), (config.BaseCurrency, config.QuoteCurrency, _saves));

        var quotes = await Build(config).Lines[2].Search!.Find(string.Empty, CancellationToken.None);
        Assert.Equal("CHF", Assert.Single(quotes.Tiles, t => t.Holds).Text);
        Assert.Equal(Currencies.Name("CHF"), Assert.Single(quotes.Tiles, t => t.Holds).Value);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task S5148_a_pair_typed_in_either_line_is_picked_whole(int line)
    {
        var config = new StockConfig();
        var answer = await Build(config).Lines[line].Search!.Find("usd/chf", CancellationToken.None);
        Assert.EndsWith("USD/CHF", answer.Lines[0].Text, StringComparison.Ordinal);
        Assert.EndsWith("CHF/USD", answer.Lines[1].Text, StringComparison.Ordinal);
        answer.Lines[1].Action!();
        Assert.Equal(("CHF", "USD", 1), (config.BaseCurrency, config.QuoteCurrency, _saves));
    }

    [Fact]
    public async Task S23961_a_stock_s_own_currency_takes_one_currency_never_a_pair()
    {
        var config = new StockConfig();
        var lines = new WidgetMenuLines(() => _saves++);
        new StockModule().MenuLines(lines, config);
        var search = lines.Lines.Single(l => l.Text == Str.Online_Rates_Settings_Quote_Label.Text()).Search!;
        Assert.Empty((await search.Find("usd/chf", CancellationToken.None)).Lines);
        (await search.Find("yen", CancellationToken.None)).Lines[0].Action!();
        Assert.Equal("JPY", config.Currency);
    }
}
