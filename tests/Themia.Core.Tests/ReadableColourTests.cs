using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>The look's colours as a light and a dark one, and the rule that keeps text readable on them ([S-24340]..[S-24345]).</summary>
public sealed class ReadableColourTests
{
    private static readonly bool[] Modes = [true, false];

    private static readonly RgbColor[] Wallpapers = [new(0, 0, 0), new(255, 255, 255)];

    /// <summary>Colours round the wheel at every lightness and two strengths, the greys with them.</summary>
    public static IEnumerable<RgbColor> Anything()
        => from h in Enumerable.Range(0, 12)
           from s in new[] { 0, 0.5, 1.0 }
           from l in Enumerable.Range(0, 11)
           select ColorFormats.FromHsl(new HslColor(h * 30, s, l / 10.0));

    public static TheoryData<DesignPresetId, bool> EveryStyleInBothModes()
    {
        var data = new TheoryData<DesignPresetId, bool>();
        foreach (var preset in DesignPresets.All)
        {
            data.Add(preset.Id, true);
            data.Add(preset.Id, false);
        }

        return data;
    }

    [Fact]
    public void S24341_a_colour_set_for_one_mode_gives_the_others_in_the_same_hue()
    {
        var cream = ColourPair.None.With(dark: false, "#faf6ee");
        Assert.Equal(("#FAF6EE", string.Empty), (cream.Light, cream.Dark));
        Assert.Equal("#FAF6EE", cream.In(dark: false));

        Assert.True(HexColor.TryParse(cream.In(dark: true), out var r, out var g, out var b));
        var night = ColorFormats.ToHsl(new RgbColor(r, g, b));
        Assert.InRange(night.H, 35, 45);
        Assert.InRange(night.L, 0, 0.1);

        // An accent stands for itself.
        Assert.Equal("#FAF6EE", cream.Shared(dark: true));

        // Set for the other mode as well, each is its own; cleared, it follows again.
        var both = cream.With(dark: true, "#322B24");
        Assert.Equal(("#FAF6EE", "#322B24"), (both.In(dark: false), both.In(dark: true)));
        Assert.Equal(cream, both.With(dark: true, string.Empty));
        Assert.False(ColourPair.None.IsSet);
        Assert.Equal(string.Empty, ColourPair.None.In(dark: true));
    }

    [Fact]
    public void S24341_a_fill_picked_in_one_mode_keeps_the_others_colour()
    {
        var picked = FillChoice.Default().With(dark: true, "#322B24", 0.8);
        Assert.Equal((FillKind.Colour, "#322B24", string.Empty, 0.8), (picked.Kind, picked.Colours.Dark, picked.Colours.Light, picked.Opacity));
        Assert.Equal(new ColourPair("#FAF6EE", "#322B24"), picked.With(dark: false, "#FAF6EE", 0.8).Colours);

        // What a Default only remembers of an earlier colour does not come back with a pick.
        var remembered = new FillChoice { Colours = ColourPair.Of("#FF0000") };
        Assert.Equal(string.Empty, remembered.With(dark: true, "#322B24", 1).Colours.Light);
    }

    /// <summary>[S-24342] The faults this ends: Midnight in light mode was black text on black cards, Paper and Daylight in dark mode white on white.</summary>
    [Theory]
    [InlineData(DesignPresetId.Midnight, false)]
    [InlineData(DesignPresetId.Paper, true)]
    [InlineData(DesignPresetId.Daylight, true)]
    public void S24342_a_style_is_light_in_light_mode_and_dark_in_dark(DesignPresetId id, bool dark)
    {
        var design = new DesignState { Theme = dark ? AppTheme.Dark : AppTheme.Light };
        DesignPresets.Apply(design, id);

        var card = DesignLook.Card(design.Background, dark, frosted: false).Colour!.Value;
        Assert.Equal(dark, LiquidGlass.Luminance(card) < 0.2);
        Assert.True(ReadableColour.OfText(card, dark) >= ReadableColour.Text, $"{id}: {ReadableColour.OfText(card, dark):0.0}");
    }

    /// <summary>[S-24342] Every style in both modes, over a black and a white wallpaper where its cards are see-through; the glass has its own rule ([S-2123]).</summary>
    [Theory]
    [MemberData(nameof(EveryStyleInBothModes))]
    public void S24342_every_styles_text_reads_and_its_accent_shows_in_both_modes(DesignPresetId id, bool dark)
    {
        var values = DesignPresets.Get(id).Values;
        var design = new DesignState();
        DesignPresets.Apply(design, id);
        var card = DesignLook.Card(values.Background, dark, frosted: values.BlurBehind);
        if (card.Painted && values.Material == CardMaterial.Solid)
        {
            foreach (var wallpaper in Wallpapers)
            {
                var ground = DesignLook.Over(FillChoice.Alpha(card.Opacity), card.Colour!.Value, wallpaper);
                Assert.True(ReadableColour.OfText(ground, dark) >= ReadableColour.Text, $"{id}, dark {dark}: {ReadableColour.OfText(ground, dark):0.0}");
            }
        }

        // A style's own colours are drawn exactly: the rule finds nothing to move in them.
        if (values.Background.Kind == FillKind.Colour)
        {
            Assert.Equal(values.Background.Colours.In(dark), Hex(card.Colour!.Value));
            var accent = DesignLook.Accent(design, dark)!.Value;
            Assert.Equal(values.Accent.In(dark), Hex(accent));
            Assert.True(ReadableColour.Contrast(DesignLook.AccentFill(accent, dark), card.Colour.Value) >= ReadableColour.Shape, $"{id}, dark {dark}: accent");
        }
    }

    [Fact]
    public void S24342_text_reads_on_any_picked_card_and_item_in_both_modes()
    {
        foreach (var colour in Anything())
        {
            foreach (var dark in Modes)
            {
                // Picked in this mode, and followed from the other one.
                foreach (var fill in Modes.Select(picked => FillChoice.Default().With(picked, Hex(colour), 1)))
                {
                    var drawn = DesignLook.Card(fill, dark, frosted: false);
                    var card = drawn.Colour!.Value;
                    Assert.True(ReadableColour.OfText(card, drawn.Dark) >= ReadableColour.Text, $"card {Hex(colour)}, dark {dark}: {Hex(card)}");
                    foreach (var state in new[] { ItemState.Rest, ItemState.Hover, ItemState.Pressed, ItemState.Selected, ItemState.SelectedHover })
                    {
                        var ink = ItemLook.On(fill, dark);
                        var item = ItemLook.Ink(ItemRole.Row, state, fill, dark).Colour!.Value;
                        Assert.True(ReadableColour.OfText(item, ink.Dark) >= ReadableColour.Text, $"item {Hex(colour)} {state}, dark {dark}: {Hex(item)}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S24342_a_colour_text_reads_on_is_drawn_exactly_and_one_it_does_not_keeps_its_hue()
    {
        Assert.Equal((new RgbColor(0x33, 0x66, 0x99), true), Ground(new RgbColor(0x33, 0x66, 0x99), dark: true));

        // [S-24885] The whole way from black to white is drawn as picked but for the few greys on which neither black nor white text reads.
        var moved = Modes.Sum(dark => Enumerable.Range(0, 256).Count(i => Ground(new RgbColor((byte)i, (byte)i, (byte)i), dark).Fill != new RgbColor((byte)i, (byte)i, (byte)i)));
        Assert.InRange(moved, 0, 40);
    }

    private static (RgbColor Fill, bool Dark) Ground(RgbColor fill, bool dark) => ReadableColour.Ground(fill, byte.MaxValue, fill, dark);

    /// <summary>[S-24885] The fault this ends: a card picked black was drawn almost white in light mode, for one black text had to read on every card.</summary>
    [Theory]
    [InlineData("#000000", false, true)]
    [InlineData("#000000", true, true)]
    [InlineData("#FFFFFF", true, false)]
    [InlineData("#FFFFFF", false, false)]
    [InlineData("#FFD080", true, false)]
    public void S24885_a_picked_card_is_drawn_as_picked_and_its_text_follows_it(string colour, bool dark, bool ink)
    {
        var card = DesignLook.Card(FillChoice.Default().With(dark, colour, 1), dark, frosted: false);
        Assert.Equal((colour, ink), (Hex(card.Colour!.Value), card.Dark));
        Assert.True(ReadableColour.OfText(card.Colour.Value, ink) >= ReadableColour.Text);
    }

    [Fact]
    public void S24885_an_item_on_a_card_stands_on_the_cards_ink_not_the_modes()
    {
        var plain = DesignLook.Card(FillChoice.Default(), dark: false, frosted: false);
        Assert.False(plain.Dark);
        Assert.True(BackgroundImage.InkDark(plain with { Dark = true }, plain with { Kind = FillKind.Transparent }, shows: 0.2, dark: false));
        Assert.False(BackgroundImage.InkDark(plain with { Dark = true }, new CardFill(FillKind.Transparent, null, 0), shows: 1, dark: false));
    }

    [Fact]
    public void S24343_a_text_colour_of_ones_own_reads_on_the_items_ground_in_both_modes()
    {
        foreach (var text in Anything().Where((_, i) => i % 7 == 0))
        {
            foreach (var ground in Anything().Where((_, i) => i % 5 == 0))
            {
                foreach (var dark in Modes)
                {
                    var design = new DesignState { ItemTextColours = ColourPair.None.With(dark, Hex(text)), ItemBackground = FillChoice.Default().With(dark, Hex(ground), 1) };
                    Assert.True(HexColor.TryParse(ItemLook.TextColour(design, null, dark), out var r, out var g, out var b));

                    // The person's fill stays exactly theirs: their text is what moves.
                    var fill = ItemLook.Ink(ItemRole.Row, ItemState.Rest, design.ItemBackground, dark, ownText: true).Colour!.Value;
                    Assert.Equal(Hex(ground), Hex(fill));
                    Assert.True(ReadableColour.Contrast(new RgbColor(r, g, b), fill) >= ReadableColour.Text, $"{Hex(text)} on {Hex(ground)}");
                }
            }
        }
    }

    [Fact]
    public void S24343_text_over_the_bare_wallpaper_is_as_picked()
    {
        var design = new DesignState { ItemTextColours = ColourPair.Of("#123456"), Background = FillChoice.Transparent(), ItemBackground = FillChoice.Transparent() };
        Assert.Equal("#123456", ItemLook.TextColour(design, null, dark: true));
    }

    [Fact]
    public void S24344_any_accent_stands_out_from_the_card_in_both_modes()
    {
        foreach (var accent in Anything())
        {
            foreach (var dark in Modes)
            {
                var design = new DesignState { AccentColours = ColourPair.None.With(dark: true, Hex(accent)) };
                var drawn = DesignLook.Accent(design, dark)!.Value;
                Assert.True(ReadableColour.Contrast(DesignLook.AccentFill(drawn, dark), DesignLook.NeutralCard(dark)) >= ReadableColour.Shape, $"{Hex(accent)}, dark {dark}");
            }
        }

        Assert.Null(DesignLook.Accent(new DesignState(), dark: true));
    }

    [Theory]
    [MemberData(nameof(EveryStyleInBothModes))]
    public void S24345_a_style_leaves_the_mode_to_the_person(DesignPresetId id, bool dark)
    {
        var mode = dark ? AppTheme.Dark : AppTheme.Light;
        var design = new DesignState { Theme = mode };
        DesignPresets.Apply(design, id);
        Assert.Equal((mode, id), (design.Theme, DesignPresets.Match(design)));

        // With nothing set it follows Windows, and going back does not make the look a custom one.
        design.Theme = AppTheme.System;
        Assert.Equal(id, DesignPresets.Match(design));
    }

    [Fact]
    public void S24340_the_pair_is_stored_and_a_flag_may_name_both_sides()
    {
        var design = new DesignState();
        Assert.Empty(DesignText.Apply(design, "background=#FAF6EE/#322b24@80%,accent=#A84B24/#E89B6C,itemText=#FFFFFF,borderColor="));
        var back = JsonSerializer.Deserialize(JsonSerializer.Serialize(design, StateJson.DesignState), StateJson.DesignState)!;

        Assert.Equal((new ColourPair("#FAF6EE", "#322B24"), 0.8), (back.Background.Colours, back.Background.Opacity));
        Assert.Equal(new ColourPair("#A84B24", "#E89B6C"), back.AccentColours);
        Assert.Equal(ColourPair.Of("#FFFFFF"), back.ItemTextColours);
        Assert.Equal(ColourPair.None, back.BorderColours);
        Assert.Equal(["accent=#A84B24/red", "accent=#1/#2/#3"], DesignText.Apply(design, "accent=#A84B24/red,accent=#1/#2/#3"));
    }

    [Fact]
    public void S24340_a_side_that_is_no_colour_is_dropped_loudly_and_the_other_kept()
    {
        var (held, repair) = ColourPair.Repaired(new ColourPair("mauve", "#322b24"), "border colour");
        Assert.Equal(new ColourPair(string.Empty, "#322B24"), held);
        Assert.Contains("mauve", repair, StringComparison.Ordinal);
        Assert.Equal((ColourPair.None, null), ColourPair.Repaired(null, "border colour"));
    }

    [Fact]
    public void S24350_the_neutral_card_at_an_opacity_of_its_own_follows_the_mode_and_takes_the_accent()
    {
        var half = FillChoice.Of(DesignLook.NeutralCards, 0.5);
        Assert.Equal(new CardFill(FillKind.Default, DesignLook.DarkCard, 0.5) { Dark = true }, DesignLook.Card(half, dark: true, frosted: true));
        Assert.Equal(new CardFill(FillKind.Default, DesignLook.LightCard, 0.5), DesignLook.Card(half, dark: false, frosted: true));
    }

    private static string Hex(RgbColor c) => HexColor.From(c.R, c.G, c.B);
}
