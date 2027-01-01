using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.UI.ViewManagement;
using Color = Windows.UI.Color;

namespace Themia.App.Shell;

/// <summary>
/// The appearance engine: the one place the app-wide half of <see cref="DesignState"/> is turned
/// into what XAML draws — the theme, the accent, the widget font and the text size. The per-card
/// half (fill, border, header fill, corner radius) is <see cref="WidgetCard.ApplyDesign"/>, reading
/// the answers worked out here and in <see cref="DesignLook"/>. [S-820]..[S-829]
/// <para>
/// <b>Everything changes in place.</b> A brush handed out by <see cref="Brush"/> is one shared
/// <see cref="SolidColorBrush"/> per resource key whose colour is rewritten when the theme or the
/// accent changes, and an accent override rewrites the colour of the framework's own accent
/// brushes, so every <c>{ThemeResource AccentFill…}</c> in a control template follows too. Nothing is
/// rebuilt, no card is re-created and no widget's tick restarts.
/// </para>
/// <para>
/// Why the brushes are ours: a brush looked up from code is the brush of the <i>application's</i>
/// theme, which is fixed when the app starts. Themia's own Light/Dark choice is an element theme,
/// so code-made text in a light card stayed white. The colour comes instead from the Fluent
/// <i>colour</i> resource of Themia's effective theme (see <see cref="Resolve"/>).
/// </para>
/// <para>
/// One rule this class keeps: it never reads a <b>brush</b> out of a theme dictionary other than the
/// application's own, except the accent brushes it immediately recolours. Reading one creates it, and
/// a brush created from code resolves its <c>{ThemeResource}</c> colour against the application's
/// theme — so the Light dictionary's text brush, once read, is white for good and every light
/// control template that uses it draws white text. Colour resources are plain values and are safe.
/// </para>
/// <para>UI thread only. All state is static because the resources it edits are app-wide.</para>
/// </summary>
internal static class DesignApplier
{
    private const string Scope = "design";

    /// <summary>The theme dictionary names WinUI uses: dark is "Default" (some sets also say "Dark").</summary>
    private static readonly string[] DarkThemes = ["Default", "Dark"];

    private static readonly string[] LightThemes = ["Light"];

    /// <summary>One brush per key, recoloured in place. See the class summary.</summary>
    private static readonly Dictionary<string, SolidColorBrush> Themed = new(StringComparer.Ordinal);

    /// <summary>[S-24885] The same keys in the other mode: what stands on a ground that goes against the app's mode is drawn in (<see cref="Widgets.InkScope"/>). Made as asked for.</summary>
    private static readonly Dictionary<string, SolidColorBrush> Twins = new(StringComparer.Ordinal);

    /// <summary>[S-24917] The brushes of the colours a card's widget was given of its own, each for the theme resource it stands in for (<see cref="Worn"/>).</summary>
    private static readonly Dictionary<(string Key, RgbColor Colour, double Opacity), SolidColorBrush> Own = [];

    /// <summary>Which key a brush of any of these sets is.</summary>
    private static readonly Dictionary<Brush, string> KeyOf = new(ReferenceEqualityComparer.Instance);

    /// <summary>[S-24885] How often a theme brush was handed out: something new may hold one.</summary>
    public static long HandedOut { get; private set; }

    /// <summary>Plain colour brushes for the user's own colours, shared by every card.</summary>
    private static readonly Dictionary<(string Hex, byte Alpha), SolidColorBrush> Plain = [];

    /// <summary>The <c>SystemAccentColor*</c> resource keys, in <see cref="AccentShades.ToArray"/> order.</summary>
    private static readonly string[] AccentKeys =
    [
        "SystemAccentColorDark3", "SystemAccentColorDark2", "SystemAccentColorDark1", "SystemAccentColor",
        "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
    ];

    /// <summary>Windows' shades when the framework's resources were first read: what "is the accent" means.</summary>
    private static Color[]? _systemShades;

    /// <summary>The shades now in force.</summary>
    private static Color[]? _shades;

    private static UISettings? _ui;
    private static bool _applied;
    private static bool _dark = true;
    private static string _accentKey = string.Empty;

    /// <summary>Themia's effective theme: the user's choice, or Windows' when they chose System.</summary>
    public static ElementTheme Theme => _dark ? ElementTheme.Dark : ElementTheme.Light;

    public static bool IsDark => _dark;

    /// <summary>The font widget content is drawn in, or null for the system's own.</summary>
    public static FontFamily? ContentFont { get; private set; }

    /// <summary>The design last applied (the app's own, live), for a debug view that shows it.</summary>
    public static DesignState? Current { get; private set; }

    /// <summary>[S-2130] The look tokens in force: what the widgets' own brushes of the tokened roles are made from.</summary>
    private static LookTokens _tokens = new();

    /// <summary>[S-2131] The frost every backdrop is made with now.</summary>
    public static FrostLook Frost { get; private set; } = LookRules.Frost(new LookTokens());

    /// <summary>[S-2131] The frost changed: the backdrops are made again with it.</summary>
    public static event Action? FrostChanged;

    /// <summary>[S-2133] The accent in force, as a colour: what a card mixes in and the tinted mode tones toward.</summary>
    public static RgbColor Accent => _shades is { } shades ? new RgbColor(shades[3].R, shades[3].G, shades[3].B) : new RgbColor(0x00, 0x78, 0xD4);

    /// <summary>[S-2130] The look tokens in force (a copy: read only).</summary>
    public static LookTokens Tokens => _tokens;

    private static UISettings Ui => _ui ??= new UISettings();

    /// <summary>
    /// Bring the app-wide appearance up to <paramref name="design"/>. Cheap when nothing it owns
    /// changed, which is most calls: it runs on every state change, ahead of the surfaces' relayout.
    /// </summary>
    public static void Apply(DesignState design)
    {
        ArgumentNullException.ThrowIfNull(design);
        Current = design;

        try
        {
            var dark = design.Theme switch
            {
                AppTheme.Light => false,
                AppTheme.Dark => true,
                _ => SystemIsDark(),
            };

            var shades = AccentFor(design, dark);
            var accentKey = string.Join(',', shades.Select(c => c.ToString()));

            var accentChanged = !_applied || accentKey != _accentKey;
            var themeChanged = !_applied || dark != _dark;
            var tokens = design.Tokens ?? new LookTokens();
            var tokensChanged = !_applied || !tokens.SameAs(_tokens);
            if (tokensChanged)
            {
                _tokens = tokens.Clone();
            }

            if (accentChanged)
            {
                ApplyAccent(shades);
                _accentKey = accentKey;
            }

            _dark = dark;
            _applied = true;

            if (accentChanged || themeChanged || tokensChanged)
            {
                RefreshThemed();
            }

            if (accentChanged || tokensChanged)
            {
                // [S-2133] The data colours as the rendering mode draws them.
                Family.Retone(Tone);
            }

            var fontName = DesignLook.FontFamilyName(design.FontFamily);
            if (!string.Equals(fontName, ContentFont?.Source, StringComparison.Ordinal))
            {
                ContentFont = fontName is null ? null : new FontFamily(fontName);
                Family.DesignFont = ContentFont;
            }

            // [S-2135]..[S-2139] The type with its font ([S-24821]) and the rows' dividers, restyled where they stand.
            if (FamilyLook.Set(_tokens.Type() with { Font = fontName }, _tokens.RowDividers))
            {
                Family.Restyle();
                Themia.Sdk.WinUI.Kit.RowRule.Restyle();
            }

            if (tokensChanged)
            {
                // [S-2131] The frost: the backdrops are made again only when it changed.
                var frost = LookRules.Frost(_tokens);
                if (frost != Frost)
                {
                    Frost = frost;
                    FrostChanged?.Invoke();
                }
            }

            // [S-24264] The user's animations switch, before anything that moves is asked for.
            Motion.SystemMotion.Want(design.Animations);

            // [S-6334] Smooth graphs: every graph on screen is drawn again where it changed ([S-23521]); off with the animations.
            FamilyMotion.Set(design.SmoothGraphs && design.Animations);

            // [S-6510] The app-wide item layer, for an item painted before it stands in a card.
            Widgets.ItemPalette.App.Apply(design.ItemBackground ?? new FillChoice(), ItemLook.TextColour(design, null, dark), dark, _tokens, new CardFill(FillKind.Default, DesignLook.NeutralCard(dark), 1) { Dark = dark });

            FamilyType.SetTextScale(design.FontScale);
        }
        catch (Exception ex)
        {
            // A design that cannot be applied leaves the last one on screen, which is still a
            // working desktop; it must never take the surface down.
            Log.Error(Scope, "applying the appearance failed; the previous look stays", ex);
        }
    }

    /// <summary>
    /// Re-run <paramref name="changed"/> on the UI thread when Windows' theme or accent changes, so
    /// "use system setting" and "Windows accent colour" follow Windows live. Once per process.
    /// </summary>
    public static void Watch(DispatcherQueue dispatcher, Action changed)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(changed);

        Ui.ColorValuesChanged += (_, _) =>
        {
            // Raised on a background thread; brushes belong to the UI thread.
            if (!dispatcher.TryEnqueue(() => changed()))
            {
                Log.Warn(Scope, "could not queue a Windows colour change; the look follows on the next change");
            }
        };
    }

    /// <summary>
    /// [S-822] The stock Fluent brush for <paramref name="key"/> in Themia's theme, as a brush that
    /// follows later theme and accent changes in place. A key that is not a plain colour (an acrylic,
    /// a gradient) is handed out as the framework has it.
    /// </summary>
    public static Brush Brush(string key, Color fallback)
    {
        HandedOut++;
        if (Themed.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (Resolve(key, _dark) is { } resolved)
        {
            var brush = new SolidColorBrush(resolved.Color) { Opacity = resolved.Opacity };
            Themed[key] = brush;
            KeyOf[brush] = key;
            return brush;
        }

        if (Application.Current.Resources.TryGetValue(key, out var other) && other is Brush plain)
        {
            return plain;
        }

        // A missing key is a typo or a renamed system resource, and the literal that replaces it is
        // a colour that will not follow the theme. Worth saying out loud rather than quietly wrong.
        Log.Warn(Scope, $"theme resource '{key}' missing; using a literal colour");
        return new SolidColorBrush(fallback);
    }

    /// <summary>
    /// A brush for one of the user's own <c>#RRGGBB</c> colours at an opacity, shared by every card
    /// that asks for the same pair. Null when the setting is empty or not a colour (the theme's).
    /// </summary>
    public static SolidColorBrush? UserBrush(string? hex, double opacity = 1)
    {
        if (!HexColor.TryParse(hex, out var r, out var g, out var b))
        {
            return null;
        }

        var alpha = FillChoice.Alpha(opacity);
        var key = (HexColor.From(r, g, b), alpha);

        if (!Plain.TryGetValue(key, out var brush))
        {
            brush = new SolidColorBrush(HexBrush.Colour(new RgbColor(r, g, b), alpha / 255.0));
            Plain[key] = brush;
        }

        return brush;
    }

    // -----------------------------------------------------------------------------------------
    // Theme
    // -----------------------------------------------------------------------------------------

    /// <summary>Windows' app mode: a dark background colour means dark mode. The documented test.</summary>
    public static bool SystemIsDark()
    {
        var background = Ui.GetColorValue(UIColorType.Background);
        return background.R + background.G + background.B < 3 * 128;
    }

    /// <summary>
    /// [S-24885] A theme brush as the mode <paramref name="dark"/> has it: the shared one in the app's own mode, else its twin. Null for a brush that is
    /// no theme's, and for one that is the same in both modes (what stands on the wallpaper, [S-21772]).
    /// </summary>
    public static Brush? Counterpart(Brush brush, bool dark)
    {
        ArgumentNullException.ThrowIfNull(brush);
        if (!KeyOf.TryGetValue(brush, out var key) || key.StartsWith(ColourRoles.OnWallpaperPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        if (dark == _dark)
        {
            return Themed[key];
        }

        if (!Twins.TryGetValue(key, out var twin))
        {
            if (Resolve(key, dark) is not { } resolved)
            {
                return null;
            }

            twin = new SolidColorBrush(resolved.Color) { Opacity = resolved.Opacity };
            Twins[key] = twin;
            KeyOf[twin] = key;
        }

        return twin;
    }

    /// <summary>
    /// [S-24917] A theme brush as a card with colours of its own has it: the user's where <paramref name="own"/> gives its resource one, else
    /// <see cref="Counterpart"/>'s. One of this method's own brushes is asked by the resource it stood in for, so a colour taken back is the theme's again.
    /// </summary>
    /// <param name="text">It draws words.</param>
    public static Brush? Worn(Brush brush, bool dark, CardColours? own, bool text)
    {
        ArgumentNullException.ThrowIfNull(brush);
        if (own is null || !KeyOf.TryGetValue(brush, out var key) || own.For(key, text) is not { } drawn)
        {
            return Counterpart(brush, dark);
        }

        if (!Own.TryGetValue((key, drawn.Colour, drawn.Opacity), out var worn))
        {
            worn = new SolidColorBrush(HexBrush.Colour(drawn.Colour)) { Opacity = drawn.Opacity };
            Own[(key, drawn.Colour, drawn.Opacity)] = worn;
            KeyOf[worn] = key;
        }

        return worn;
    }

    /// <summary>[S-24919] What a widget draws <paramref name="role"/> in without a colour of its own, as it is now.</summary>
    public static Color? RoleColour(ColourRole role) => Brush(ColourRoles.WidgetKey(role), default) is SolidColorBrush brush ? brush.Color : null;

    /// <summary>[S-2133] What the design's rendering mode makes of a data colour; null: nothing.</summary>
    public static Func<RgbColor, RgbColor>? Tone
    {
        get
        {
            var (mode, accent) = (_tokens.Rendering, Accent);
            return mode == RenderingMode.FullColour ? null : c => LookRules.Tone(c, mode, accent);
        }
    }

#if DEBUG
    /// <summary>[S-24920] For the colours check: the theme resource <paramref name="brush"/> stands for, if it is one of this engine's.</summary>
    public static string? ResourceOf(Brush brush) => KeyOf.GetValueOrDefault(brush);
#endif

    private static bool AppIsDark => Application.Current.RequestedTheme == ApplicationTheme.Dark;

    private static void RefreshThemed()
    {
        foreach (var (set, dark) in new[] { (Themed, _dark), (Twins, !_dark) })
        {
            foreach (var (key, brush) in set)
            {
                if (Resolve(key, dark) is { } source)
                {
                    brush.Color = source.Color;
                    brush.Opacity = source.Opacity;
                }
            }
        }
    }

    /// <summary>
    /// A plain-colour brush key's colour and opacity in one theme, or null when the key is not a
    /// plain colour. In order: an accent brush is its shade of the accent in force
    /// (<see cref="DesignLook.AccentShade"/>); a Fluent brush is its colour resource
    /// (<c>TextFillColorPrimaryBrush</c> → <c>TextFillColorPrimary</c>) in that theme; anything else
    /// is the application theme's brush, which is right when the themes agree (and logged when not).
    /// The opacity is always the application theme's brush's own — it does not vary by theme.
    /// </summary>
    private static (Color Color, double Opacity)? Resolve(string key, bool dark)
    {
        if (key.StartsWith(ColourRoles.FamilyPrefix, StringComparison.Ordinal))
        {
            return ResolveWidget(key[ColourRoles.FamilyPrefix.Length..], dark);
        }

        // [S-21772] What stands on the wallpaper's dark bed is the dark theme's in either theme.
        if (key.StartsWith(ColourRoles.OnWallpaperPrefix, StringComparison.Ordinal))
        {
            return Resolve(key[ColourRoles.OnWallpaperPrefix.Length..], dark: true);
        }

        var appBrush = Application.Current.Resources.TryGetValue(key, out var found) ? found as SolidColorBrush : null;
        Color color;

        if (DesignLook.AccentShade(key, dark) is int shade && _shades is { } shades)
        {
            color = shades[shade];
        }
        else if (key.EndsWith("Brush", StringComparison.Ordinal) && ThemeColor(key[..^5], dark) is Color value)
        {
            color = value;

            // A colour resource that is one of Windows' accent shades is the accent: the override
            // reaches it too.
            if (_systemShades is { } system && _shades is { } current && ShadeOf(value, system) is int accentShade)
            {
                color = HexBrush.Colour(new RgbColor(current[accentShade].R, current[accentShade].G, current[accentShade].B), value.A / 255.0);
            }
        }
        else if (appBrush is not null)
        {
            if (dark != AppIsDark)
            {
                Log.Debug(Scope, $"'{key}' has no colour resource; it shows the app theme's colour in the other theme");
            }

            color = appBrush.Color;
        }
        else
        {
            return null;
        }

        return (color, appBrush?.Opacity ?? 1);
    }

    /// <summary>
    /// [S-2133] [S-2134] [S-2138] A widget's own brush of a tokened role (<see cref="ColourRoles.WidgetKey"/>): the
    /// theme's brush of <paramref name="key"/>, as the look tokens draw it: a text level the theme's ink at the level's
    /// opacity (<see cref="LookRules.Label"/>) once the text is vibrant; a track the ink at the track's opacity on vibrant
    /// surfaces; the accent toned by the rendering mode. With the tokens a fresh set holds, exactly the theme's.
    /// </summary>
    private static (Color Color, double Opacity)? ResolveWidget(string key, bool dark)
    {
        if (Resolve(key, dark) is not { } theme)
        {
            return null;
        }

        var tokens = _tokens;
        var ink = LookRules.Ink(dark);
        ItemTextTier? tier = ColourRoles.Of(key) switch
        {
            ColourRole.TextPrimary => ItemTextTier.Primary,
            ColourRole.TextSecondary => ItemTextTier.Secondary,
            ColourRole.TextTertiary => ItemTextTier.Tertiary,
            ColourRole.TextDisabled => ItemTextTier.Disabled,
            _ => null,
        };

        if (tier is { } level && tokens.Vibrancy > 0)
        {
            return (HexBrush.Colour(ink, LookRules.Label(level, dark, tokens)), 1);
        }

        switch (ColourRoles.Of(key))
        {
            case ColourRole.Track when tokens.InnerSurface == InnerSurface.Vibrant:
                return (HexBrush.Colour(ink, LookRules.Inner(ItemRole.Track, ItemState.Rest, tokens)), 1);
            case ColourRole.Accent or ColourRole.AccentSecond when tokens.Rendering != RenderingMode.FullColour:
                var toned = LookRules.Tone(new RgbColor(theme.Color.R, theme.Color.G, theme.Color.B), tokens.Rendering, Accent);
                return (HexBrush.Colour(toned, theme.Color.A / 255.0), theme.Opacity);
            default:
                return theme;
        }
    }

    /// <summary>A <see cref="Color"/> resource in one theme, from the theme dictionaries anywhere in the app's resources.</summary>

    private static Color? ThemeColor(string key, bool dark)
    {
        foreach (var theme in dark ? DarkThemes : LightThemes)
        {
            if (FindInTheme(Application.Current.Resources, theme, key) is Color color)
            {
                return color;
            }
        }

        return null;
    }

    /// <summary>
    /// A value from a theme dictionary: Themia's own for its own keys (<see cref="OwnPrefix"/>), Fluent's for every other. Only
    /// ever called for colour keys and the accent brush keys — see the class summary.
    /// <para>
    /// [S-24779] Never one asked for the other's: a theme dictionary answers for a key it does not hold with the framework's value of
    /// the <i>application's</i> theme, Windows' app mode. Themia's own, asked first, so drew the edit bar and its pages on a
    /// light ground under the dark theme's white words wherever Windows' app mode was light.
    /// </para>
    /// </summary>
    private static object? FindInTheme(ResourceDictionary resources, string theme, string key)
    {
        if (key.StartsWith(OwnPrefix, StringComparison.Ordinal))
        {
            return In(resources, theme, key);
        }

        foreach (var merged in resources.MergedDictionaries)
        {
            if (merged is Microsoft.UI.Xaml.Controls.XamlControlsResources fluent)
            {
                return In(fluent, theme, key);
            }
        }

        return null;
    }

    /// <summary>What the names of Themia's own theme colours begin with (App.xaml).</summary>
    private const string OwnPrefix = "Themia";

    private static object? In(ResourceDictionary dictionary, string theme, string key)
        => dictionary.ThemeDictionaries.TryGetValue(theme, out var themed)
            && themed is ResourceDictionary themeDictionary
            && themeDictionary.TryGetValue(key, out var value)
                ? value
                : null;

    // -----------------------------------------------------------------------------------------
    // Accent
    // -----------------------------------------------------------------------------------------

    /// <summary>The seven shades: the user's override derived in Core, or Windows' own.</summary>
    private static Color[] AccentFor(DesignState design, bool dark)
    {
        if (DesignLook.Accent(design, dark) is { } accent)
        {
            return [.. DesignLook.Shades(accent).ToArray().Select(c => HexBrush.Colour(new RgbColor(c.R, c.G, c.B)))];
        }

        return SystemShades();
    }

    private static Color[] SystemShades() =>
    [
        Ui.GetColorValue(UIColorType.AccentDark3),
        Ui.GetColorValue(UIColorType.AccentDark2),
        Ui.GetColorValue(UIColorType.AccentDark1),
        Ui.GetColorValue(UIColorType.Accent),
        Ui.GetColorValue(UIColorType.AccentLight1),
        Ui.GetColorValue(UIColorType.AccentLight2),
        Ui.GetColorValue(UIColorType.AccentLight3),
    ];

    /// <summary>
    /// [S-820] Recolour the framework's accent brushes in both themes (alpha and opacity kept), and set
    /// the <c>SystemAccentColor*</c> resources for anything that looks them up later. Control
    /// templates reach the accent through these brushes (a toggle's "on" fill is an alias of
    /// <c>AccentFillColorDefaultBrush</c>), so recolouring the brush recolours every control.
    /// </summary>
    private static void ApplyAccent(Color[] shades)
    {
        _systemShades ??= SystemShades();
        _shades = shades;

        var recoloured = 0;
        var selected = DesignLook.SelectedTextShade([.. shades.Select(static c => new RgbColor(c.R, c.G, c.B))]);
        foreach (var (themes, dark) in new[] { (DarkThemes, true), (LightThemes, false) })
        {
            foreach (var theme in themes)
            {
                foreach (var key in DesignLook.AccentBrushKeys)
                {
                    if (FindInTheme(Application.Current.Resources, theme, key) is SolidColorBrush brush
                        && DesignLook.AccentShade(key, dark) is int shade)
                    {
                        var c = shades[key == DesignLook.SelectedTextKey ? selected : shade];
                        brush.Color = HexBrush.Colour(new RgbColor(c.R, c.G, c.B), brush.Color.A / 255.0);
                        recoloured++;
                    }
                }
            }
        }

        var resources = Application.Current.Resources;
        for (var i = 0; i < AccentKeys.Length; i++)
        {
            resources[AccentKeys[i]] = shades[i];
        }

        Log.Debug(Scope, $"accent applied to {recoloured} framework brushes");
    }

    private static int? ShadeOf(Color color, Color[] shades)
    {
        for (var i = 0; i < shades.Length; i++)
        {
            if (color.R == shades[i].R && color.G == shades[i].G && color.B == shades[i].B)
            {
                return i;
            }
        }

        return null;
    }
}
