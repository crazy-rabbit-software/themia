using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3526] [S-24351] Appearance ›: the look of every widget. A style, then the few things most people change (the mode, the
/// accent, how solid the cards are, their corners, the text size), then More, a page of its own, for the rest. What a style brings
/// beyond these is the style's and no setting. Snap is General's ([S-3516]) and a scale a display's or a widget's ([S-3590]): neither
/// is here. Every line writes through one <see cref="ISettingsMenuHost.Mutate"/>, and the appearance engine applies it live. [S-20350]
/// A line nothing reads now is not there, or greyed saying why (<see cref="AppearanceReach"/>).
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-3526] The Appearance line and its submenu.</summary>
    public static SettingsSubmenu Appearance(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        const string at = Keys.Appearance;
        var reach = new AppearanceReach(host.State, InDark(host));
        return new SettingsSubmenu(at, Str.Settings_Section_Appearance.Text(), Glyphs.Palette,
        [
            Style(host, at + "/style"),
            new SettingsHeading(at + "/yours", Str.SettingsPages_Appearance_Yours.Text()),
            Mode(host, at + "/mode"),
            Accent(host, at + "/accent"),
            CardStrength(host, reach, at + "/cards"),
            Corners(host, at + "/corners"),
            // [S-24841] The font, on the page itself (owner, 2026-12-31).
            new SettingsFont(at + "/font", Str.Settings_Font_FamilyLabel.Text(), Glyphs.Font, host.State.Design.FontFamily,
                v => host.Mutate(s => s.Design.FontFamily = v)) { Value = FontName(host.State.Design.FontFamily) },
            new SettingsSlider(at + "/textSize", Str.Shell_Appearance_TextSize.Text(), Glyphs.TextSize, host.State.Design.FontScale, DesignNumbers.FontScale.Min, DesignNumbers.FontScale.Max, DesignNumbers.FontScale.Step, Percent,
                v => host.Mutate(s => s.Design.FontScale = v)) { Said = true },
            More(host, reach, Keys.MoreLook),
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

    /// <summary>
    /// [S-24341] <paramref name="hex"/> picked for the mode in sight; empty (Default) clears both sides. Over a style's own pair
    /// (<paramref name="ofStyle"/>) the other mode follows the pick: that side was the style's, not the user's.
    /// </summary>
    private static ColourPair Picked(ISettingsMenuHost host, ColourPair was, string hex, Func<DesignPresetValues, ColourPair?> ofStyle)
        => hex.Length == 0 ? ColourPair.None : (DesignPresets.All.Any(p => was.SameAs(ofStyle(p.Values) ?? ColourPair.None)) ? ColourPair.None : was).With(InDark(host), hex);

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

    // ---- Style ----

    /// <summary>
    /// [S-834] [S-3527] [S-24352] Style: the presets in the order their tiles stand, and Custom (greyed, holding) while the design
    /// matches none. A pick writes the preset's fields in one change; over a look the user made it asks
    /// first ([S-6483]), and Cancel changes nothing.
    /// </summary>
    private static SettingsChoice Style(ISettingsMenuHost host, string key)
    {
        var match = DesignPresets.Match(host.State.Design);
        var options = new List<SettingsRadio>();
        foreach (var id in StyleTiles.Order)
        {
            options.Add(new SettingsRadio(key + "/" + id, DesignPresets.Get(id).Label, match == id, () => PickPreset(host, id)));
        }

        if (match is null)
        {
            options.Add(new SettingsRadio(key + "/custom", Str.Settings_Style_Preset_Custom.Text(), true, () => { }) { Disabled = true });
        }

        return new SettingsChoice(key, Str.Settings_Nav_Style.Text(), Glyphs.Palette, options)
        {
            Look = ChoiceLook.Styles,
            Caption = (match is null ? Str.SettingsPages_Appearance_StyleChanged : Str.SettingsPages_Appearance_StyleSides).Text(),
        };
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

    // ---- Make it yours ----

    /// <summary>[S-24351] The mode: as Windows, light or dark; no style sets it ([S-24345]).</summary>
    private static SettingsChoice Mode(ISettingsMenuHost host, string key)
    {
        var choice = Choice(host, key, Str.SettingsPages_Appearance_Mode.Text(), Glyphs.Theme,
            [(AppTheme.System, Str.SettingsPages_Appearance_FollowWindows.Text()), (AppTheme.Light, Str.Settings_Theme_Light.Text()), (AppTheme.Dark, Str.Settings_Theme_Dark.Text())],
            host.State.Design.Theme, (s, v) => s.Design.Theme = v);
        return choice with
        {
            Look = ChoiceLook.Buttons,
            Options = [choice.Options[0], choice.Options[1] with { Glyph = Glyphs.Sun }, choice.Options[2] with { Glyph = Glyphs.Moon }],
        };
    }

    /// <summary>[S-24351] The accent: Windows' own and six more as dots, with the one that holds where it is none of them; any other in the picker.</summary>
    private static SettingsColour Accent(ISettingsMenuHost host, string key)
    {
        var current = host.State.Design.AccentColours.Shared(InDark(host));
        return new SettingsColour(key, Str.SettingsPages_Appearance_Accent.Text(), current,
            v => host.Mutate(s => s.Design.AccentColours = Picked(host, s.Design.AccentColours, v, p => p.Accent)), Str.Common_Windows.Text(), ColorPresets.Windows)
        {
            Use = ColourUse.Accent,
            DefaultIsWindowsAccent = true,
        };
    }

    /// <summary>[S-24350] [S-24354] How solid the cards are: from none at all to nothing seen through them; glass from clear to clouded.</summary>
    private static SettingsLine CardStrength(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        var text = Str.SettingsPages_Appearance_Cards.Text();
        var clear = Str.SettingsPages_Appearance_Clear.Text();
        return reach.Glass && design.Background.Kind != FillKind.Transparent
            ? Read(new SettingsSlider(key, text, Glyphs.Layers, CardSolidity.OfGlass(design.Tokens), 0, 1, 0.05, Percent,
                v => host.Mutate(s => CardSolidity.SetGlass(s.Design.Tokens ??= new LookTokens(), v)))
            {
                Ends = new SliderEnds(clear, Str.SettingsPages_Appearance_Clouded.Text()),
            }, reach.ThemeFill)
            : new SettingsSlider(key, text, Glyphs.Layers, CardSolidity.Of(design, InDark(host)), 0, 1, CardSolidity.Step, Percent,
                v => host.Mutate(s => CardSolidity.Set(s.Design, v, InDark(host))))
            {
                Ends = new SliderEnds(clear, Str.SettingsPages_Appearance_Solid.Text()),
            };
    }

    /// <summary>[S-24351] The corners: square, Windows' and as round as glass, each its picture; a radius between them holds at the nearest.</summary>
    private static SettingsChoice Corners(ISettingsMenuHost host, string key)
    {
        (string Id, Str Text, double Radius)[] corners =
        [
            ("square", Str.SettingsPages_Appearance_Square, 0),
            ("rounded", Str.SettingsPages_Appearance_Rounded, DesignState.DefaultCornerRadiusPx),
            ("round", Str.SettingsPages_Appearance_Round, LiquidGlass.Light.RadiusPx),
        ];
        var current = host.State.Design.CornerRadiusPx;
        var held = corners.MinBy(o => Math.Abs(o.Radius - current)).Id;
        return new SettingsChoice(key, Str.SettingsPages_Appearance_Corners.Text(), Glyphs.Surface, [.. corners.Select(o => new SettingsRadio(key + "/" + o.Id, o.Text.Text(), o.Id == held, () =>
        {
            if (o.Id != held)
            {
                host.Mutate(s => s.Design.CornerRadiusPx = o.Radius);
            }
        }) { Corner = o.Radius })])
        {
            Look = ChoiceLook.Buttons,
        };
    }

    // ---- More ----

    /// <summary>[S-24355] More: the text, the cards, the lists and the motion, a page of its own.</summary>
    private static SettingsSubmenu More(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var motion = Motion(host);
        return new SettingsSubmenu(key, Str.SettingsPages_Appearance_More.Text(), Glyphs.More,
        [
            new SettingsHeading(key + "/ofText", Str.SettingsPages_Appearance_TabText.Text()),
            .. TextLines(host, key),
            new SettingsHeading(key + "/ofCards", Str.SettingsPages_Appearance_Cards.Text()),
            .. CardLines(host, reach, key),
            new SettingsHeading(key + "/ofLists", Str.SettingsPages_Appearance_Lists.Text()),
            .. ListLines(host, reach, key),
            new SettingsHeading(key + "/ofIcons", Str.IconTint_Section.Text()),
            .. IconLines(host, key),
            new SettingsHeading(key + "/ofUnused", Str.FadeUnused_Section.Text()),
            .. UnusedLines(host, key),
            new SettingsHeading(motion.Key, motion.Text),
            .. motion.Lines,
        ])
        {
            Page = true,
            Caption = Str.SettingsPages_Appearance_MoreAbout.Text(),
        };
    }

    /// <summary>[S-2135] [S-2136] The weight of titles, numbers and the rest, figures of one width.</summary>
    private static IEnumerable<SettingsLine> TextLines(ISettingsMenuHost host, string key)
    {
        var design = host.State.Design;
        return
        [
            TokenChoice(host, key + "/headerWeight", Str.SettingsPages_Look_HeaderWeight, Glyphs.Bold, Weights, t => t.HeaderWeight, (t, v) => t.HeaderWeight = v),
            TokenChoice(host, key + "/readoutWeight", Str.SettingsPages_Look_ReadoutWeight, Glyphs.Bold, Weights, t => t.ReadoutWeight, (t, v) => t.ReadoutWeight = v),
            TokenChoice(host, key + "/bodyWeight", Str.SettingsPages_Look_BodyWeight, Glyphs.Bold, Weights, t => t.BodyWeight, (t, v) => t.BodyWeight = v),
            new SettingsToggle(key + "/tabularNumerals", Str.SettingsPages_Look_Tabular.Text(), Glyphs.Count, (design.Tokens ?? new LookTokens()).TabularNumerals,
                v => host.Mutate(s => (s.Design.Tokens ??= new LookTokens()).TabularNumerals = v)),
        ];
    }

    /// <summary>
    /// [S-3830] [S-24355] The cards: their colour, what they are made of, the blur behind them, the accent in them, how their content is
    /// coloured, and the border with its width, colour and strength while it has one ([S-20350]: glass draws its rim in the border's place).
    /// </summary>
    private static IEnumerable<SettingsLine> CardLines(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        List<SettingsLine> lines =
        [
            new SettingsColour(key + "/colour", Str.SettingsPages_Appearance_CardColour.Text(), CardSolidity.Colour(design, InDark(host)),
                v => host.Mutate(s => CardSolidity.SetColour(s.Design, Picked(host, CardSolidity.Colours(s.Design), v, p => p.Background.Colours), InDark(host))), Str.Shell_Appearance_ThemeColour.Text(), ColorPresets.Surfaces) { Use = ColourUse.Card },
            Read(Choice(host, key + "/material", Str.SettingsPages_Appearance_Material.Text(), Glyphs.Surface,
                [(CardMaterial.Solid, Str.SettingsPages_Appearance_Plain.Text()), (CardMaterial.LiquidGlass, Str.Settings_Style_Preset_Name_LiquidGlass.Text())],
                design.Material, (s, v) => s.Design.Material = v), reach.OfCards),
        ];

        // [S-2110] [S-20066] The wallpaper, blurred, under every translucent card: not there while there is no card.
        if (reach.Cards)
        {
            lines.Add(Read(new SettingsToggle(key + "/blur", Str.Shell_Appearance_BlurBehind.Text(), Glyphs.Photo, design.BlurBehind,
                v => host.Mutate(s => s.Design.BlurBehind = v)), reach.Blur));
        }

        lines.Add(Read(TokenSlider(host, key, "accentTint", Str.SettingsPages_Look_AccentTint, Glyphs.Theme, Percent), reach.ThemeFill));
        lines.Add(TokenChoice(host, key + "/rendering", Str.SettingsPages_Look_Rendering, Glyphs.Palette,
            [(RenderingMode.FullColour, Str.SettingsPages_Look_FullColour), (RenderingMode.Tinted, Str.SettingsPages_Look_Tinted), (RenderingMode.Monochrome, Str.SettingsPages_Look_Monochrome)],
            t => t.Rendering, (t, v) => t.Rendering = v));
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
                    v => host.Mutate(s => s.Design.BorderColours = Picked(host, s.Design.BorderColours, v, p => p.Border)), Str.Shell_Appearance_ThemeColour.Text(), ColorPresets.Surfaces) { Use = ColourUse.Border }, reach.BorderInk));
                lines.Add(Read(new SettingsSlider(key + "/borderOpacity", Str.SettingsPages_Appearance_BorderStrength.Text(), Glyphs.Opacity, design.BorderOpacity, DesignNumbers.BorderOpacity.Min, DesignNumbers.BorderOpacity.Max, DesignNumbers.BorderOpacity.Step, Percent,
                    v => host.Mutate(s => s.Design.BorderOpacity = v)), reach.BorderInk));
            }
        }

        return lines;
    }

    /// <summary>
    /// [S-6516] [S-6545] [S-2138] [S-2139] The lists: what the rows, tiles and chips in every card are filled with and the text on them, the
    /// lines between rows, the fills' kind and, while they are see-through, how strong the empty part of a bar is.
    /// </summary>
    private static IEnumerable<SettingsLine> ListLines(ISettingsMenuHost host, AppearanceReach reach, string key)
    {
        var design = host.State.Design;
        List<SettingsLine> lines =
        [
            new SettingsFill(key + "/items", Str.Shell_Items_Background.Text(), design.ItemBackground,
                v => host.Mutate(s => s.Design.ItemBackground = v), Str.Shell_Appearance_ThemeColour.Text()) { Use = ColourUse.Item },
            new SettingsColour(key + "/itemText", Str.Shell_Items_Text.Text(), design.ItemTextColours.In(InDark(host)),
                v => host.Mutate(s => s.Design.ItemTextColours = Picked(host, s.Design.ItemTextColours, v, p => p.ItemText)), Str.Shell_Appearance_ThemeColour.Text(), ColorPresets.Surfaces) { Use = ColourUse.ItemText },
            Read(TokenChoice(host, key + "/rowDividers", Str.SettingsPages_Look_RowDividers, Glyphs.ListLayout,
                [(RowDivider.None, Str.Settings_Style_None), (RowDivider.Hairline, Str.SettingsPages_Look_DividerHairline), (RowDivider.Inset, Str.SettingsPages_Look_DividerInset)],
                t => t.RowDividers, (t, v) => t.RowDividers = v), reach.RowLines),
            TokenChoice(host, key + "/innerSurface", Str.SettingsPages_Look_InnerSurface, Glyphs.Surface,
                [(InnerSurface.Theme, Str.Common_Windows), (InnerSurface.Vibrant, Str.SettingsPages_Look_SurfaceVibrant)],
                t => t.InnerSurface, (t, v) => t.InnerSurface = v),
        ];
        if (design.Tokens is { InnerSurface: InnerSurface.Vibrant })
        {
            lines.Add(TokenSlider(host, key, "trackOpacity", Str.SettingsPages_Look_Track, Glyphs.Gauge, Percent));
        }

        return lines;
    }

    /// <summary>[S-25015] The file icons: the one tone they are all drawn in, none by default, and while there is one how strong it is.</summary>
    private static IEnumerable<SettingsLine> IconLines(ISettingsMenuHost host, string key)
    {
        var tint = host.State.Design.IconTint;
        var on = tint.Kind == FillKind.Colour;
        yield return new SettingsColour(key + "/iconTint", Str.IconTint_Label.Text(), on ? tint.Colours.Shared(InDark(host)) : string.Empty,
            v => host.Mutate(s => s.Design.IconTint = v.Length == 0 ? new FillChoice() : FillChoice.Of(v, s.Design.IconTint.Kind == FillKind.Colour ? s.Design.IconTint.Opacity : 1)),
            Str.Settings_Style_None.Text(), ColorPresets.Windows)
        {
            Use = ColourUse.IconTint,
        };
        if (on)
        {
            yield return new SettingsSlider(key + "/iconTintStrength", Str.IconTint_Strength.Text(), Glyphs.Opacity, tint.Opacity, IconTint.StrengthMin, 1, IconTint.StrengthStep, Percent,
                v => host.Mutate(s => s.Design.IconTint.Opacity = v));
        }
    }

    /// <summary>[S-25022] What widgets do while nobody uses them: nothing by default, or fade, after how long and to how much.</summary>
    private static IEnumerable<SettingsLine> UnusedLines(ISettingsMenuHost host, string key)
    {
        var design = host.State.Design;
        yield return new SettingsToggle(key + "/fade", Str.FadeUnused_Label.Text(), Glyphs.Hidden, design.FadeUnused, on => host.Mutate(s => s.Design.FadeUnused = on));
        if (design.FadeUnused)
        {
            var (after, strength) = (DesignNumbers.FadeAfter, DesignNumbers.FadeStrength);
            yield return new SettingsSlider(key + "/fadeAfter", Str.FadeUnused_After.Text(), Glyphs.Timer, design.FadeAfterSeconds, after.Min, after.Max, after.Step,
                static s => Seconds(s * 1000), v => host.Mutate(s => s.Design.FadeAfterSeconds = v));
            yield return new SettingsSlider(key + "/fadeStrength", Str.FadeUnused_Strength.Text(), Glyphs.Opacity, design.FadeStrength, strength.Min, strength.Max, strength.Step,
                Percent, v => host.Mutate(s => s.Design.FadeStrength = v));
        }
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
