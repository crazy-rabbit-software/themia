using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>
/// [S-1497] The scratchpad: its presets, and its options through the real state file. Moved with the widget from Core's DeskParityTests and
/// DeskSketchConfigTests, unchanged in what they assert.
/// </summary>
public sealed class ScratchpadTests
{
    private static readonly WidgetId Id = new("scratchpad");

    [Theory]
    [InlineData(1, 2)]
    [InlineData(3, 2)]
    [InlineData(3.1, 4)]
    [InlineData(6, 4)]
    [InlineData(7, 8)]
    [InlineData(24, 8)]
    public void S1497_a_width_marks_the_nearest_nib(double width, double nib)
        => Assert.Equal(nib, InkPalette.NearestWidth(width));

    [Fact]
    public void S1497_an_ink_matches_its_hex_however_it_was_written()
    {
        var blue = InkPalette.Inks[0];

        Assert.True(InkPalette.Matches(blue, "#0078d4"));
        Assert.True(InkPalette.Matches(blue, "0078D4"));
        Assert.False(InkPalette.Matches(blue, "#F43F5E"));
        Assert.False(InkPalette.Matches(blue, null));
        Assert.Equal(InkPalette.Inks.Count, InkPalette.Inks.Select(ink => ink.Hex).Distinct().Count());
    }

    [Fact]
    public void S1497_the_inks_are_swatches_of_the_host_palette()
    {
        // [S-1549] One palette: every ink is one of the picker's own presets, under its name there.
        foreach (var ink in InkPalette.Inks)
        {
            Assert.Contains(ink, Themia.Core.Settings.ColorPresets.Surfaces);
        }

        Assert.Equal(6, InkPalette.Inks.Count);
        Assert.Equal(InkPalette.Inks[0].Hex, ScratchpadConfig.DefaultPenColor);
    }

    [Fact]
    public void S21717_a_new_pad_is_300_by_230_with_its_title_bar_and_without_its_tools_too()
    {
        Assert.Equal(new SizeDip(300, 230), ScratchpadLayout.Sizing(new ScratchpadConfig()).Natural);
        Assert.Equal(new SizeDip(300, 230), ScratchpadLayout.Sizing(new ScratchpadConfig { HiddenParts = [Themia.Core.Model.ScratchpadPart.Tools] }).Natural);
    }

    [Fact]
    public async Task The_pen_the_parts_and_the_drawing_shown_survive_the_state_file()
    {
        var reloaded = await StateRoundTrip.Of(Id, new ScratchpadConfig
        {
            DrawingId = "1a2b3c4d5e6f708192a3b4c5d6e7f809",
            PenColor = "#F43F5E",
            PenWidth = 6,
            HiddenParts = [Themia.Core.Model.ScratchpadPart.Tools],
        });

        Assert.Equal(("1a2b3c4d5e6f708192a3b4c5d6e7f809", "#F43F5E", 6.0), (reloaded.DrawingId, reloaded.PenColor, reloaded.PenWidth));
        Assert.False(Themia.Sdk.Parts.PartRules.Shows(reloaded, Themia.Core.Model.ScratchpadPart.Tools));
    }

    [Fact]
    public void S24567_a_copy_of_the_widget_shows_the_same_drawing()
        => Assert.Equal("a", ((ScratchpadConfig)new ScratchpadConfig { DrawingId = "a" }.Clone()).DrawingId);

    [Fact]
    public void A_pen_colour_that_no_longer_parses_falls_back_instead_of_reaching_a_brush()
    {
        Assert.Equal(ScratchpadConfig.DefaultPenColor, new ScratchpadConfig { PenColor = "chartreuse" }.EffectivePenColor);
        Assert.Equal(ScratchpadConfig.DefaultPenColor, new ScratchpadConfig { PenColor = string.Empty }.EffectivePenColor);

        // A valid colour is normalised rather than passed through: "#abc" has to reach a brush as
        // something the brush parser will take.
        Assert.Equal("#AABBCC", new ScratchpadConfig { PenColor = "#abc" }.EffectivePenColor);
    }
}
