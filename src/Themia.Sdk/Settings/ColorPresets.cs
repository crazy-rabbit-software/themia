using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>
/// A preset in the colour picker: the stored <c>#RRGGBB</c> and the name a screen reader says, from
/// whichever table holds it (the host's palette, a widget module's own inks).
/// </summary>
public readonly record struct ColorPreset(string Hex, Sdk.LocalText Label)
{
    /// <summary>The colour's name in the current language (the palette is static, so it is read when shown).</summary>
    public string Name => Label.Text();
}

/// <summary>
/// The colour tables the shared colour picker names its colours from. [S-1549] [S-1576]
/// <para>
/// Windows' own accent palette — the 48 colours, in the order and with the names Settings ›
/// Personalization › Colours shows them — and the neutrals: a colour that is one of them is said by
/// its name. The picker shows two lines of them (<see cref="Accents"/>, <see cref="SurfaceSwatches"/>,
/// <see cref="ColourPicker.Presets"/>); every other colour is its mixer's or its hex box's.
/// </para>
/// </summary>
public static class ColorPresets
{
    /// <summary>Swatches per row, as Windows lays the accent palette out.</summary>
    public const int Columns = 8;

    /// <summary>Windows' accent palette, row by row.</summary>
    public static IReadOnlyList<ColorPreset> Windows { get; } =
    [
        new("#FFB900", Str.Shell_Color_YellowGold.Local()), new("#FF8C00", Str.Shell_Color_Gold.Local()), new("#F7630C", Str.Shell_Color_OrangeBright.Local()), new("#CA5010", Str.Shell_Color_OrangeDark.Local()),
        new("#DA3B01", Str.Shell_Color_Rust.Local()), new("#EF6950", Str.Shell_Color_PaleRust.Local()), new("#D13438", Str.Shell_Color_BrickRed.Local()), new("#FF4343", Str.Shell_Color_ModRed.Local()),

        new("#E74856", Str.Shell_Color_PaleRed.Local()), new("#E81123", Str.Shell_Color_Red.Local()), new("#EA005E", Str.Shell_Color_RoseBright.Local()), new("#C30052", Str.Shell_Color_Rose.Local()),
        new("#E3008C", Str.Shell_Color_PlumLight.Local()), new("#BF0077", Str.Shell_Color_Plum.Local()), new("#C239B3", Str.Shell_Color_OrchidLight.Local()), new("#9A0089", Str.Shell_Color_Orchid.Local()),

        new("#0078D4", Str.Shell_Color_DefaultBlue.Local()), new("#0063B1", Str.Shell_Color_NavyBlue.Local()), new("#8E8CD8", Str.Shell_Color_PurpleShadow.Local()), new("#6B69D6", Str.Shell_Color_PurpleShadowDark.Local()),
        new("#8764B8", Str.Shell_Color_IrisPastel.Local()), new("#744DA9", Str.Shell_Color_IrisSpring.Local()), new("#B146C2", Str.Shell_Color_VioletRedLight.Local()), new("#881798", Str.Shell_Color_VioletRed.Local()),

        new("#0099BC", Str.Shell_Color_CoolBlueBright.Local()), new("#2D7D9A", Str.Shell_Color_CoolBlue.Local()), new("#00B7C3", Str.Shell_Color_Seafoam.Local()), new("#038387", Str.Shell_Color_SeafoamTeal.Local()),
        new("#00B294", Str.Shell_Color_MintLight.Local()), new("#018574", Str.Shell_Color_MintDark.Local()), new("#00CC6A", Str.Shell_Color_TurfGreen.Local()), new("#10893E", Str.Shell_Color_SportGreen.Local()),

        new("#7A7574", Str.Shell_Color_Gray.Local()), new("#5D5A58", Str.Shell_Color_GrayBrown.Local()), new("#68768A", Str.Shell_Color_SteelBlue.Local()), new("#515C6B", Str.Shell_Color_MetalBlue.Local()),
        new("#567C73", Str.Shell_Color_PaleMoss.Local()), new("#486860", Str.Shell_Color_Moss.Local()), new("#498205", Str.Shell_Color_MeadowGreen.Local()), new("#107C10", Str.Shell_Color_Green.Local()),

        new("#767676", Str.Shell_Color_Overcast.Local()), new("#4C4A48", Str.Shell_Color_Storm.Local()), new("#69797E", Str.Shell_Color_BlueGray.Local()), new("#4A5459", Str.Shell_Color_GrayDark.Local()),
        new("#647C64", Str.Shell_Color_LiddyGreen.Local()), new("#525E54", Str.Shell_Color_Sage.Local()), new("#847545", Str.Shell_Color_CamouflageDesert.Local()), new("#7E735F", Str.Shell_Color_Camouflage.Local()),
    ];

    /// <summary>
    /// Surfaces: the accent palette is all saturated colour, and a card fill or a border usually
    /// wants black, white or a grey in between. One row, offered first where a surface is picked.
    /// </summary>
    public static IReadOnlyList<ColorPreset> Neutrals { get; } =
    [
        new("#000000", Str.Shell_Color_Black.Local()), new("#191919", Str.Shell_Color_Charcoal.Local()), new("#202020", Str.Shell_Color_DarkGray.Local()), new("#2C2C2C", Str.Shell_Color_Graphite.Local()),
        new("#454545", Str.Shell_Color_Slate.Local()), new("#E5E5E5", Str.Shell_Color_LightGray.Local()), new("#F3F3F3", Str.Shell_Color_Mist.Local()), new("#FFFFFF", Str.Shell_Color_White.Local()),
    ];

    /// <summary>The surface picker's swatches: the neutrals, then the accent palette.</summary>
    public static IReadOnlyList<ColorPreset> Surfaces { get; } = [.. Neutrals, .. Windows];

    /// <summary>
    /// [S-1576] An accent's presets in the picker: twelve of Windows' 48 round the wheel, as Karpo's
    /// (§627) — red, orange, gold, green, mint, teal; Windows' own blue, indigo, purple, orchid, pink, grey.
    /// </summary>
    public static IReadOnlyList<ColorPreset> Accents { get; } = Pick(Windows,
        "#E81123", "#F7630C", "#FFB900", "#107C10", "#00B294", "#038387",
        "#0078D4", "#6B69D6", "#744DA9", "#9A0089", "#EA005E", "#7A7574");

    /// <summary>
    /// [S-1576] A surface's (a fill, a border, a text) presets in the picker, as Karpo's (§627): six
    /// neutrals (Windows' own #202020 and #F3F3F3 among them) over six of Windows' colours (red, orange,
    /// gold, green, blue, purple).
    /// </summary>
    public static IReadOnlyList<ColorPreset> SurfaceSwatches { get; } = Pick(Surfaces,
        "#000000", "#202020", "#454545", "#E5E5E5", "#F3F3F3", "#FFFFFF",
        "#E81123", "#F7630C", "#FFB900", "#107C10", "#0078D4", "#744DA9");

    /// <summary>[S-24351] The accents picked from the Appearance page's row itself, after Windows' own.</summary>
    public static IReadOnlyList<ColorPreset> AccentDots { get; } = Pick(Windows,
        "#8764B8", "#C239B3", "#E3008C", "#DA3B01", "#FFB900", "#10893E");

    /// <summary>[S-24846] The card's colours picked from its row itself, after the default: a dark and a light one, and four of Windows' colours.</summary>
    public static IReadOnlyList<ColorPreset> CardDots { get; } = Pick(Surfaces,
        "#202020", "#F3F3F3", "#0078D4", "#744DA9", "#107C10", "#F7630C");

    /// <summary>[S-24846] How many colours stand as dots in a colour's row, the one that holds not counted where it is none of them.</summary>
    private const int DotCount = 6;

    /// <summary>
    /// [S-24351] [S-24846] The dots of a colour's row by the table its picker offers: an accent's, a surface's, or the first of a table
    /// of its own; [S-24848] in their places from the front the colours in use (<paramref name="used"/>, in its order); before them
    /// <paramref name="current"/> where it is none of them (empty: none holds).
    /// </summary>
    public static IReadOnlyList<ColorPreset> Dots(IReadOnlyList<ColorPreset> presets, string? current, IReadOnlyList<string> used)
    {
        ArgumentNullException.ThrowIfNull(presets);
        ArgumentNullException.ThrowIfNull(used);
        var table = ReferenceEquals(presets, Windows) ? AccentDots : ReferenceEquals(presets, Surfaces) ? CardDots : [.. presets.Take(DotCount)];
        ColorPreset[] own = [.. used.Take(DotCount).Select(Named)];
        ColorPreset[] dots = [.. own, .. table.Where(preset => Find(own, preset.Hex) is null).Take(DotCount - own.Length)];
        var held = Widgets.HexColor.Normalise(current);
        return held.Length == 0 || Find(dots, held) is not null ? dots : [Named(held), .. dots];

        ColorPreset Named(string hex) => new(hex, (Find(presets, hex) ?? Find(Surfaces, hex))?.Label ?? Str.Settings_Style_Preset_Custom.Local());
    }

    private static ColorPreset[] Pick(IReadOnlyList<ColorPreset> table, params string[] hexes)
        => [.. hexes.Select(hex => table.First(preset => string.Equals(preset.Hex, hex, StringComparison.Ordinal)))];

    /// <summary>
    /// The preset a stored value is, or null when it is a custom colour (or empty). Compared on the
    /// normalised value, so <c>#ffb900</c> and <c>#FFB900</c> are the same swatch.
    /// </summary>
    public static ColorPreset? Find(IReadOnlyList<ColorPreset> presets, string? value)
    {
        ArgumentNullException.ThrowIfNull(presets);

        var normalised = Widgets.HexColor.Normalise(value);
        if (normalised.Length == 0)
        {
            return null;
        }

        foreach (var preset in presets)
        {
            if (string.Equals(Widgets.HexColor.Normalise(preset.Hex), normalised, StringComparison.Ordinal))
            {
                return preset;
            }
        }

        return null;
    }
}
