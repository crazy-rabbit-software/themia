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
        var config = new TextElementConfig { Title = "t", Text = "a\nb", Weight = TextWeight.Semibold };
        var copy = (TextElementConfig)config.Clone();

        Assert.NotSame(config, copy);
        Assert.Equal((config.Title, config.Text, config.Weight), (copy.Title, copy.Text, copy.Weight));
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
    public void S24280_header_and_body_have_an_input_each_and_neither_changes_the_other()
    {
        var config = new TextElementConfig { Text = "a" };
        var saved = 0;

        // The page builds its lines again after every change.
        IReadOnlyList<SettingsLine> Lines()
        {
            var menu = new WidgetMenuLines(() => saved++);
            new TextElementModule().MenuLines(menu, config);
            return menu.Lines;
        }

        SettingsAsk Header() => Lines().OfType<SettingsAsk>().First();
        SettingsAsk Body() => Lines().OfType<SettingsAsk>().Last();
        Assert.Equal((2, false, true), (Lines().OfType<SettingsAsk>().Count(), Header().Lines, Body().Lines));
        Header().Done(" Notes ");
        Assert.Equal(("Notes", "a"), (config.Title, config.Text));
        Body().Done("b\r\nc");
        Assert.Equal(("Notes", "b\nc"), (config.Title, config.Text));
        Header().Done(string.Empty);
        Assert.Equal((string.Empty, "b\nc"), (config.Title, config.Text));
        Header().Done("Notes");
        Body().Done(string.Empty);
        Assert.Equal(("Notes", string.Empty), (config.Title, config.Text));
        Assert.Single(Lines().OfType<SettingsChoice>());
        Assert.Equal(5, saved);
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
    public void S16431_with_neither_it_says_its_name_and_to_add_them()
    {
        var none = TextElementView.Said(new TextElementConfig());
        Assert.True(none.Unset);
        Assert.Contains("Add your words", none.Lines);
        Assert.Equal((false, 1), (TextElementView.Said(new TextElementConfig { Text = "Zurich" }) is var some && some.Unset, some.Lines.Count));
    }

    [Fact]
    public void S21283_the_body_is_never_the_header()
    {
        var config = new TextElementConfig { Text = "Lunch\nAsk Sam" };
        Assert.Equal(["Lunch", "Ask Sam"], TextElementView.Said(config).Lines);

        config.Title = "Back at 14:00";
        Assert.Equal(["Lunch", "Ask Sam"], TextElementView.Said(config).Lines);

        // Where a low card has no room for the bar, the header stands over the body.
        var low = TextElementView.Said(config, header: true);
        Assert.Equal((3, true, "Back at 14:00"), (low.Lines.Count, low.Headed, low.Lines[0]));

        // A header alone leaves the body blank; the person's own choice asks for nothing.
        var alone = TextElementView.Said(new TextElementConfig { Title = "Back at 14:00" });
        Assert.Equal((0, false), (alone.Lines.Count, alone.Unset));
    }

    [Fact]
    public void S24473_an_empty_body_says_the_same_at_rest_and_as_it_is_typed_in()
    {
        var none = new TextElementConfig();
        Assert.Equal(TextElementView.Said(none).Lines, TextElementView.Said(none, typing: string.Empty).Lines);

        // Under a header the card is blank until it is typed in, then it says what to do alone; the header keeps its colour.
        var headed = TextElementView.Said(new TextElementConfig { Title = "Back at 14:00" }, header: true, typing: string.Empty);
        Assert.Equal(["Back at 14:00", "Add your words"], headed.Lines);
        var plan = WordFill.Arrange(headed, 300, 80, static (text, step, _) => new WordBox(text.Length * step.FontSize / 2, 1, text.Length * step.FontSize / 2, false));
        Assert.Equal([WordTone.Primary, WordTone.Disabled], plan.Parts.Select(p => p.Tone));
    }

    [Fact]
    public void S24473_a_header_over_the_body_is_typed_in_the_middle_it_stands_in()
    {
        // Its box is the whole line already: it was typed from the line's start.
        var said = TextElementView.Said(new TextElementConfig { Title = "Back at 14:00", Text = "Lunch" }, header: true) with { Align = ContentAlign.Center };
        var header = WordFill.Arrange(said, 300, 70, static (text, step, _) => new WordBox(text.Length * step.FontSize / 2, 1, text.Length * step.FontSize / 2, false)).Parts[0];
        Assert.Equal((header.X, header.Width, ContentAlign.Center), header.Typed());
    }

    [Fact]
    public void S24281_a_body_being_typed_is_what_the_card_plans_and_an_empty_one_asks_for_words()
    {
        var config = new TextElementConfig { Title = "Back at 14:00", Text = "Lunch" };
        Assert.Equal(["Lunch", "Ask Sam"], TextElementView.Said(config, typing: "Lunch\nAsk Sam").Lines);
        Assert.True(TextElementView.Said(config, typing: string.Empty).Unset);
        Assert.Equal("Lunch", config.Text);
    }
}
