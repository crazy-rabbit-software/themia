using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-723] [S-6161] [S-6162] [S-11101] The reading's three looks and their sizes. Standard is one item of the item base
/// ([S-16957]; owner, 2026-12-08: "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed
/// sizes, no giant icons"): the sky's glyph, the condition, how it feels and today's high and low, the temperature at its
/// end. Large icon and Minimal are a readout scaled as one: the temperature on the family's 28 ([S-2449]), Large icon with
/// the sky's 48 glyph beside it and the condition the Caption under it, Minimal the temperature alone; each one height and
/// 140..320 wide.
/// </summary>
public static class WeatherNowStyles
{
    /// <summary>The parts Standard's item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-723] What Standard's face draws: the parts, the temperature a reading at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true);

    /// <summary>[S-11101] The widest temperature at 28 with its unit ("-18°F"), for Standard's least width.</summary>
    public static double EndWidth => Math.Ceiling((HeroFit.Ems("-18") * FamilyType.Big28.FontSize) + (HeroFit.Ems("°F") * FamilyType.Unit(FamilyType.Big28).FontSize));

    /// <summary>The styles that scale as one (Standard is an item of one size).</summary>
    public static IReadOnlyList<WeatherNowStyle> Scaling { get; } = [WeatherNowStyle.LargeIcon, WeatherNowStyle.Minimal];

    /// <summary>The large-icon style's reading: the condition under it, the glyph beside, not leading.</summary>
    public static readonly ReadoutText Beside = new("-18", "°F", LineUnder: true);

    /// <summary>The minimal style's widest reading: the temperature alone.</summary>
    public static readonly ReadoutText Bare = new("-18", "°F");

    /// <summary>[S-6161] The sky's glyph beside the temperature: the family's large cell icon.</summary>
    public const double LargeGlyph = FamilyShape.IconHuge;

    public const double Narrowest = 140;

    public const double Widest = 320;

    /// <summary>[S-11101] The content's height for a style: the readout's block (the large icon's glyph where it is taller).</summary>
    public static double Content(WeatherNowStyle style) => style == WeatherNowStyle.LargeIcon
        ? Math.Max(LargeGlyph, ReadoutRules.Height(FamilyType.Big28, Beside))
        : ReadoutRules.Height(FamilyType.Big28, Bare);

    /// <summary>[S-11101] A style's natural width.</summary>
    public static double NaturalWidth(WeatherNowStyle style) => style == WeatherNowStyle.LargeIcon ? 200 : 140;

    /// <summary>
    /// [S-11101] The reading's sizing: Standard one item tall (the item base's one face), from the least that holds the sky,
    /// the start of its line and "-18°F" to a relaxed most; the others one height (the inset, the content, the inset), 140..320
    /// wide.
    /// </summary>
    public static WidgetSizing Sizing(WeatherNowConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style == WeatherNowStyle.Standard)
        {
            return Themia.Sdk.Bases.ItemBases.Face(config.Base, Shape, ItemLayout.WidestLine(["Feels -18° · -10° / -22°"]), EndWidth);
        }

        var height = FamilySpace.ContentTop + Content(config.Style) + FamilySpace.Inset;
        return WidgetSizing.Range(new(Narrowest, height), new(NaturalWidth(config.Style), height), new(Widest, height));
    }

    /// <summary>
    /// [S-12833] The reading's parts (<see cref="FaceParts"/>) in a style that scales as one: the temperature its main reading,
    /// at 9 in its least card; the condition under it, its unit and its glyph give way on the way down (the large icon is
    /// larger than the reading and stays). Standard is an item of one size: none.
    /// </summary>
    public static FaceParts? Face(WeatherNowConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var room = NaturalWidth(config.Style) - (2 * FamilySpace.Inset);
        return config.Style switch
        {
            WeatherNowStyle.Minimal => FaceParts.Readout(FamilyType.Big28, Bare),
            WeatherNowStyle.LargeIcon => FaceParts.Readout(FamilyType.Big28, Beside, room - LargeGlyph - FamilySpace.GlyphGap)
                .Led(FacePiece.Box(LargeGlyph + FamilySpace.GlyphGap, FamilyType.Big28.LineHeight)),
            _ => null,
        };
    }

    /// <summary>
    /// [S-16447] The face with no reading in <paramref name="style"/> (WR-10: the face kept, its reading "--"): the unknown sky
    /// beside it at 48 in Large icon; Minimal has none (Standard keeps its item, "--" at its end).
    /// </summary>
    public static UnreadFace Unread(WeatherNowStyle style) => new(style == WeatherNowStyle.LargeIcon);

    /// <summary>
    /// [S-16455] What Minimal's "--" is held to (<c>ReadoutBlock.Hold</c>; the other styles stand on their sky's ink): two
    /// figures and the degree, about as wide as the dashes and as tall as a reading's, so the face fills its card as a
    /// reading's does (WR-1, WR-4), never blown up by the dashes' thin ink.
    /// </summary>
    public const string UnreadHold = "00";

    /// <summary>
    /// [S-16455] The ink height of the face with no reading at its own size (scale 1): the reading's row, its sky beside it
    /// at 48 in Large icon. The why's line stands under the face only where the face keeps at least this.
    /// </summary>
    public static double UnreadInk(WeatherNowStyle style)
    {
        var row = FaceParts.Readout(FamilyType.Big28, new ReadoutText("-18", "°F")).Plan(0).Ink;
        return style == WeatherNowStyle.LargeIcon ? Math.Max(LargeGlyph, row) : row;
    }

    /// <summary>
    /// [S-16455] Whether why stands as its compact line under the face (WR-10: "says why in a compact line"; WR-7: the face
    /// and its line one block): where the content room <paramref name="width"/> by <paramref name="height"/> holds the face
    /// at its own size (<see cref="UnreadInk"/>: the why never makes it smaller than that) over the line's band and a
    /// sentence's room across (<see cref="WhyLine.Fits"/>). Else why is the status mark beside the face, its tooltip saying
    /// it ([S-16456]).
    /// </summary>
    public static bool WhyUnder(WeatherNowConfig config, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(config);
        return WhyLine.Fits(width, height, UnreadInk(config.Style));
    }

    /// <summary>[S-16456] The status mark's room across beside the face: its glyph and the gap before it.</summary>
    public static double MarkRoom => FamilyShape.Icon + FamilySpace.S2;

    /// <summary>
    /// [S-16456] The least content box (no inset) of a style: [S-17842] its whole face, the unit, the glyph and the condition
    /// with the reading, at the scale its smallest text reaches the legibility floor (WR-18, owner 2026-12-08: "generally
    /// speaking a widget should not change its layout with its size": no part gives way inside its range), and the status
    /// mark's room beside it, kept at its start too so a centred reading stays centred ([S-16454]) (WR-10, WR-14: a stale
    /// reading or no reading says so by the mark there, never by nothing).
    /// </summary>
    public static SizeDip Least(WeatherNowConfig config)
    {
        var least = (Face(config) ?? throw new ArgumentException("Standard is an item: no least box", nameof(config))).WholeLeastBox();
        return new SizeDip(least.Width + (2 * MarkRoom), least.Height);
    }

    /// <summary>
    /// [S-11101] [S-16456] The kind's sizing: its stated range scaling down to its least box in the card's inset, [S-17840] in
    /// whole cells (WR-6).
    /// </summary>
    public static WidgetSizing Scaled(WeatherNowConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Style == WeatherNowStyle.Standard)
        {
            return Sizing(config);
        }

        // Its least is that box, whatever the stated range's: a least the stated one cuts would drop a part or the mark.
        var least = Least(config);
        var inset = 2 * FamilySpace.Inset;
        var sizing = Sizing(config);
        var min = new SizeDip(Math.Max(WidgetSizing.LeastScaled, least.Width + inset), Math.Max(WidgetSizing.LeastScaled, least.Height + inset));
        return (sizing with { Min = min }).ScalesAsOne().Whole();
    }

    /// <summary>
    /// [S-16433] Where the status mark (its <paramref name="room"/> across, over a band <paramref name="band"/> under the face's
    /// top) stands against the reading's block (<paramref name="block"/> at its own size, <paramref name="least"/> at its
    /// floor) scaled into a room <paramref name="width"/> by <paramref name="height"/>: clear of a block that stands under the
    /// band (or with nothing shown), beside a block that would stand under it (the block ends its room sooner), or giving
    /// way (WR-14: never over the reading) where the room left beside it cannot hold the block at its floor.
    /// </summary>
    public static MarkPlace Mark(double width, double height, SizeDip block, SizeDip least, double room, double band)
    {
        if (!(room > 0) || !MetricRules.UnderMark(width, height, default, block, MetricArrangement.Stacked, 0, head: false, band))
        {
            return MarkPlace.Clear;
        }

        return width - room >= least.Width - LayoutMath.Tolerance ? MarkPlace.Beside : MarkPlace.Yields;
    }
}

/// <summary>[S-16447] The face with no reading: the 48 sky beside it (Large icon) or none.</summary>
public readonly record struct UnreadFace(bool BigGlyph);

/// <summary>[S-16433] Where the status mark stands against a reading's block (<see cref="WeatherNowStyles.Mark"/>).</summary>
public enum MarkPlace
{
    /// <summary>Over the top end corner with nothing of the block under it (or no mark).</summary>
    Clear,

    /// <summary>Beside the block: the block's room ends the mark's width sooner.</summary>
    Beside,

    /// <summary>Gone to the face's tooltip: the card is too small for the block and the mark.</summary>
    Yields,
}
