using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-1501] The scratchpad's options on its page: the pen's colour and size, Show tools; nothing that clears.</summary>
public sealed class ScratchpadMenuTests
{
    private int _saves;
    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(ScratchpadConfig config, INotes? pool = null)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        ScratchpadMenu.Lines(lines, config, pool);
        return lines;
    }

    [Fact]
    public void S1501_the_drawing_then_pen_colour_and_size_then_show_tools_apart()
    {
        var lines = Build(new ScratchpadConfig());

        Assert.Equal(
            [ScratchpadStr.Scratchpad_Drawing.Text(), "|", ScratchpadStr.Scratchpad_PenColorLabel.Text(), ScratchpadStr.Scratchpad_PenSizeLabel.Text()],
            lines.Lines.Select(l => l.IsSeparator ? "|" : l.Text));

        // [S-19003] The tools are its one part, the switch alone at the top.
        Assert.Equal(ScratchpadStr.WidgetsC_Scratchpad_Settings_ShowTools_Label.Text(), lines.StyleLines[0].Text);
        Assert.DoesNotContain(lines.Lines, l => l.Danger);
    }

    [Fact]
    public void S1501_the_pen_colour_offers_the_six_inks_and_no_default()
    {
        var colour = Build(new ScratchpadConfig()).Lines[2].Colour!;

        Assert.Null(colour.Options.DefaultLabel);
        Assert.Equal(InkPalette.Inks.Select(i => i.Hex), colour.Options.Presets.Select(p => p.Hex));
    }

    [Fact]
    public void S1501_an_ink_picked_is_the_pen_colour_and_saves_once()
    {
        var config = new ScratchpadConfig();
        var ink = InkPalette.Inks[^1].Hex;
        Build(config).Lines[2].Colour!.Choose(ink);

        Assert.Equal(ink, config.PenColor, ignoreCase: true);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S1501_the_pen_size_is_typed_from_1_to_24_px()
    {
        var config = new ScratchpadConfig();
        var size = Build(config).Lines[3];
        Assert.Equal("3 px", size.Value);

        _asked = Typed.Ask(size);
        var ask = Assert.IsType<WidgetTextAsk>(_asked);
        // [S-20123] A slider with its box: "8 px" read in its unit, a number held to 1..24 px.
        Assert.NotNull(ask.Refuse("thick"));

        ask.Done("8 px");
        Assert.Equal(8, config.PenWidth);
        Assert.Equal(1, _saves);
        ask.Done("25");
        Assert.Equal(24, config.PenWidth);
    }

    [Fact]
    public void S1501_show_tools_turns_them_off_and_saves_once()
    {
        var config = new ScratchpadConfig { HiddenParts = [] };
        Build(config).StyleLines[0].Action!();

        Assert.False(Themia.Sdk.Parts.PartRules.Shows(config, Themia.Core.Model.ScratchpadPart.Tools));
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S24568_the_page_picks_renames_makes_and_deletes_drawings()
    {
        var pool = new DrawingPool();
        var (plan, garden) = (pool.Create("Floor plan"), pool.Create("Garden"));
        var config = new ScratchpadConfig { DrawingId = plan };
        Themia.Core.Settings.SettingsLine Drawings() => Build(config, pool).Lines[0];

        Assert.Equal("Floor plan", Drawings().Value);
        Drawings().Children!.Single(l => l.Text == "Garden").Action!();
        Assert.Equal((garden, 1), (config.DrawingId, _saves));

        Typed.Ask(Drawings().Children!.Single(l => l.Text == Str.Menu_Rename.Text()))!.Done("Yard");
        Assert.Equal("Yard", pool.Find(garden)!.Title);

        // Deleting asks first, naming it.
        var delete = Drawings().Children!.Single(l => l.Text == ScratchpadStr.Scratchpad_DeleteDrawing.Text());
        Assert.True(delete.Danger);
        Assert.NotNull(pool.Find(garden));

        Drawings().Children!.Single(l => l.Text == ScratchpadStr.Scratchpad_NewDrawing.Text()).Action!();
        Assert.Equal(ScratchpadStr.Scratchpad_Drawing.Text(), pool.Find(config.DrawingId)!.Title);

        // One deleted elsewhere is said, and the others are there to pick.
        pool.Delete(config.DrawingId!);
        Assert.Null(Drawings().Value);
        Assert.Contains(Drawings().Children!, l => l.Text == ScratchpadStr.Scratchpad_Deleted.Text());
    }
}
