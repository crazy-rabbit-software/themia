using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;
using Themia.Sdk.Bases;

namespace Themia.Core.Tests;

/// <summary>
/// The pure half of the appearance engine (WP1, [S-820]..[S-833]): accent shades, the card's fill
/// and border rules, font resolution, the scaled type ramp and the design presets.
/// </summary>
public sealed class DesignEngineTests
{
    private static double Lightness(RgbColor c) => ColorFormats.ToHsl(c).L;

    [Fact]
    public void S820_shades_walk_lightness_in_order_and_keep_the_accent()
    {
        var accent = new RgbColor(0x00, 0x78, 0xD4);
        var shades = DesignLook.Shades(accent).ToArray();

        Assert.Equal(accent, shades[3]);

        for (var i = 1; i < shades.Length; i++)
        {
            Assert.True(Lightness(shades[i]) > Lightness(shades[i - 1]), $"shade {i} is not lighter than {i - 1}");
        }
    }

    [Fact]
    public void S820_shades_keep_the_hue()
    {
        var accent = new RgbColor(0x3D, 0xDC, 0x84);
        var hue = ColorFormats.ToHsl(accent).H;

        foreach (var shade in DesignLook.Shades(accent).ToArray())
        {
            Assert.InRange(ColorFormats.ToHsl(shade).H, hue - 3, hue + 3);
        }
    }

    [Fact]
    public void S820_shades_of_black_and_white_stay_in_range()
    {
        var white = DesignLook.Shades(new RgbColor(255, 255, 255));
        Assert.Equal(new RgbColor(255, 255, 255), white.Light3);
        Assert.True(Lightness(white.Dark3) < 0.5);

        var black = DesignLook.Shades(new RgbColor(0, 0, 0));
        Assert.Equal(new RgbColor(0, 0, 0), black.Dark3);
        Assert.True(Lightness(black.Light3) > 0.5);
    }

    [Theory]
    [InlineData("AccentFillColorDefaultBrush", true, 5)]
    [InlineData("AccentFillColorDefaultBrush", false, 2)]
    [InlineData("AccentTextFillColorPrimaryBrush", true, 6)]
    [InlineData("AccentTextFillColorPrimaryBrush", false, 1)]
    [InlineData("AccentTextFillColorSecondaryBrush", false, 0)]
    [InlineData("SystemControlHighlightAccentBrush", false, 3)]
    public void S820_accent_brushes_map_to_their_theme_shade(string key, bool dark, int shade)
        => Assert.Equal(shade, DesignLook.AccentShade(key, dark));

    [Fact]
    public void S20954_a_second_series_is_opaque_and_stands_out_from_the_card_and_from_the_first()
    {
        // Windows' own blue, then accents of every hue.
        RgbColor[] windows = [new(0x00, 0x1A, 0x68), new(0x00, 0x3E, 0x92), new(0x00, 0x67, 0xC0), new(0x00, 0x78, 0xD4), new(0x00, 0x91, 0xF8), new(0x4C, 0xC2, 0xFF), new(0x99, 0xEB, 0xFF)];
        RgbColor[][] others = [.. new RgbColor[] { new(0xE8, 0x11, 0x23), new(0x10, 0x7C, 0x10), new(0x87, 0x64, 0xB8), new(0xF7, 0x63, 0x0C), new(0xE3, 0x00, 0x8C) }.Select(a => DesignLook.Shades(a).ToArray())];
        foreach (var dark in new[] { true, false })
        {
            var card = LiquidGlass.Luminance(dark ? DesignLook.DarkCard : DesignLook.LightCard);
            double Of(RgbColor[] shades, string key) => LiquidGlass.Luminance(shades[DesignLook.AccentShade(key, dark)!.Value]);
            foreach (var (shades, onCard, apart) in new[] { (windows, 3.0, 1.6) }.Concat(others.Select(o => (o, 2.5, 1.4))))
            {
                var (first, second) = (Of(shades, "AccentFillColorDefaultBrush"), Of(shades, "ThemiaAccentSecondBrush"));
                Assert.True(LiquidGlass.Contrast(card, second) >= onCard, $"{shades[3]} dark {dark}: {LiquidGlass.Contrast(card, second):0.00} on the card");
                Assert.True(LiquidGlass.Contrast(first, second) >= apart, $"{shades[3]} dark {dark}: {LiquidGlass.Contrast(first, second):0.00} from the first");
            }
        }
    }

    [Fact]
    public void S820_every_listed_accent_brush_has_a_shade_and_others_have_none()
    {
        foreach (var key in DesignLook.AccentBrushKeys)
        {
            Assert.NotNull(DesignLook.AccentShade(key, true));
            Assert.NotNull(DesignLook.AccentShade(key, false));
        }

        Assert.Null(DesignLook.AccentShade("TextFillColorPrimaryBrush", true));
    }

    [Theory]
    [InlineData(1.0, 255)]
    [InlineData(0.0, 0)]
    [InlineData(0.5, 128)]
    [InlineData(2.0, 255)]
    [InlineData(-1.0, 0)]
    [InlineData(double.NaN, 255)]
    public void S822_alpha_clamps_and_treats_garbage_as_opaque(double opacity, byte expected)
        => Assert.Equal(expected, FillChoice.Alpha(opacity));

    /// <summary>The card fill the default design paints in dark theme over the blurred wallpaper.</summary>
    private static readonly CardFill Fluent = DesignLook.Card(new FillChoice(), dark: true, frosted: true);

    /// <summary>A fill choice's card in dark theme, frosted (the theme and ground do not touch a colour or transparent).</summary>
    private static CardFill Card(FillChoice fill) => DesignLook.Card(fill, dark: true, frosted: true);

    [Fact]
    public void S2100_default_is_themias_neutral_translucent_card_transparent_is_nothing()
    {
        Assert.Equal(new CardFill(FillKind.Default, new RgbColor(0x1C, 0x1C, 0x1C), 0.72) { Dark = true }, Fluent);
        Assert.True(Fluent.Painted);

        var none = Card(FillChoice.Transparent());
        Assert.Equal(new CardFill(FillKind.Transparent, null, 0) { Dark = true }, none);
        Assert.False(none.Painted);
    }

    [Theory]
    [InlineData(true, true, 0x1C, 0.72)]
    [InlineData(false, true, 0xF9, 1)]
    [InlineData(true, false, 0x1C, 0.88)]
    [InlineData(false, false, 0xF9, 1)]
    public void S2100_S2111_the_default_card_per_theme_and_ground(bool dark, bool frosted, byte grey, double opacity)
    {
        var fill = DesignLook.Card(new FillChoice(), dark, frosted);

        Assert.Equal(FillKind.Default, fill.Kind);
        Assert.Equal(new RgbColor(grey, grey, grey), fill.Colour);
        Assert.Equal(opacity, fill.Opacity, 3);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void S2100_a_colour_or_transparent_ignores_the_ground(bool dark, bool frosted)
    {
        Assert.Equal(DesignLook.Card(FillChoice.Of("#1B2030", 0.5), dark, !frosted), DesignLook.Card(FillChoice.Of("#1B2030", 0.5), dark, frosted));
        Assert.Equal(new CardFill(FillKind.Transparent, null, 0) { Dark = dark }, DesignLook.Card(FillChoice.Transparent(), dark, frosted));
    }

    [Fact]
    public void S24843_liquid_glass_is_seen_through_in_light_where_the_default_card_is_solid()
    {
        var light = DesignLook.Card(new FillChoice(), dark: false, frosted: true);
        Assert.False(DesignLook.Frosts(light, blurOn: true, picture: true, ownImage: false));
        Assert.True(DesignLook.Frosts(light, blurOn: true, picture: true, ownImage: false, glass: true));

        // A colour of the user's own is no glass, nor is a card that is not there.
        Assert.False(DesignLook.SeenThrough(Card(FillChoice.Of("#123456", 1)), glass: true));
        Assert.False(DesignLook.SeenThrough(Card(FillChoice.Transparent()), glass: true));
    }

    // ---- [S-2110] what a card frosts ---------------------------------------------------------------

    [Fact]
    public void S2110_a_translucent_card_frosts_when_blur_is_on_and_the_display_has_a_picture()
    {
        Assert.True(DesignLook.Frosts(Fluent, blurOn: true, picture: true, ownImage: false));
        Assert.True(DesignLook.Frosts(Card(FillChoice.Of("#123456", 0.4)), true, true, false));

        Assert.False(DesignLook.Frosts(Fluent, blurOn: false, picture: true, ownImage: false));
        Assert.False(DesignLook.Frosts(Fluent, blurOn: true, picture: false, ownImage: false));
        Assert.False(DesignLook.Frosts(Fluent, blurOn: true, picture: true, ownImage: true));
    }

    [Fact]
    public void S2110_an_opaque_or_bare_card_never_frosts()
    {
        Assert.False(DesignLook.Frosts(Card(FillChoice.Of("#123456", 1)), true, true, false));
        Assert.False(DesignLook.Frosts(Card(FillChoice.Of("#123456", 0)), true, true, false));
        Assert.False(DesignLook.Frosts(Card(FillChoice.Transparent()), true, true, false));
    }

    [Theory]
    [InlineData(1.0, 1.0)]
    [InlineData(0.5, 0.5)]
    [InlineData(0.0, 0.0)]
    [InlineData(1.7, 1.0)]
    [InlineData(double.NaN, 1.0)]
    public void S6563_a_colour_is_exactly_that_colour_at_its_opacity(double opacity, double expected)
    {
        var fill = Card(new FillChoice { Kind = FillKind.Colour, Colours = ColourPair.Of("#1b2030"), Opacity = opacity });

        Assert.Equal(FillKind.Colour, fill.Kind);
        Assert.Equal(new RgbColor(0x1B, 0x20, 0x30), fill.Colour);
        Assert.Equal(expected, fill.Opacity, 3);
        Assert.Equal(expected > 0, fill.Painted);
    }

    [Fact]
    public void S6563_a_colour_choice_without_a_colour_paints_the_default()
        => Assert.Equal(Fluent, Card(new FillChoice { Kind = FillKind.Colour, Colours = ColourPair.Of("teal"), Opacity = 0.3 }));

    [Fact]
    public void S824_border_styles()
    {
        var solid = DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 2, 0.5);
        Assert.True(solid.Visible);
        Assert.Equal(2, solid.Thickness);
        Assert.Empty(solid.Dashes);
        Assert.Equal(0.5, solid.Opacity);

        var dashed = DesignLook.Border(Fluent, WidgetBorderStyle.Dashed, 1, 1);
        Assert.Equal([3.0, 2.0], dashed.Dashes);
        Assert.False(dashed.RoundCaps);

        var dotted = DesignLook.Border(Fluent, WidgetBorderStyle.Dotted, 3, 1);
        Assert.Equal([0.0, 2.0], dotted.Dashes);
        Assert.True(dotted.RoundCaps);
    }

    [Theory]
    [InlineData(true, 5)]
    [InlineData(false, 3)]
    public void S820_attention_fill_is_the_accent_in_both_themes(bool dark, int shade)
    {
        // WinUI: SystemFillColorAttentionBrush = SystemAccentColorLight2 (dark), SystemAccentColor (light).
        Assert.Equal(shade, DesignLook.AccentShade("SystemFillColorAttentionBrush", dark));
        Assert.Contains("SystemFillColorAttentionBrush", DesignLook.AccentBrushKeys);
    }

    [Theory]
    // CardBackgroundFillColorDefault over SolidBackgroundFillColorBase (WinUI 1.8 theme resources).
    [InlineData(0x0D, 0xFF, 0x20, 0x2B)] // dark:  #0DFFFFFF over #202020 = #2B2B2B
    [InlineData(0xB3, 0xFF, 0xF3, 0xFB)] // light: #B3FFFFFF over #F3F3F3 = #FBFBFB
    // CardStrokeColorDefault over the same base: the card's 1px edge.
    [InlineData(0x19, 0x00, 0x20, 0x1D)] // dark:  #19000000 over #202020 = #1D1D1D
    [InlineData(0x0F, 0x00, 0xF3, 0xE5)] // light: #0F000000 over #F3F3F3 = #E5E5E5
    public void S836_a_fluent_overlay_composites_over_its_base(byte alpha, byte top, byte under, byte expected)
    {
        var result = DesignLook.Over(alpha, new RgbColor(top, top, top), new RgbColor(under, under, under));
        Assert.Equal(new RgbColor(expected, expected, expected), result);
    }

    [Fact]
    public void S2100_the_default_design_is_themias_own_look()
    {
        var design = new DesignState();

        // [S-6482] 8px corners (Windows' overlay radius, the menus' own), a 1px hairline at full
        // strength, the default (neutral, translucent) fill, blur behind widgets on, no header band,
        // the Windows accent.
        Assert.Equal(8, design.CornerRadiusPx);
        Assert.True(design.BlurBehind);
        Assert.Equal(WidgetBorderStyle.Solid, design.BorderStyle);
        Assert.Equal(1, design.BorderWidthPx);
        Assert.Equal(1, design.BorderOpacity);
        Assert.Equal(string.Empty, design.BorderColours.Dark);
        Assert.Equal(FillKind.Default, design.Background.Kind);
        Assert.Equal(FillKind.Default, design.ItemBackground.Kind);
        Assert.Equal(string.Empty, design.AccentColours.Dark);
        Assert.Equal(DesignLook.SystemFont, design.FontFamily);
        Assert.Equal(AppTheme.System, design.Theme);
    }

    // ---- [S-6481] the border's ink -----------------------------------------------------------------

    [Fact]
    public void S2102_the_default_border_is_themias_hairline_per_theme()
    {
        var design = new DesignState();
        var border = DesignLook.Border(Fluent, design.BorderStyle, design.BorderWidthPx, design.BorderOpacity);

        var dark = DesignLook.Ink(border, design.BorderColours, dark: true);
        Assert.Equal(new RgbColor(0xFF, 0xFF, 0xFF), dark.Colour);
        Assert.Equal(0.10, dark.Alpha, 3);
        Assert.Null(dark.ThemeKey);

        var light = DesignLook.Ink(border, design.BorderColours, dark: false);
        Assert.Equal(new RgbColor(0x00, 0x00, 0x00), light.Colour);
        Assert.Equal(0.08, light.Alpha, 3);
        Assert.Null(light.ThemeKey);
    }

    [Theory]
    [InlineData(WidgetBorderStyle.Solid, 2)]
    [InlineData(WidgetBorderStyle.Solid, 4)]
    [InlineData(WidgetBorderStyle.Solid, 8)]
    [InlineData(WidgetBorderStyle.Dashed, 1)]
    [InlineData(WidgetBorderStyle.Dotted, 1)]
    [InlineData(WidgetBorderStyle.Dashed, 4)]
    public void S6481_a_theme_border_heavier_than_the_hairline_takes_the_strong_stroke(WidgetBorderStyle style, double width)
    {
        // CardStrokeColorDefault is a 6-10% overlay meant for a 1px line on Mica: a thicker or broken
        // line drawn in it looked the same as none at all, so every width and style read alike.
        foreach (var dark in new[] { true, false })
        {
            var ink = DesignLook.Ink(DesignLook.Border(Fluent, style, width, 1), ColourPair.None, dark);

            Assert.Null(ink.Colour);
            Assert.Equal(DesignLook.StrongStrokeKey, ink.ThemeKey);
        }
    }

    [Theory]
    [InlineData("#FF0000", 0xFF, 0x00, 0x00)]
    [InlineData("#3ddc84", 0x3D, 0xDC, 0x84)]
    [InlineData(" #000000 ", 0x00, 0x00, 0x00)]
    public void S6481_a_colour_of_the_users_own_is_drawn_exactly(string hex, byte r, byte g, byte b)
    {
        foreach (var width in new[] { 1.0, 4.0 })
        {
            var ink = DesignLook.Ink(DesignLook.Border(Fluent, WidgetBorderStyle.Solid, width, 0.5), ColourPair.Of(hex), dark: true);
            Assert.Equal(new RgbColor(r, g, b), ink.Colour);
            Assert.Equal(1, ink.Alpha);
            Assert.Null(ink.ThemeKey);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12")]
    [InlineData(null)]
    public void S6481_no_or_a_bad_colour_is_the_themes(string? hex)
    {
        var ink = DesignLook.Ink(DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 1, 1), new ColourPair(hex, hex), dark: true);
        Assert.Equal(DesignLook.DarkHairline, ink);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.25)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void S6481_opacity_is_carried_once_and_never_changes_the_ink(double opacity)
    {
        // The opacity is the element's (BorderLook.Opacity) and the ink is opaque or the theme's own,
        // so the setting fades the line exactly once; it never swaps the hairline for the strong stroke.
        var border = DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 1, opacity);
        Assert.Equal(opacity, border.Opacity, 3);
        Assert.Equal(DesignLook.LightHairline, DesignLook.Ink(border, ColourPair.None, dark: false));
    }

    [Theory]
    [InlineData(WidgetBorderStyle.Solid, 4, 4.0, 0.0)]
    [InlineData(WidgetBorderStyle.Dashed, 4, 12.0, 8.0)]
    [InlineData(WidgetBorderStyle.Dotted, 2, 0.0, 4.0)]
    public void S6481_dashes_keep_their_proportions_at_every_width(WidgetBorderStyle style, double width, double onDips, double offDips)
    {
        var border = DesignLook.Border(Fluent, style, width, 1);
        Assert.Equal(width, border.Thickness);

        if (border.Dashes.Count == 0)
        {
            Assert.Equal(0.0, offDips);
            return;
        }

        // StrokeDashArray is in stroke widths: 3-on-2 at 4px is 12 DIPs on, 8 off.
        Assert.Equal(onDips, border.Dashes[0] * border.Thickness);
        Assert.Equal(offDips, border.Dashes[1] * border.Thickness);
    }

    [Fact]
    public void S824_no_border_for_none_zero_width_or_a_transparent_widget()
    {
        Assert.False(DesignLook.Border(Fluent, WidgetBorderStyle.None, 2, 1).Visible);
        Assert.False(DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 0, 1).Visible);
        Assert.False(DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 2, 0).Visible);
        Assert.False(DesignLook.Border(Card(FillChoice.Transparent()), WidgetBorderStyle.Solid, 2, 1).Visible);

        // [S-6563] A colour at 0 % is not transparent: its border stays.
        Assert.True(DesignLook.Border(Card(FillChoice.Of("#202020", 0)), WidgetBorderStyle.Solid, 2, 1).Visible);
        Assert.Equal(8, DesignLook.Border(Fluent, WidgetBorderStyle.Solid, 50, 1).Thickness);
    }

    [Theory]
    [InlineData(8, 8)]
    [InlineData(-4, 0)]
    [InlineData(99, 32)]
    [InlineData(double.PositiveInfinity, 8)]
    [InlineData(double.NaN, 8)]
    public void S825_corner_radius_clamps(double setting, double expected)
        => Assert.Equal(expected, DesignLook.CornerRadius(setting));

    [Theory]
    [InlineData("system", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("SERIF", "Georgia")]
    [InlineData("sans", "Arial")]
    [InlineData("mono", "Cascadia Mono, Consolas")]
    [InlineData("  Bahnschrift  ", "Bahnschrift")]
    [InlineData("Segoe UI Semibold", "Segoe UI Semibold")]
    [InlineData("ms-appx:///evil.ttf#Evil", null)]
    [InlineData("Arial, Wingdings", null)]
    public void S826_font_family_resolves_presets_and_refuses_what_is_not_a_name(string? value, string? expected)
        => Assert.Equal(expected, DesignLook.FontFamilyName(value));

    [Fact]
    public void S827_font_list_drops_vertical_faces_folds_duplicates_and_sorts()
    {
        var list = DesignLook.FontList(["Segoe UI", "@MS Gothic", "arial", "Arial", "", "Bad/Name", "Bahnschrift"]);
        Assert.Equal(["arial", "Bahnschrift", "Segoe UI"], list);
    }

    [Theory]
    [InlineData(0.1, 0.5)]
    [InlineData(5, 2.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(0, 1.0)]
    [InlineData(1.25, 1.25)]
    public void S821_text_scale_clamps(double setting, double expected)
        => Assert.Equal(expected, FamilyType.ClampTextScale(setting));

    [Fact]
    public void S831_a_fresh_design_is_the_default_preset()
        => Assert.Equal(DesignPresetId.Default, DesignPresets.Match(new DesignState()));

    [Fact]
    public void S832_applying_a_preset_sets_its_fields_and_nothing_else()
    {
        var design = new DesignState { FontScale = 1.25, IntroAnimation = IntroAnimation.Fade };

        DesignPresets.Apply(design, DesignPresetId.Harbor);

        Assert.Equal(DesignPresetId.Harbor, DesignPresets.Match(design));
        Assert.Equal("Bahnschrift", design.FontFamily);
        Assert.Equal("#4CC8DF", design.AccentColours.Dark);

        // [S-24345] The mode, and the user's own accessibility and motion choices, survive.
        Assert.Equal(AppTheme.System, design.Theme);
        Assert.Equal(1.25, design.FontScale);
        Assert.Equal(IntroAnimation.Fade, design.IntroAnimation);
    }

    [Fact]
    public void S833_match_ignores_unowned_fields_and_colour_case_but_not_owned_ones()
    {
        var design = new DesignState();
        DesignPresets.Apply(design, DesignPresetId.Paper);

        design.FontScale = 1.75;
        design.AccentColours = new(design.AccentColours.Light.ToLowerInvariant(), design.AccentColours.Dark.ToLowerInvariant());
        Assert.Equal(DesignPresetId.Paper, DesignPresets.Match(design));

        design.CornerRadiusPx += 1;
        Assert.Null(DesignPresets.Match(design));
    }

    [Fact]
    public void S6482_S2123_the_presets_have_8px_corners_and_liquid_glass_its_own_24()
    {
        Assert.All(DesignPresets.All.Where(p => p.Id != DesignPresetId.LiquidGlass), p => Assert.Equal(8, p.Values.CornerRadiusPx));
        Assert.Equal(24, DesignPresets.Get(DesignPresetId.LiquidGlass).Values.CornerRadiusPx);
    }

    [Theory]
    [InlineData(DesignPresetId.Default, true)]
    [InlineData(DesignPresetId.Graphite, false)]
    [InlineData(DesignPresetId.Daylight, false)]
    [InlineData(DesignPresetId.Midnight, false)]
    [InlineData(DesignPresetId.Contrast, false)]
    [InlineData(DesignPresetId.Acrylic, true)]
    [InlineData(DesignPresetId.Glacier, true)]
    [InlineData(DesignPresetId.LiquidGlass, true)]
    [InlineData(DesignPresetId.Paper, false)]
    [InlineData(DesignPresetId.Harbor, false)]
    [InlineData(DesignPresetId.Bloom, false)]
    [InlineData(DesignPresetId.Ember, false)]
    [InlineData(DesignPresetId.Blueprint, false)]
    [InlineData(DesignPresetId.Moss, false)]
    public void S2121_a_frosted_preset_is_translucent_and_an_opaque_one_does_not_blur(DesignPresetId id, bool blur)
    {
        var values = DesignPresets.Get(id).Values;

        Assert.Equal(blur, values.BlurBehind);

        // [S-24843] Themia's own card is solid in light: its blur is dark's.
        Assert.All([true, false], dark => Assert.Equal(blur && (dark || id != DesignPresetId.Default), DesignLook.SeenThrough(DesignLook.Card(values.Background, dark, frosted: blur), values.Material == CardMaterial.LiquidGlass)));
    }

    [Fact]
    public void S2122_the_styles_are_karpos_palettes_in_karpos_order_liquid_glass_among_the_see_through_ones()
    {
        Assert.Equal(
            [
                DesignPresetId.Default, DesignPresetId.Transparent, DesignPresetId.Graphite, DesignPresetId.Daylight, DesignPresetId.Midnight, DesignPresetId.Contrast,
                DesignPresetId.Acrylic, DesignPresetId.Glacier, DesignPresetId.LiquidGlass,
                DesignPresetId.Paper, DesignPresetId.Harbor, DesignPresetId.Bloom, DesignPresetId.Ember, DesignPresetId.Blueprint, DesignPresetId.Moss,
            ],
            DesignPresets.All.Select(p => p.Id));
        Assert.Equal(
            ["Themia", "Transparent", "Graphite", "Daylight", "Midnight", "Contrast", "Acrylic", "Glacier", "Liquid glass", "Paper", "Harbor", "Bloom", "Ember", "Blueprint", "Moss"],
            DesignPresets.All.Select(p => p.Label));
    }

    /// <summary>[S-17251] Transparent, beside Themia's card: no card, no item fills, no border; it reads as itself once applied.</summary>
    [Fact]
    public void S17251_the_transparent_style_draws_no_card_no_items_and_no_border()
    {
        var values = DesignPresets.Get(DesignPresetId.Transparent).Values;
        Assert.Equal(FillKind.Transparent, values.Background.Kind);
        Assert.Equal(FillKind.Transparent, values.Items!.Kind);
        Assert.Equal(WidgetBorderStyle.None, values.BorderStyle);
        Assert.False(DesignLook.Card(values.Background, dark: true, frosted: false).Painted);

        var design = new DesignState();
        DesignPresets.Apply(design, DesignPresetId.Transparent);
        Assert.Equal(DesignPresetId.Transparent, DesignPresets.Match(design));
    }

    /// <summary>[S-17250] Every card gives its top inset; a transparent one takes back the view's side inset, [S-20055] a face's top and foot too, a view with none keeps its box.</summary>
    [Fact]
    public void S17250_a_transparent_card_takes_back_the_views_side_inset()
    {
        var inset = Themia.Sdk.Kit.FamilySpace.Inset;
        Assert.Equal((0, inset, 0, 0), CardContent.Margins(ownsTopEdge: false, ContentInset.Rows, bare: false));
        Assert.Equal((0, 0, 0, 0), CardContent.Margins(ownsTopEdge: true, ContentInset.Face, bare: false));
        Assert.Equal((-inset, inset, -inset, 0), CardContent.Margins(ownsTopEdge: false, ContentInset.Rows, bare: true));
        Assert.Equal((0, 0, 0, 0), CardContent.Margins(ownsTopEdge: true, ContentInset.None, bare: true));

        // A face padded all round: whether the card or the view gives the top, its content starts on the card's top edge.
        Assert.Equal((-inset, 0, -inset, -inset), CardContent.Margins(ownsTopEdge: false, ContentInset.Face, bare: true));
        Assert.Equal((-inset, -inset, -inset, -inset), CardContent.Margins(ownsTopEdge: true, ContentInset.Face, bare: true));
    }

    /// <summary>
    /// [S-2122] [S-24340] Karpo's palettes' cards, light and dark (karpo-app, Karpo.Core/Looks.cs): its card's colours and
    /// accents, and whether it has an outline.
    /// </summary>
    [Theory]
    [InlineData(DesignPresetId.Graphite, "#FAFAFB", "#3456C8", "#27292D", "#8FA6FF", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Daylight, "#FFFFFF", "#0067C0", "#383A40", "#4CC2FF", WidgetBorderStyle.Solid)]
    [InlineData(DesignPresetId.Midnight, "#F6F5FA", "#5A40D0", "#121214", "#A99BFF", WidgetBorderStyle.Solid)]
    [InlineData(DesignPresetId.Contrast, "#FFFFFF", "#0037C8", "#000000", "#FFE500", WidgetBorderStyle.Solid)]
    [InlineData(DesignPresetId.Acrylic, "#FFFFFF", "#005FB8", "#2C2C2C", "#60CDFF", WidgetBorderStyle.Solid)]
    [InlineData(DesignPresetId.Glacier, "#F2F8FC", "#0A6B9C", "#16283A", "#7FD4FF", WidgetBorderStyle.Solid)]
    [InlineData(DesignPresetId.Paper, "#FAF6EE", "#A84B24", "#322B24", "#E89B6C", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Harbor, "#EBF2F7", "#06708A", "#13283F", "#4CC8DF", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Bloom, "#F7CFDE", "#B0204F", "#5C1E47", "#FF7AA8", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Ember, "#FBDCC8", "#B23F14", "#B23F14", "#FFE0B8", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Blueprint, "#EEF4FC", "#1D5FC2", "#13315C", "#7CC4FF", WidgetBorderStyle.None)]
    [InlineData(DesignPresetId.Moss, "#F2F6EE", "#3B7A35", "#1E2E25", "#8FD18A", WidgetBorderStyle.None)]
    public void S2122_S24340_each_style_is_its_karpo_palettes_cards(DesignPresetId id, string light, string lightAccent, string dark, string darkAccent, WidgetBorderStyle border)
    {
        var values = DesignPresets.Get(id).Values;

        Assert.Equal((new ColourPair(light, dark), new ColourPair(lightAccent, darkAccent)), (values.Background.Colours, values.Accent));
        Assert.Equal((border, CardMaterial.Solid), (values.BorderStyle, values.Material));
        Assert.Equal(FillKind.Default, (values.Items ?? new FillChoice()).Kind);
    }

    [Fact]
    public void S2123_liquid_glass_is_frosted_borderless_round_24_of_its_own_material()
    {
        var glass = DesignPresets.Get(DesignPresetId.LiquidGlass).Values;

        Assert.Equal((CardMaterial.LiquidGlass, true, WidgetBorderStyle.None, 24d), (glass.Material, glass.BlurBehind, glass.BorderStyle, glass.CornerRadiusPx));
        Assert.Equal(FillKind.Default, glass.Background.Kind);
        Assert.All(DesignPresets.All.Where(p => p.Id != DesignPresetId.LiquidGlass), p => Assert.Equal(CardMaterial.Solid, p.Values.Material));
    }

    // ---- [S-6483] confirm before a preset replaces a custom look ------------------------------------

    [Fact]
    public void S6483_a_design_that_is_a_preset_loses_nothing_to_another()
    {
        var design = new DesignState();
        Assert.False(DesignPresets.ReplacesCustomLook(design, DesignPresetId.Midnight));

        DesignPresets.Apply(design, DesignPresetId.LiquidGlass);
        Assert.False(DesignPresets.ReplacesCustomLook(design, DesignPresetId.Paper));
        Assert.False(DesignPresets.ReplacesCustomLook(design, DesignPresetId.Default));
    }

    [Theory]
    [InlineData(nameof(DesignState.BorderColours))]
    [InlineData(nameof(DesignState.BorderWidthPx))]
    [InlineData(nameof(DesignState.CornerRadiusPx))]
    [InlineData(nameof(DesignState.Background))]
    [InlineData(nameof(DesignState.ItemBackground))]
    [InlineData(nameof(DesignState.BlurBehind))]
    [InlineData(nameof(DesignState.Material))]
    [InlineData(nameof(DesignState.Tokens))]
    public void S6483_a_customised_design_is_replaced_by_any_preset(string field)
    {
        var design = new DesignState();
        DesignPresets.Apply(design, DesignPresetId.Midnight);
        switch (field)
        {
            case nameof(DesignState.BorderColours): design.BorderColours = ColourPair.Of("#FF0000"); break;
            case nameof(DesignState.BorderWidthPx): design.BorderWidthPx = 3; break;
            case nameof(DesignState.CornerRadiusPx): design.CornerRadiusPx = 20; break;
            case nameof(DesignState.Background): design.Background = FillChoice.Of("#0B0B0F", 0.5); break;
            case nameof(DesignState.ItemBackground): design.ItemBackground = FillChoice.Transparent(); break;
            case nameof(DesignState.BlurBehind): design.BlurBehind = !design.BlurBehind; break;
            case nameof(DesignState.Material): design.Material = CardMaterial.LiquidGlass; break;
            case nameof(DesignState.Tokens): design.Tokens.FrostSaturation = 1.3; break;
        }

        foreach (var preset in DesignPresets.All)
        {
            Assert.True(DesignPresets.ReplacesCustomLook(design, preset.Id), $"{field} → {preset.Id}");
        }
    }

    [Fact]
    public void S6483_unowned_fields_are_not_a_custom_look()
    {
        // Text size and motion are the user's own and no preset touches them.
        var design = new DesignState { FontScale = 1.5, IntroAnimation = IntroAnimation.Fade };
        Assert.False(DesignPresets.ReplacesCustomLook(design, DesignPresetId.Moss));
    }

    [Fact]
    public void S830_every_preset_is_distinct_and_matches_itself()
    {
        foreach (var preset in DesignPresets.All)
        {
            var design = new DesignState();
            DesignPresets.Apply(design, preset.Id);
            Assert.Equal(preset.Id, DesignPresets.Match(design));
        }

        Assert.Equal(DesignPresets.All.Count, DesignPresets.All.Select(p => p.Values).Distinct().Count());
    }

    /// <summary>[S-24590] Windows writes selected words in white: what marks them is dark enough for that, whatever accent was picked.</summary>
    [Theory]
    [InlineData(0x00, 0x78, 0xD4, true)]
    [InlineData(0xFF, 0xE6, 0x00, false)]
    [InlineData(0x4C, 0xC9, 0xE0, false)]
    [InlineData(0xFF, 0xFF, 0xFF, false)]
    [InlineData(0xAA, 0x47, 0x22, true)]
    public void S24590_selected_text_is_read_on_what_marks_it(byte r, byte g, byte b, bool accentItself)
    {
        var shades = DesignLook.Shades(new RgbColor(r, g, b)).ToArray();
        var marks = shades[DesignLook.SelectedTextShade(shades)];

        Assert.Equal(accentItself, marks == new RgbColor(r, g, b));
        Assert.True(ReadableColour.Contrast(marks, new RgbColor(0xFF, 0xFF, 0xFF)) >= 3, $"{marks}");
    }
}
