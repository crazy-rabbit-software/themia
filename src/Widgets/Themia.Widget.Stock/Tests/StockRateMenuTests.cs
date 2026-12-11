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
    public void S5148_appearance_then_base_currency_and_the_source()
    {
        var lines = Build(new StockConfig());

        Assert.Equal(
            [Str.Online_Rates_Settings_Base_Label.Text(), Str.Online_Rates_Settings_Quote_Label.Text()],
            lines.Lines.Where(l => l.Search is not null).Select(l => l.Text));
        Assert.True(lines.Lines[^1].Note);

        // [S-18686] Its item base is a choice of its Style picker, never a line of its own.
        Assert.DoesNotContain(lines.Lines, l => l.Shares == SharedSettings.ItemBase.Key);
    }

    [Fact]
    public async Task S5148_the_unset_choice_heads_the_codes_and_typing_narrows_them()
    {
        var search = Build(new StockConfig()).Lines[1].Search!;

        var all = await search.Find(string.Empty, CancellationToken.None);
        Assert.Equal(ExchangeRules.Published.Count + 1, all.Lines.Count);
        Assert.True(all.Lines[0].Checked);

        var swiss = await search.Find("ch", CancellationToken.None);
        Assert.Equal(["CHF"], swiss.Lines.Skip(1).Select(l => l.Text));
    }

    [Fact]
    public async Task S5148_a_pick_stores_the_code_once_and_the_current_one_nothing()
    {
        var config = new StockConfig { QuoteCurrency = "USD" };
        var search = Build(config).Lines[2].Search!;
        Assert.Equal("USD", search.Value);

        var answer = await search.Find("u", CancellationToken.None);
        answer.Lines.Single(l => l.Text == "USD").Action!();
        Assert.Equal(0, _saves);

        (await search.Find("jp", CancellationToken.None)).Lines.Single(l => l.Text == "JPY").Action!();
        Assert.Equal("JPY", config.QuoteCurrency);
        Assert.Equal(1, _saves);
    }
}
