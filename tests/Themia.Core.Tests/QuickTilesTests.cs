using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.Core.Tests;

/// <summary>[S-24520]..[S-24523] A search's quick picks: which, how many stand, and the keys on them.</summary>
public sealed class QuickTilesTests
{
    [Fact]
    public void S24522_every_symbol_is_well_formed_once_and_a_tile_s_words_are_short()
    {
        Assert.InRange(QuickSymbol.All.Count, 8, QuickTiles.Most);
        Assert.All(QuickSymbol.All, q =>
        {
            Assert.True(WebInput.IsPlausibleSymbol(q.Hit.Symbol), q.Hit.Symbol);
            Assert.InRange(q.Ticker.Length, 2, 5);
            Assert.InRange(q.Name.Length, 2, 12);
            Assert.NotEmpty(q.Hit.Name);
            Assert.Equal(q.Hit.Asset, MarketQuote.Classify(q.Hit.Symbol, q.Hit.Market, null));
        });
        Assert.Equal(QuickSymbol.All.Count, QuickSymbol.All.Select(q => q.Hit.Symbol).Distinct().Count());
        Assert.Equal(["NVDA", "AAPL", "MSFT"], QuickSymbol.All.Take(3).Select(q => q.Ticker));
    }

    [Theory]
    [InlineData("CHF", "USD/CHF EUR/CHF GBP/CHF EUR/USD")]
    [InlineData("EUR", "EUR/USD EUR/CHF EUR/GBP EUR/JPY USD/CHF")]
    [InlineData("SEK", "EUR/SEK USD/SEK GBP/SEK EUR/USD")]
    [InlineData("JPY", "USD/JPY EUR/JPY GBP/JPY EUR/USD")]
    public void S24521_the_pairs_with_the_user_s_own_currency_come_first(string own, string first)
    {
        var pairs = Currencies.QuickPairs(own);
        Assert.StartsWith(first, string.Join(' ', pairs.Select(p => $"{p.Base}/{p.Quote}")), StringComparison.Ordinal);
    }

    [Fact]
    public void S24521_twelve_of_each_all_published_none_twice_or_turned_round()
        => Assert.All(ExchangeRules.Published, own =>
        {
            var pairs = Currencies.QuickPairs(own);
            Assert.Equal(QuickTiles.Most, pairs.Count);
            Assert.All(pairs, p => Assert.True(p.Base != p.Quote && Currencies.All.Contains(p.Base) && Currencies.All.Contains(p.Quote)));
            Assert.Equal(pairs.Count, pairs.Select(p => string.CompareOrdinal(p.Base, p.Quote) < 0 ? p : (p.Quote, p.Base)).Distinct().Count());

            var codes = Currencies.Quick(own);
            Assert.Equal(own, codes[0]);
            Assert.Equal((QuickTiles.Most, QuickTiles.Most), (codes.Count, codes.Distinct().Count()));
        });

    [Fact]
    public void S24520_the_tiles_stand_in_the_room_the_results_have_under_the_default_s_line()
    {
        var columns = QuickTiles.Columns(P.WordsRoom(0), I.QuickLeast, P.StyleGap);
        Assert.Equal(3, columns);
        Assert.Equal(12, QuickTiles.Shown(QuickTiles.Most, columns));
        Assert.Equal(8, QuickTiles.Shown(QuickTiles.Most, 2));
        Assert.Equal(1, QuickTiles.Columns(50, I.QuickLeast, P.StyleGap));
        Assert.True(I.Option + FamilySpace.S2 + (QuickTiles.Rows * (I.QuickTile + P.StyleGap)) - P.StyleGap <= I.Found * I.Option);
    }

    [Theory]
    [InlineData(WidgetKey.Right, 0, 1)]
    [InlineData(WidgetKey.Right, 2, 3)]
    [InlineData(WidgetKey.Right, 10, 10)]
    [InlineData(WidgetKey.Left, 0, 0)]
    [InlineData(WidgetKey.Down, 1, 4)]
    [InlineData(WidgetKey.Down, 8, 10)]
    [InlineData(WidgetKey.Down, 9, 9)]
    [InlineData(WidgetKey.Up, 4, 1)]
    [InlineData(WidgetKey.Up, 2, -1)]
    [InlineData(WidgetKey.End, 0, 10)]
    [InlineData(WidgetKey.Home, 7, 0)]
    public void S24520_the_arrows_go_over_the_tiles(WidgetKey key, int at, int to) => Assert.Equal(to, QuickTiles.Next(key, at, 11, 3));

    [Fact]
    public void S24520_enter_is_the_tile_s_own() => Assert.Null(QuickTiles.Next(WidgetKey.Enter, 0, 11, 3));

    [Fact]
    public void S24520_a_tile_picked_takes_the_mark_from_the_line_over_it()
    {
        static SettingsRadio One(string text, bool holds) => new(text, text, holds, () => { });
        var picked = SearchPicks.Picked(new SettingsSearchAnswer([One("Default", true)]) { Tiles = [One("A", false), One("B", false)] }, 2);
        Assert.False(Assert.IsType<SettingsRadio>(picked.Lines[0]).Holds);
        Assert.Equal([false, true], picked.Tiles.Select(t => t.Holds));
    }

    [Fact]
    public void S24523_a_lookup_told_to_forget_asks_again()
    {
        var answers = new LookupAnswers<string>();
        answers.Asking("quote", string.Empty);
        Assert.True(answers.Answered("quote", string.Empty, "EUR"));
        answers.Forget("quote");
        Assert.True(answers.Wants("quote", string.Empty));
    }
}
