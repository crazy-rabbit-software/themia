using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3526] Appearance ›: the look of every widget, in the page's groups ([S-20351]): Style (the presets, [S-834]), Theme and
/// colours (the blur and its frost with them), Item background, Widget cards (their material, border and corners), Text and
/// size, Surfaces; Motion is a section of its own. Snap is General's ([S-3516]) and a scale a display's or a widget's
/// ([S-3590]): neither is here. Every line writes the very field the page wrote, through one
/// <see cref="ISettingsMenuHost.Mutate"/>, and the appearance engine applies it live. [S-20350] A line nothing reads now is not
/// there, or greyed saying why (<see cref="AppearanceReach"/>).
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3526] The Appearance line and its submenu.</summary>
    public static SettingsSubmenu Appearance(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        const string at = Keys.Appearance;
        var reach = new AppearanceReach(host.State);
        return new SettingsSubmenu(at, Str.Settings_Section_Appearance.Text(), Glyphs.Palette,
        [
            Style(host, at + "/style"),
            ThemeAndColours(host, reach, at + "/theme"),
            Items(host, at + "/items"),
            Cards(host, reach, at + "/cards"),
            TextAndSize(host, reach, at + "/text"),
            Surfaces(host, reach, at + "/surfaces"),
        ]);
    }

    /// <summary>[S-20350] <paramref name="line"/>, greyed where <paramref name="why"/> says nothing reads it now.</summary>
    private static SettingsLine Read(SettingsLine line, string? why) => AppearanceReach.Greyed(line, why);

    /// <summary>[S-24341] Whether the mode in sight is dark: the person's, or Windows'.</summary>
    private static bool InDark(ISettingsMenuHost host) => host.State.Design.Theme switch
    {
        AppTheme.Light => false,
        AppTheme.Dark => true,
        _ => host.WindowsDark,
    };

    /// <summary>[S-24341] <paramref name="hex"/> picked for the mode in sight; empty (Default) clears both sides.</summary>
    private static ColourPair Picked(ISettingsMenuHost host, ColourPair was, string hex) => hex.Length == 0 ? ColourPair.None : was.With(InDark(host), hex);

    // ---- [S-2141] the look tokens ----

    /// <summary>[S-2141] A number token's slider: its range and step are the token's (<see cref="LookTokens.Numbers"/>), one write each.</summary>
    private static SettingsSlider TokenSlider(ISettingsMenuHost host, string key, string token, Str text, string glyph, Func<double, string> format)
    {
        var number = LookTokens.Number(token) ?? throw new ArgumentOutOfRangeException(nameof(token), token, "not a look token");
        var tokens = host.State.Design.Tokens ?? new LookTokens();
        return new SettingsSlider(key + "/" + token, text.Text(), glyph, number.Clamp(number.Get(tokens)), number.Min, number.Max, number.Step, format,
            v => host.Mutate(s => number.Set(s.Design.Tokens ??= new LookTokens(), number.Clamp(v))));
    }

    /// <summary>[S-2141] An enum token's choice, one write each.</summary>
    private static SettingsChoice TokenChoice<T>(ISettingsMenuHost host, string key, Str text, string glyph, IReadOnlyList<(T Value, Str Text)> options, Func<LookTokens, T> get, Action<LookTokens, T> set)
        where T : struct, Enum
        => Choice(host, key, text.Text(), glyph, [.. options.Select(o => (o.Value, o.Text.Text()))], get(host.State.Design.Tokens ?? new LookTokens()),
            (s, v) => set(s.Design.Tokens ??= new LookTokens(), v));

    /// <summary>The weights a type token may take, lightest first.</summary>
    private static IReadOnlyList<(TypeWeight, Str)> Weights { get; } =
    [
        (TypeWeight.Light, Str.SettingsPages_Look_WeightLight), (TypeWeight.Semilight, Str.SettingsPages_Look_WeightSemilight),
        (TypeWeight.Regular, Str.SettingsPages_Look_WeightRegular), (TypeWeight.Medium, Str.SettingsPages_Look_WeightMedium),
        (TypeWeight.Semibold, Str.SettingsPages_Look_WeightSemibold), (TypeWeight.Bold, Str.SettingsPages_Look_WeightBold),
    ];

    /// <summary>
    /// [S-2141] Glass, there while the Material is: the tint per theme (how clear, how clouded), the glow, the lens
    /// and [S-20352] the line between cards that meet as one piece of glass.
    /// </summary>
    private static SettingsSubmenu Glass(ISettingsMenuHost host, AppearanceReach reach, string key)
        => new(key, Str.SettingsPages_Look_Glass.Text(), Glyphs.Surface,
        [
            Read(TokenSlider(host, key, "glassTintLightMin", Str.SettingsPages_Look_GlassTintLightMin, Glyphs.Sun, Percent), reach.Tint(dark: false, clearest: true)),
            Read(TokenSlider(host, key, "glassTintLightMax", Str.SettingsPages_Look_GlassTintLightMax, Glyphs.Cloudy, Percent), reach.Tint(dark: false, clearest: false)),
            Read(TokenSlider(host, key, "glassTintDarkMin", Str.SettingsPages_Look_GlassTintDarkMin, Glyphs.Moon, Percent), reach.Tint(dark: true, clearest: true)),
            Read(TokenSlider(host, key, "glassTintDarkMax", Str.SettingsPages_Look_GlassTintDarkMax, Glyphs.Fog, Percent), reach.Tint(dark: true, clearest: false)),
            TokenSlider(host, key, "glowStrength", Str.SettingsPages_Look_Glow, Glyphs.ColorFilters, Percent),
            TokenSlider(host, key, "lensStrength", Str.SettingsPages_Look_Lens, Glyphs.Search, Percent),
            TokenSlider(host, key, "dividerOpacity", Str.SettingsPages_Look_DividerOpacity, Glyphs.SplitSideBySide, Percent),
        ]);

    /// <summary>[S-2141] Edge and lift, beside it: the glass's rim (its width and light) and its lift (how far, how low, how dark).</summary>
    private static SettingsSubmenu EdgeAndLift(ISettingsMenuHost host, AppearanceReach reach, string key)
        => new(key, Str.SettingsPages_Look_EdgeAndLift.Text(), Glyphs.FullScreen,
        [
            TokenSlider(host, key, "rimWidth", Str.SettingsPages_Look_RimWidth, Glyphs.Fit, v => Unit(v, "px")),
            Read(TokenSlider(host, key, "rimStrength", Str.SettingsPages_Look_RimStrength, Glyphs.Opacity, Percent), reach.Rim),
            Read(TokenSlider(host, key, "shadowRadius", Str.SettingsPages_Look_ShadowRadius, Glyphs.FullScreen, v => Unit(v, "px")), reach.Lift(shape: true)),
            Read(TokenSlider(host, key, "shadowOffset", Str.SettingsPages_Look_ShadowOffset, Glyphs.MoveDown, v => Unit(v, "px")), reach.Lift(shape: true)),
            Read(TokenSlider(host, key, "shadowStrength", Str.SettingsPages_Look_ShadowStrength, Glyphs.Droplet, Percent), reach.Lift(shape: false)),
        ]);

    /// <summary>
    /// [S-2141] Surfaces: the items' fills (Windows' or vibrant), [S-20350] a vibrant fill's opacity at rest, lit, selected and
    /// as a track while they are vibrant, and the list rows' dividers.
    /// </summary>
    private static SettingsSubmenu Surfaces(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        List<SettingsLine> lines =
        [
            TokenChoice(host, key + "/innerSurface", Str.SettingsPages_Look_InnerSurface, Glyphs.Surface,
                [(InnerSurface.Theme, Str.Common_Windows), (InnerSurface.Vibrant, Str.SettingsPages_Look_SurfaceVibrant)],
                t => t.InnerSurface, (t, v) => t.InnerSurface = v),
        ];
        if (host.State.Design.Tokens is { InnerSurface: InnerSurface.Vibrant })
        {
            lines.Add(Read(TokenSlider(host, key, "innerFill", Str.SettingsPages_Look_InnerFill, Glyphs.Droplet, Percent), reach.ItemFill));
            lines.Add(Read(TokenSlider(host, key, "innerHover", Str.SettingsPages_Look_InnerHover, Glyphs.Mouse, Percent), reach.ItemLit));
            lines.Add(Read(TokenSlider(host, key, "innerSelected", Str.SettingsPages_Look_InnerSelected, Glyphs.CheckCircle, Percent), reach.ItemLit));
            lines.Add(TokenSlider(host, key, "trackOpacity", Str.SettingsPages_Look_Track, Glyphs.Gauge, Percent));
        }

        lines.Add(Read(TokenChoice(host, key + "/rowDividers", Str.SettingsPages_Look_RowDividers, Glyphs.ListLayout,
            [(RowDivider.None, Str.Settings_Style_None), (RowDivider.Hairline, Str.SettingsPages_Look_DividerHairline), (RowDivider.Inset, Str.SettingsPages_Look_DividerInset)],
            t => t.RowDividers, (t, v) => t.RowDividers = v), reach.RowLines));
        return new SettingsSubmenu(key, Str.SettingsPages_Look_Surfaces.Text(), Glyphs.Surface, lines);
    }

    /// <summary>
    /// [S-834] [S-3527] Style: the presets, and Custom (greyed, the dot on it) while the design matches
    /// none. A pick writes the preset's fields in one change; over a look the user made it asks
    /// first ([S-6483]), and Cancel changes nothing.
    /// </summary>
    private static SettingsChoice Style(ISettingsMenuHost host, string key)
    {
        var design = host.State.Design;
        var match = DesignPresets.Match(design);
        var options = new List<SettingsRadio>();
        foreach (var preset in DesignPresets.All)
        {
            var id = preset.Id;
            options.Add(new SettingsRadio(key + "/" + id, preset.Label, match == id, () => PickPreset(host, id)));
        }

        if (match is null)
        {
            options.Add(new SettingsRadio(key + "/custom", Str.Settings_Style_Preset_Custom.Text(), true, () => { }) { Disabled = true });
        }

        return new SettingsChoice(key, Str.Settings_Nav_Style.Text(), Glyphs.Palette, options);
    }

    /// <summary>
    /// [S-6483] Apply a preset; asked first where it would overwrite a look of the user's own ([S-3727]).
    /// </summary>
    private static void PickPreset(ISettingsMenuHost host, DesignPresetId id)
    {
        var design = host.State.Design;
        if (DesignPresets.Match(design) == id)
        {
            return;
        }

        void Apply() => host.Mutate(s => DesignPresets.Apply(s.Design, id));

        if (DesignPresets.ReplacesCustomLook(design, id))
        {
            host.Confirm(new SettingsConfirm(
                Str.Shell_Appearance_ReplaceLook_Title.Text(),
                Str.Shell_Appearance_ReplaceLook_Action.Text(),
                Apply,
                Str.Shell_Appearance_ReplaceLook_Body.Format(("preset", DesignPresets.Get(id).Label))));
            return;
        }

        Apply();
    }

    /// <summary>
    /// [S-3830] Theme and colours: the theme, how the content is coloured, the accent, the widget background, and blur behind
    /// widgets ([S-2110]) with the frost it makes ([S-2131]).
    /// </summary>
    private static SettingsSubmenu ThemeAndColours(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        List<SettingsLine> lines =
        [
            Choice(host, key + "/theme", Str.Settings_Theme_Label.Text(), Glyphs.Theme,
                [(AppTheme.System, FollowWindows((host.WindowsDark ? Str.Settings_Theme_Dark : Str.Settings_Theme_Light).Text())), (AppTheme.Light, Str.Settings_Theme_Light.Text()), (AppTheme.Dark, Str.Settings_Theme_Dark.Text())],
                design.Theme, (s, v) => s.Design.Theme = v),
            TokenChoice(host, key + "/rendering", Str.SettingsPages_Look_Rendering, Glyphs.Palette,
                [(RenderingMode.FullColour, Str.SettingsPages_Look_FullColour), (RenderingMode.Tinted, Str.SettingsPages_Look_Tinted), (RenderingMode.Monochrome, Str.SettingsPages_Look_Monochrome)],
                t => t.Rendering, (t, v) => t.Rendering = v),
            new SettingsColour(key + "/accent", Str.Shell_Appearance_Accent.Text(), design.AccentColours.Shared(InDark(host)),
                v => host.Mutate(s => s.Design.AccentColours = Picked(host, s.Design.AccentColours, v)), Str.Common_Windows.Text(), ColorPresets.Windows) { DefaultIsWindowsAccent = true },

            // [S-6568] The widget background: the Windows card, none, or a colour at an opacity. Its
            // group says whose: "Background" here, as on the page's group, so the words fit the menu.
            new SettingsFill(key + "/background", Str.Settings_Style_BgLabel.Text(), design.Background,
                v => host.Mutate(s => s.Design.Background = v), Str.Shell_Appearance_ThemeColour.Text()),
        ];

        // [S-2110] The wallpaper, blurred, under every translucent card: the background's own glass. [S-20066] Not there while
        // the Background over it leaves no card to frost; [S-20350] greyed, not gone, where that hangs on its opacity's slider.
        if (reach.Cards)
        {
            lines.Add(Read(new SettingsToggle(key + "/blur", Str.Shell_Appearance_BlurBehind.Text(), Glyphs.Photo, design.BlurBehind,
                v => host.Mutate(s => s.Design.BlurBehind = v)), reach.Blur));
            if (design.BlurBehind)
            {
                lines.Add(Read(TokenSlider(host, key, "frostBlur", Str.SettingsPages_Look_FrostBlur, Glyphs.Photo, v => Unit(v, "px")), reach.Frost));
                lines.Add(Read(TokenSlider(host, key, "frostSaturation", Str.SettingsPages_Look_FrostSaturation, Glyphs.Palette, Percent), reach.Frost));
                lines.Add(Read(TokenSlider(host, key, "frostBrightness", Str.SettingsPages_Look_FrostBrightness, Glyphs.Brightness, Percent), reach.Frost));
            }
        }

        return new SettingsSubmenu(key, Str.Shell_Appearance_ThemeColours.Text(), Glyphs.Theme, lines);
    }

    /// <summary>[S-6516] [S-6545] Item background: what the rows, tiles and chips inside every card are filled with, and the text on them.</summary>
    private static SettingsSubmenu Items(ISettingsMenuHost host, string key)
    {
        var design = host.State.Design;
        return new SettingsSubmenu(key, Str.Shell_Items_Background.Text(), Glyphs.Surface,
        [
            new SettingsFill(key + "/background", Str.Settings_Style_BgLabel.Text(), design.ItemBackground,
                v => host.Mutate(s => s.Design.ItemBackground = v), Str.Shell_Appearance_ThemeColour.Text()),
            new SettingsColour(key + "/text", Str.Shell_Items_Text.Text(), design.ItemTextColours.In(InDark(host)),
                v => host.Mutate(s => s.Design.ItemTextColours = Picked(host, s.Design.ItemTextColours, v)), Str.Shell_Appearance_ThemeColour.Text(), ColorPresets.Surfaces),
        ]);
    }

    /// <summary>
    /// [S-3830] [S-2123] Cards: what they are made of; the accent in them and their grain; the corners; the border, its width,
    /// colour and opacity while it has one; while they are glass, the glass's own values, a section each ([S-20645]). [S-20350] Glass
    /// draws its rim in the border's place, so a glass card has no border to set.
    /// </summary>
    private static SettingsSubmenu Cards(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        List<SettingsLine> lines =
        [
            Read(Choice(host, key + "/material", Str.SettingsPages_Appearance_Material.Text(), Glyphs.Surface,
                [(CardMaterial.Solid, Str.SettingsPages_Appearance_Solid.Text()), (CardMaterial.LiquidGlass, Str.Settings_Style_Preset_Name_LiquidGlass.Text())],
                design.Material, (s, v) => s.Design.Material = v), reach.OfCards),
        ];
        lines.Add(Read(TokenSlider(host, key, "accentTint", Str.SettingsPages_Look_AccentTint, Glyphs.Theme, Percent), reach.ThemeFill));
        lines.Add(Read(TokenSlider(host, key, "grain", Str.SettingsPages_Look_Grain, Glyphs.Density, Percent), reach.Grain));
        lines.Add(new SettingsSlider(key + "/radius", Str.Settings_Style_CornerRadius_Label.Text(), Glyphs.Surface, design.CornerRadiusPx, DesignNumbers.CornerRadius.Min, DesignNumbers.CornerRadius.Max, DesignNumbers.CornerRadius.Step, v => Unit(v, "px"),
            v => host.Mutate(s => s.Design.CornerRadiusPx = v)));
        if (!reach.Glass)
        {
            lines.Add(Read(Choice(host, key + "/border", Str.Settings_Style_Border.Text(), Glyphs.Grid,
                [
                    (WidgetBorderStyle.None, Str.Settings_Style_None.Text()),
                    (WidgetBorderStyle.Solid, Str.Settings_Style_Solid.Text()),
                    (WidgetBorderStyle.Dashed, Str.Settings_Style_Dashed.Text()),
                    (WidgetBorderStyle.Dotted, Str.Settings_Style_Dotted.Text()),
                ],
                design.BorderStyle, (s, v) => s.Design.BorderStyle = v), reach.OfCards));
            if (design.BorderStyle != WidgetBorderStyle.None)
            {
                lines.Add(Read(new SettingsSlider(key + "/borderWidth", Str.Settings_Style_BorderWidth_Label.Text(), Glyphs.Fit, design.BorderWidthPx, DesignNumbers.BorderWidth.Min, DesignNumbers.BorderWidth.Max, DesignNumbers.BorderWidth.Step, v => Unit(v, "px"),
                    v => host.Mutate(s => s.Design.BorderWidthPx = v)), reach.OfCards));
                lines.Add(Read(new SettingsColour(key + "/borderColour", Str.Shell_Appearance_BorderColour.Text(), design.BorderColours.In(InDark(host)),
                    v => host.Mutate(s => s.Design.BorderColours = Picked(host, s.Design.BorderColours, v)), Str.Shell_Appearance_ThemeColour.Text(), ColorPresets.Surfaces), reach.BorderInk));
                lines.Add(Read(new SettingsSlider(key + "/borderOpacity", Str.Settings_Style_BorderOpacity_Label.Text(), Glyphs.Opacity, design.BorderOpacity, DesignNumbers.BorderOpacity.Min, DesignNumbers.BorderOpacity.Max, DesignNumbers.BorderOpacity.Step, Percent,
                    v => host.Mutate(s => s.Design.BorderOpacity = v)), reach.BorderInk));
            }
        }

        if (reach.Glass)
        {
            lines.Add(Read(Glass(host, reach, key + "/glass"), reach.OfCards));
            lines.Add(Read(EdgeAndLift(host, reach, key + "/edge"), reach.OfCards));
        }

        return new SettingsSubmenu(key, Str.Shell_Appearance_Cards.Text(), Glyphs.Grid, lines);
    }

    /// <summary>
    /// [S-3830] Text and size: the font ([S-3528]) and the text size, the user's accessibility choice; [S-2141] the type
    /// tokens (the vibrancy of the text levels, the weight per role, the tracking, tabular figures)
    /// and each level's own opacity in a section of its own, [S-20350] greyed while the text is not vibrant.
    /// </summary>
    private static SettingsSubmenu TextAndSize(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        var levels = key + "/levels";
        return new SettingsSubmenu(key, Str.Shell_Appearance_TextAndSize.Text(), Glyphs.Font,
        [
            new SettingsFont(key + "/font", Str.Settings_Font_FamilyLabel.Text(), Glyphs.Font, design.FontFamily,
                v => host.Mutate(s => s.Design.FontFamily = v)) { Value = FontName(design.FontFamily) },
            new SettingsSlider(key + "/size", Str.Shell_Appearance_TextSize.Text(), Glyphs.TextSize, design.FontScale, DesignNumbers.FontScale.Min, DesignNumbers.FontScale.Max, DesignNumbers.FontScale.Step, Percent,
                v => host.Mutate(s => s.Design.FontScale = v)),
            TokenSlider(host, key, "vibrancy", Str.SettingsPages_Look_Vibrancy, Glyphs.Opacity, Percent),
            TokenChoice(host, key + "/headerWeight", Str.SettingsPages_Look_HeaderWeight, Glyphs.Bold, Weights, t => t.HeaderWeight, (t, v) => t.HeaderWeight = v),
            TokenChoice(host, key + "/readoutWeight", Str.SettingsPages_Look_ReadoutWeight, Glyphs.Bold, Weights, t => t.ReadoutWeight, (t, v) => t.ReadoutWeight = v),
            TokenChoice(host, key + "/bodyWeight", Str.SettingsPages_Look_BodyWeight, Glyphs.Bold, Weights, t => t.BodyWeight, (t, v) => t.BodyWeight = v),
            TokenSlider(host, key, "trackingLarge", Str.SettingsPages_Look_TrackingLarge, Glyphs.Scale, v => Unit(v, "‰")),
            TokenSlider(host, key, "trackingSmall", Str.SettingsPages_Look_TrackingSmall, Glyphs.Fit, v => Unit(v, "‰")),
            new SettingsToggle(key + "/tabularNumerals", Str.SettingsPages_Look_Tabular.Text(), Glyphs.Count, (design.Tokens ?? new LookTokens()).TabularNumerals,
                v => host.Mutate(s => (s.Design.Tokens ??= new LookTokens()).TabularNumerals = v)),
            Read(new SettingsSubmenu(levels, Str.SettingsPages_Look_TextLevels.Text(), Glyphs.FontColour,
            [
                TokenSlider(host, levels, "labelPrimary", Str.SettingsPages_Look_LabelPrimary, Glyphs.FontColour, Percent),
                TokenSlider(host, levels, "labelSecondary", Str.SettingsPages_Look_LabelSecondary, Glyphs.AlignLeft, Percent),
                TokenSlider(host, levels, "labelTertiary", Str.SettingsPages_Look_LabelTertiary, Glyphs.Quote, Percent),
                TokenSlider(host, levels, "labelQuaternary", Str.SettingsPages_Look_LabelQuaternary, Glyphs.Strikethrough, Percent),
            ]), reach.TextLevels),
        ]);
    }

    /// <summary>[S-826] The four font presets, under their names in the UI's language, before the installed families.</summary>
    public static IReadOnlyList<FontOption> FontPresets() =>
    [
        new(DesignLook.SystemFont, Str.Common_Windows.Text()),
        new(DesignLook.SansFont, Str.Shell_Appearance_SansFont.Text()),
        new(DesignLook.SerifFont, Str.Settings_Font_Serif.Text()),
        new(DesignLook.MonoFont, Str.Settings_Font_Mono.Text()),
    ];

    /// <summary>[S-6441] The name of the font <paramref name="current"/> picks: a preset's name, a family's own, the system font's for none.</summary>
    public static string FontName(string? current)
    {
        var options = FontSearch.Options(FontPresets(), InstalledFonts.None, current);
        var chosen = FontSearch.Chosen(options, current);
        return options.First(o => o.Value == chosen).Label;
    }

    /// <summary>
    /// [S-3718] A choice of one over an enum: the dot on the value that holds, a pick of another writes
    /// it in one change, the one that holds changes nothing.
    /// </summary>
    private static SettingsChoice Choice<T>(ISettingsMenuHost host, string key, string text, string? glyph, IReadOnlyList<(T Value, string Text)> options, T current, Action<AppState, T> set)
        where T : struct, Enum
    {
        var radios = new List<SettingsRadio>(options.Count);
        foreach (var (value, label) in options)
        {
            var holds = EqualityComparer<T>.Default.Equals(value, current);
            radios.Add(new SettingsRadio(key + "/" + value, label, holds, () =>
            {
                if (!holds)
                {
                    host.Mutate(s => set(s, value));
                }
            }));
        }

        return new SettingsChoice(key, text, glyph, radios);
    }
}
