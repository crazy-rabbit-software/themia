using Themia.Core.Localization;
using Themia.App.Shell.Config;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Clipboard.Tests;

/// <summary>[S-1450] [S-20010] The Clipboard's options on its page: density and timestamps on the Layout tab, entries typed and the privacy note on Content.</summary>
public sealed class ClipboardMenuTests
{
    private int _saves;
    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(ClipboardConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ClipboardMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S1450_S20010_layout_is_density_and_timestamps_content_the_entries_kept_and_the_privacy_note_last()
    {
        var lines = Build(new ClipboardConfig());

        Assert.Equal(ClipboardStr.WidgetsA_Clipboard_Settings_Entries_Label.Text(), lines.Lines[0].Text);
        Assert.Equal("50 items", lines.Lines[0].Value);
        Assert.Equal(2, lines.Lines.Count);

        // [S-20010] No Rows line (WR-124); [S-19003] when each entry was copied is its part, in the Details card.
        Assert.Equal([Str.Kit_Density.Text(), Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details)], lines.StyleLines.Select(l => l.Text));
        Assert.Equal([ClipboardStr.WidgetsA_Clipboard_Settings_Timestamp_Label.Text()], lines.StyleLines[1].Children!.Select(l => l.Text));
        var note = lines.Lines[^1];
        Assert.True(note.Note);
        Assert.Equal(ClipboardStr.WidgetsA_Clipboard_Settings_PrivacyNote.Text(), note.Text);
        Assert.Null(note.Action);
    }

    [Fact]
    public void S1450_the_menu_offers_nothing_that_clears_or_keeps_the_history()
        => Assert.DoesNotContain(Build(new ClipboardConfig()).Lines, l => l.Danger);

    [Fact]
    public void S1450_entries_are_typed_inside_1_to_200()
    {
        var config = new ClipboardConfig();
        _asked = Typed.Ask(Build(config).Lines.Single(l => l.Text == ClipboardStr.WidgetsA_Clipboard_Settings_Entries_Label.Text()));
        var ask = Assert.IsType<WidgetTextAsk>(_asked);

        // [S-2370] A number box: words that read as no number are refused, a number is held to 1..200.
        Assert.NotNull(ask.Refuse("lots"));

        ask.Done("12");
        Assert.Equal(12, config.Capacity);
        Assert.Equal(1, _saves);
        Assert.Equal(200, Held(ClipboardStr.WidgetsA_Clipboard_Settings_Entries_Label.Text(), "201"));
        Assert.Equal(1, Held(ClipboardStr.WidgetsA_Clipboard_Settings_Entries_Label.Text(), "0"));
    }

    private int Held(string line, string typed)
    {
        var config = new ClipboardConfig();
        Typed.Ask(Build(config).Lines.Single(l => l.Text == line)).Done(typed);
        return config.Capacity;
    }

    [Fact]
    public void S1450_the_timestamp_switch_turns_them_off_and_saves_once()
    {
        var config = new ClipboardConfig { HiddenParts = [] };
        Build(config).StyleLines[1].Children![0].Action!();

        Assert.False(Themia.Sdk.Parts.PartRules.Shows(config, Themia.Core.Model.ClipboardPart.Timestamp));
        Assert.Equal(1, _saves);
    }
}
