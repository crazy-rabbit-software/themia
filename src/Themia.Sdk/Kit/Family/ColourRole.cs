namespace Themia.Sdk.Kit;

/// <summary>
/// [S-6705] The colours a widget may draw with, by what they mean, never by value: the theme's own
/// brushes, recoloured with the theme and the accent. Data colours (a calendar's, an app's, a pen,
/// a photo) are not roles: they come from the data through the one entry point
/// (<c>Family.Data</c>), and only as a 2 px bar, a dot or a series.
/// </summary>
public enum ColourRole
{
    /// <summary>What is read: a list row's name, a fact's value, a readout.</summary>
    TextPrimary,

    /// <summary>What labels it: a fact's name, a list row's value, the header's name, a unit.</summary>
    TextSecondary,

    /// <summary>A third line, an axis label, a status glyph, a markup mark.</summary>
    TextTertiary,

    /// <summary>A part greyed because what it shows is missing on this PC ([S-1940]).</summary>
    TextDisabled,

    /// <summary>
    /// Only for on or selected (a toggle that is on, today's circle, a checked box), the one main action
    /// (Set up, Join, Start, Play) and charts and meters (line, wash, bar, ring, slider value). Never for
    /// text on the card ([S-6706]).
    /// </summary>
    Accent,

    /// <summary>
    /// [S-20954] The second of two series beside the accent's (upload, write): another step of the accent, opaque, so it is told from
    /// the first on a card and over a picture alike. Only a graph's line, wash and the dot that names it.
    /// </summary>
    AccentSecond,

    /// <summary>Text and glyphs on the accent.</summary>
    TextOnAccent,

    TextOnAccentSecondary,

    /// <summary>A reading over its threshold, a low battery, a full drive, falling prices, a failed fetch's glyph.</summary>
    Caution,

    /// <summary>The worse state of the same: past the critical threshold, a failure that lost something.</summary>
    Critical,

    /// <summary>A meter's or slider's rail, a ring's track (the theme's divider stroke).</summary>
    Track,

    /// <summary>A pill over an image (a cell's badge).</summary>
    Solid,

    /// <summary>A count pill's fill, a header button's hover ([S-6706]: neutral, never the accent).</summary>
    Subtle,

    /// <summary>A pressed subtle control.</summary>
    SubtlePressed,

    /// <summary>Clear, but still taking the pointer.</summary>
    Clear,

    /// <summary>A standard button's fill and its stroke.</summary>
    Control,

    ControlStroke,

    /// <summary>[S-21040] The outline of a round button that is off: the line Windows draws its own switch with while it is off.</summary>
    ControlStrongStroke,

    /// <summary>
    /// [S-6733] A name on no card, straight over the wallpaper (a desktop item's): light in either theme,
    /// as Windows' desktop draws its icons' names, legible through <see cref="OnWallpaperShadow"/>.
    /// </summary>
    OnWallpaper,

    /// <summary>[S-6733] The shadow under <see cref="OnWallpaper"/>, so the name reads on a light or busy wallpaper too.</summary>
    OnWallpaperShadow,

    /// <summary>[S-21772] The bed of a level on the wallpaper: it brings its own ground, the same in either theme.</summary>
    OnWallpaperBed,

    /// <summary>[S-21772] The hairline round that bed, so it stands on a dark wallpaper too.</summary>
    OnWallpaperEdge,

    /// <summary>[S-21772] A level's fill on its bed: <see cref="Accent"/> as the dark theme has it, in either theme.</summary>
    OnWallpaperAccent,

    /// <summary>[S-21772] <see cref="Caution"/> on the bed, the dark theme's.</summary>
    OnWallpaperCaution,

    /// <summary>[S-21772] <see cref="Critical"/> on the bed, the dark theme's.</summary>
    OnWallpaperCritical,

    /// <summary>
    /// [S-18716] The ground under parts that stand over a picture (the picture base's chip and its foot item over the picture):
    /// the card's own ground in the theme, nearly opaque, so the family's text keeps its contrast on any picture and the item
    /// reads as the same item on its card.
    /// </summary>
    Scrim,

    /// <summary>
    /// [S-20691] A price's graph and its change while the price is up (WR-168), opposite <see cref="Critical"/> for one that is
    /// down. Only a price's: a good or healthy reading stays <see cref="Accent"/> ([S-6706]).
    /// </summary>
    Gain,

    /// <summary>[S-25146] The shadow under a coloured word on no card (<see cref="ColourRoles.IsShaded"/>): dark under the dark theme's light colours, light under the light theme's dark ones.</summary>
    InkShadow,

    /// <summary>[S-21058] The plate under a card's critical state (armed) where the card has no ground of its own: <see cref="Critical"/> and the text levels read on it, on any wallpaper. A value's level has none ([S-25145]).</summary>
    CriticalGround,

    /// <summary>[S-21059] [S-22531] The same under a caution state: an action refused, a failure's message.</summary>
    CautionGround,

    /// <summary>
    /// [S-22956] The steps of a scale that is known by its colours (the air's index, the UV index, a pollen), the best first. Only a graph's regions and
    /// what is filled of them: never a text, and never a load's, which stays <see cref="Accent"/>. [S-24021] And a live icon's fill that warns.
    /// </summary>
    LevelGood,

    LevelFair,

    LevelModerate,

    LevelPoor,

    LevelBad,

    LevelExtreme,

    /// <summary>[S-22956] The day and the sun's way through it. Only a graph's.</summary>
    Sun,

    /// <summary>[S-22956] The moon's light, and while it is up. Only a graph's.</summary>
    Moon,
    /// <summary>[S-22989] Paper in a drawn thing (a calendar's page, a watch's window): white in either theme, as the thing is.</summary>
    Paper,

    /// <summary>[S-22989] What is written on <see cref="Paper"/>.</summary>
    PaperInk,

    /// <summary>[S-22989] The quieter text on <see cref="Paper"/>.</summary>
    PaperInkQuiet,

    /// <summary>[S-22989] A calendar's red: a page's head, the day in a watch's window.</summary>
    PaperMark,

    /// <summary>[S-22989] The hairline round <see cref="Paper"/>, which keeps a page apart from a light card.</summary>
    PaperEdge,
}

/// <summary>[S-6705] The theme resource each role is drawn with: the one table, for the parts and the guards.</summary>
public static class ColourRoles
{
    private static readonly Dictionary<ColourRole, string> Keys = new()
    {
        [ColourRole.TextPrimary] = "TextFillColorPrimaryBrush",
        [ColourRole.TextSecondary] = "TextFillColorSecondaryBrush",
        [ColourRole.TextTertiary] = "TextFillColorTertiaryBrush",
        [ColourRole.TextDisabled] = "TextFillColorDisabledBrush",
        [ColourRole.Accent] = "AccentFillColorDefaultBrush",
        [ColourRole.AccentSecond] = "ThemiaAccentSecondBrush",
        [ColourRole.TextOnAccent] = "TextOnAccentFillColorPrimaryBrush",
        [ColourRole.TextOnAccentSecondary] = "TextOnAccentFillColorSecondaryBrush",
        [ColourRole.Caution] = "SystemFillColorCautionBrush",
        [ColourRole.Critical] = "SystemFillColorCriticalBrush",
        [ColourRole.Track] = "DividerStrokeColorDefaultBrush",
        [ColourRole.Solid] = "ControlSolidFillColorDefaultBrush",
        [ColourRole.Subtle] = "SubtleFillColorSecondaryBrush",
        [ColourRole.SubtlePressed] = "SubtleFillColorTertiaryBrush",
        [ColourRole.Clear] = "SubtleFillColorTransparentBrush",
        [ColourRole.Control] = "ControlFillColorDefaultBrush",
        [ColourRole.ControlStroke] = "ControlStrokeColorDefaultBrush",
        [ColourRole.ControlStrongStroke] = "ControlStrongStrokeColorDefaultBrush",
        [ColourRole.OnWallpaper] = "ThemiaOnWallpaperBrush",
        [ColourRole.OnWallpaperShadow] = "ThemiaOnWallpaperShadowBrush",
        [ColourRole.OnWallpaperBed] = "ThemiaOnWallpaperBedBrush",
        [ColourRole.OnWallpaperEdge] = "ThemiaOnWallpaperEdgeBrush",
        [ColourRole.OnWallpaperAccent] = OnWallpaperPrefix + "AccentFillColorDefaultBrush",
        [ColourRole.OnWallpaperCaution] = OnWallpaperPrefix + "SystemFillColorCautionBrush",
        [ColourRole.OnWallpaperCritical] = OnWallpaperPrefix + "SystemFillColorCriticalBrush",
        [ColourRole.Scrim] = "ThemiaScrimBrush",
        [ColourRole.Gain] = "SystemFillColorSuccessBrush",
        [ColourRole.InkShadow] = "ThemiaInkShadowBrush",
        [ColourRole.CriticalGround] = "SystemFillColorCriticalBackgroundBrush",
        [ColourRole.CautionGround] = "SystemFillColorCautionBackgroundBrush",
        [ColourRole.LevelGood] = "ThemiaLevelGoodBrush",
        [ColourRole.LevelFair] = "ThemiaLevelFairBrush",
        [ColourRole.LevelModerate] = "ThemiaLevelModerateBrush",
        [ColourRole.LevelPoor] = "ThemiaLevelPoorBrush",
        [ColourRole.LevelBad] = "ThemiaLevelBadBrush",
        [ColourRole.LevelExtreme] = "ThemiaLevelExtremeBrush",
        [ColourRole.Sun] = "ThemiaSunBrush",
        [ColourRole.Moon] = "ThemiaMoonBrush",
        [ColourRole.Paper] = "ThemiaPaperBrush",
        [ColourRole.PaperInk] = "ThemiaPaperInkBrush",
        [ColourRole.PaperInkQuiet] = "ThemiaPaperInkQuietBrush",
        [ColourRole.PaperMark] = "ThemiaPaperMarkBrush",
        [ColourRole.PaperEdge] = "ThemiaPaperEdgeBrush",
    };

    /// <summary>[S-6738] The card's own surface under its fill: the opaque base the card is laid on.</summary>
    public const string CardBase = "SolidBackgroundFillColorBaseBrush";

    /// <summary>[S-6738] The card's fill, translucent over <see cref="CardBase"/>.</summary>
    public const string CardFill = "CardBackgroundFillColorDefaultBrush";

    /// <summary>
    /// The theme brushes the card itself and the item layer are drawn with: not a widget's to name,
    /// but a render walk meets them on every card ([S-6731]).
    /// </summary>
    public static IReadOnlyList<string> CardKeys { get; } =
    [
        CardFill, "CardStrokeColorDefaultBrush", CardBase,
        "SolidBackgroundFillColorSecondaryBrush", "AccentFillColorDisabledBrush", "TextOnAccentFillColorDisabledBrush",
    ];

    /// <summary>
    /// [S-2134] The prefix of a widget's own brush of a role the design's look tokens recolour (the text levels, a track,
    /// the accent and the text on it, [S-2133], [S-2138]): the same theme resource after it, but its own brush, so the
    /// tokens reach the widgets and never the shell's pages, which draw Windows' brushes by their plain keys.
    /// </summary>
    public const string FamilyPrefix = "Themia.Family/";

    /// <summary>[S-21772] The prefix of a theme resource as the dark theme has it whatever the theme: what stands on the wallpaper's dark bed.</summary>
    public const string OnWallpaperPrefix = "Themia.OnWallpaper/";

    /// <summary>[S-2134] The roles whose widget brushes the look tokens recolour (<see cref="FamilyPrefix"/>).</summary>
    public static bool IsTokened(ColourRole role) => role is ColourRole.TextPrimary or ColourRole.TextSecondary or ColourRole.TextTertiary
        or ColourRole.TextDisabled or ColourRole.Track or ColourRole.Accent or ColourRole.AccentSecond or ColourRole.TextOnAccent or ColourRole.TextOnAccentSecondary;

    /// <summary>[S-2134] The key a widget's brush of <paramref name="role"/> is asked by: <see cref="FamilyPrefix"/> and the role's resource for a tokened role, the resource alone for the rest.</summary>
    public static string WidgetKey(ColourRole role) => IsTokened(role) ? FamilyPrefix + Key(role) : Key(role);

    /// <summary>[S-25146] Whether a word in <paramref name="role"/> has a shadow where no card is under it: what a level, a warning or a price's way colours.</summary>
    public static bool IsShaded(ColourRole role) => role is ColourRole.Caution or ColourRole.Critical or ColourRole.Gain;

    /// <summary>The resource key of <paramref name="role"/> (a <c>…Brush</c> name).</summary>
    public static string Key(ColourRole role) => Keys.TryGetValue(role, out var key)
        ? key
        : throw new ArgumentOutOfRangeException(nameof(role), role, "not a colour role");

    /// <summary>[S-20954] What a second series beside one in <paramref name="role"/> is drawn in, and how strongly: beside the accent its own opaque step; another colour has none, so it is that colour at <see cref="FamilyShape.SecondShade"/>.</summary>
    public static (ColourRole Role, double Opacity) Second(ColourRole role) => role == ColourRole.Accent ? (ColourRole.AccentSecond, 1) : (role, FamilyShape.SecondShade);

    /// <summary>Every role, in declaration order.</summary>
    public static IReadOnlyList<ColourRole> All { get; } = Enum.GetValues<ColourRole>();

    /// <summary>Whether <paramref name="key"/> is a role's resource, the one list a widget may name a brush from.</summary>
    public static bool IsRoleKey(string key) => Keys.ContainsValue(key);

    /// <summary>The role drawn with <paramref name="key"/>, if it is one.</summary>
    public static ColourRole? Of(string key)
    {
        foreach (var (role, name) in Keys)
        {
            if (string.Equals(name, key, StringComparison.Ordinal))
            {
                return role;
            }
        }

        return null;
    }
}
