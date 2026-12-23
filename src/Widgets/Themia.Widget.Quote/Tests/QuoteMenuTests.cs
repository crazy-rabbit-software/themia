using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Quote.Tests;

/// <summary>[S-1502] The quote widget's options on its page: the list, the author switch, the shuffle, the cadence.</summary>
public sealed class QuoteMenuTests
{
    private int _saves;
    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(QuoteConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        QuoteMenu.Lines(lines, config);
        return lines;
    }

    private static QuoteConfig Two() => new() { Quotes = [new() { Text = "First", Author = "A" }, new() { Text = "Second" }] };

    private SettingsLine Quotes(QuoteConfig config) => Build(config).Lines[0];

    [Fact]
    public void S1502_appearance_then_quotes_author_shuffle_and_refresh()
    {
        var lines = Build(Two());

        Assert.Equal(
            [QuoteStr.WidgetsC_Quote_Settings_Quotes.Text(), QuoteStr.Quote_Shuffle.Text(), Str.Common_Refresh.Text()],
            lines.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));

        // [S-19003] Who said it and what comes next are its parts, in the Details card.
        Assert.Equal(Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), lines.StyleLines[0].Text);
        Assert.Equal([QuoteStr.WidgetsC_Quote_Settings_ShowAuthor_Label.Text(), QuoteStr.Quote_Next.Text()], lines.StyleLines[0].Children!.Select(l => l.Text));
    }

    [Fact]
    public void S1502_with_one_quote_or_none_there_is_no_rotation_to_set()
    {
        foreach (var config in (QuoteConfig[])[new() { Quotes = [new() { Text = "Only" }] }, new() { Quotes = [] }, new() { Quotes = [new() { Text = "Only" }, new() { Text = " " }], Shuffle = true }])
        {
            var lines = Build(config).Lines;

            Assert.Equal(
                [QuoteStr.WidgetsC_Quote_Settings_Quotes.Text()],
                lines.Select(l => l.Text));
            Assert.DoesNotContain(lines, l => l.IsSeparator);
        }
    }

    [Fact]
    public void S1502_reshuffle_is_offered_with_the_shuffle_only_and_deals_a_new_seed()
    {
        var config = Two();
        config.Shuffle = true;
        var seed = config.Seed;

        var reshuffle = Build(config).Lines.Single(l => l.Text == QuoteStr.WidgetsC_Quote_Settings_Reshuffle_Label.Text());
        reshuffle.Action!();

        Assert.Equal(seed + 1, config.Seed);
        Assert.Equal(1, _saves);
        Assert.DoesNotContain(Build(Two()).Lines, l => l.Text == QuoteStr.WidgetsC_Quote_Settings_Reshuffle_Label.Text());
    }

    [Fact]
    public void S1502_the_list_names_each_quote_by_its_text_and_adds_a_typed_one()
    {
        var config = Two();
        var list = Quotes(config).Children!;
        Assert.Equal(["First", "Second"], list.Where(l => l.Children is not null).Select(l => l.Text));

        _asked = Typed.Ask(list.Single(l => l.Text == Str.Menu_Add.Text()));
        _asked!.Done("  Third  ");

        Assert.Equal("Third", config.Quotes[^1].Text);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S1502_with_no_quote_left_the_list_says_so()
    {
        var list = Quotes(new QuoteConfig { Quotes = [] }).Children!;
        Assert.Contains(list, l => l.Note && l.Text == QuoteStr.WidgetsC_Quote_Settings_EmptyList.Text());
    }

    [Fact]
    public void S1502_a_quote_s_text_is_changed_by_rename_and_its_author_by_author()
    {
        var config = Two();
        var first = Quotes(config).Children!.Single(l => l.Text == "First").Children!;

        _asked = Typed.Ask(first.Single(l => l.Text == Str.Menu_Rename.Text()));
        Assert.Equal("First", _asked!.Initial);
        _asked.Done("Changed");
        Assert.Equal("Changed", config.Quotes[0].Text);

        _asked = Typed.Ask(first.Single(l => l.Text == QuoteStr.WidgetsC_Quote_Menu_Author.Text()));
        Assert.True(_asked!.AllowEmpty);
        _asked.Done(" ");
        Assert.Equal(string.Empty, config.Quotes[0].Author);
        Assert.Equal(2, _saves);
    }

    [Fact]
    public void S1502_the_text_or_author_it_holds_typed_again_saves_nothing()
    {
        var item = new QuoteItem { Text = "Same", Author = "Who" };

        Assert.False(QuoteMenu.SetText(item, " Same "));
        Assert.False(QuoteMenu.SetText(item, "   "));
        Assert.False(QuoteMenu.SetAuthor(item, "Who"));
        Assert.Equal("Same", item.Text);
    }

    [Fact]
    public void S21294_what_comes_next_is_a_switch_on_by_default()
    {
        var config = Two();
        var next = Assert.IsType<SettingsToggle>(Build(config).StyleLines[0].Children!.Single(l => l.Text == QuoteStr.Quote_Next.Text()));
        Assert.True(next.On);
        next.Action!();

        Assert.Equal([QuotePart.Next], config.HiddenParts);
        config.Quotes.RemoveAt(1);
        Assert.False(config.Offers(QuotePart.Next));
    }

    [Fact]
    public void S11306_it_has_no_lines_setting()
    {
        Assert.Null(typeof(QuoteConfig).GetProperty("Lines"));
        Assert.Single(Build(Two()).StyleLines);
    }

    [Fact]
    public void S1502_a_cadence_picked_is_stored_once()
    {
        var config = Two();
        // [S-20396] A slider whose steps are the cadences, most often first.
        var refresh = Assert.IsType<SettingsSteps>(Build(config).Lines.Single(l => l.Text == Str.Common_Refresh.Text()));
        Assert.Equal(["Every hour", "Every day", "On click only"], refresh.Stops.Select(s => s.Text));
        Assert.Equal((int)refresh.At, refresh.Stops.ToList().FindIndex(s => s.Text == refresh.Value));
        refresh.Stops[0].Pick();

        Assert.Equal(QuoteCadence.Hourly, config.Cadence);
        Assert.Equal(1, _saves);
    }
}
