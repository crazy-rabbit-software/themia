using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Text.Tests;

/// <summary>[S-10100]..[S-10102] [S-21282]..[S-21288] Own text: its words, its settings and what it says before any.</summary>
public sealed class ElementsTests
{
    [Fact]
    public void S10100_a_copy_keeps_everything_and_is_a_config_of_its_own()
    {
        var config = new TextElementConfig { Text = "a\nb", Weight = TextWeight.Semibold };
        var copy = (TextElementConfig)config.Clone();

        Assert.NotSame(config, copy);
        Assert.Equal((config.Text, config.Weight), (copy.Text, copy.Weight));
    }

    [Fact]
    public void S21282_line_breaks_are_kept_and_split_the_words_into_the_typed_lines()
    {
        Assert.Equal("Back at 14:00\nLunch", TextElementConfig.Clean("  Back at 14:00\r\nLunch \r\n"));
        Assert.Equal("a\nb", TextElementConfig.Clean("a\rb"));
        Assert.Equal(["a", "", "b"], TextElementConfig.Lines("a \n\n b"));
        Assert.Empty(TextElementConfig.Lines(" \n "));
    }

    [Fact]
    public void S21288_its_settings_are_the_words_in_several_lines_and_the_weight()
    {
        var config = new TextElementConfig { Text = "a" };
        var saved = 0;
        var menu = new WidgetMenuLines(() => saved++);
        new TextElementModule().MenuLines(menu, config);

        var words = Assert.Single(menu.Lines.OfType<SettingsAsk>());
        Assert.True(words.Lines);
        words.Done("a\r\nb");
        Assert.Equal("a\nb", config.Text);
        Assert.Single(menu.Lines.OfType<SettingsChoice>());
        Assert.Empty(menu.Lines.OfType<SettingsToggle>());
        Assert.Equal(1, saved);
    }

    [Fact]
    public void S21288_escape_in_an_unchanged_box_of_several_lines_is_left_to_the_page()
    {
        // The box hands its breaks back as carriage returns.
        Assert.False(TypedText.Changed("Back at 14:00\rLunch", "Back at 14:00\nLunch", lines: true));
        Assert.True(TypedText.Changed("Back at 14:00\rLunch\r", "Back at 14:00\nLunch", lines: true));
        Assert.Equal("Back at 14:00\nLunch", TypedText.Of("Back at 14:00\rLunch", lines: true));
        Assert.True(TypedText.Changed("b", "a", lines: false));
    }

    [Fact]
    public void S16430_own_text_stands_at_the_left_until_an_alignment_is_chosen()
    {
        Assert.Equal(ContentAlign.Left, ContentAlignment.Shown(new WidgetInstance { Id = "a", Config = new TextElementConfig { Text = "Zurich" } }));
        Assert.Equal(ContentAlign.Center, ContentAlignment.Shown(new WidgetInstance { Id = "b", Config = new TextElementConfig(), Align = ContentAlign.Center }));
    }

    [Fact]
    public void S16431_without_words_it_says_its_name_and_to_add_them()
    {
        var none = TextElementView.Said(new TextElementConfig(), barred: true, gaveWay: false);
        var some = TextElementView.Said(new TextElementConfig { Text = "Zurich" }, barred: false, gaveWay: false);

        Assert.True(none.Unset);
        Assert.Contains("Add your words", none.Lines);
        Assert.False(some.Unset);
        Assert.Equal(["Zurich"], some.Lines);
    }

    [Fact]
    public void S21283_the_first_line_is_the_title_bar_and_the_body_says_the_rest()
    {
        var config = new TextElementConfig { Text = "Back at 14:00\nLunch\nAsk Sam" };
        Assert.Equal(["Lunch", "Ask Sam"], TextElementView.Said(config, barred: true, gaveWay: false).Lines);

        // Without the bar every line is alike; where a low card has no room for it, the first stays its title.
        var hidden = TextElementView.Said(config, barred: false, gaveWay: false);
        Assert.Equal((3, false), (hidden.Lines.Count, hidden.Headed));
        var low = TextElementView.Said(config, barred: false, gaveWay: true);
        Assert.Equal((3, true), (low.Lines.Count, low.Headed));
    }
}
