using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Picture;

/// <summary>[S-18711] How the picture fills its box: whole (letterboxed), cropped to fill, or stretched.</summary>
public enum PictureFill
{
    /// <summary>The whole picture, the card's ground beside it where its shape is not the box's.</summary>
    Fit = 0,

    /// <summary>The box filled, the picture's overhang cut.</summary>
    Cover = 1,

    /// <summary>The box filled, the picture stretched to it.</summary>
    Stretch = 2,
}

/// <summary>[S-18713] Where the foot item stands: over the picture's foot on the scrim, or under the picture on the card's ground.</summary>
public enum PictureItemAt
{
    /// <summary>Over the picture's foot, on the scrim (<see cref="ColourRole.Scrim"/>): the picture runs under it to the card's edge.</summary>
    Over = 0,

    /// <summary>Under the picture, on the card's ground: the picture stands over it.</summary>
    Under = 1,
}

/// <summary>[S-18713] When the foot item shows.</summary>
public enum PictureItemShown
{
    /// <summary>Always.</summary>
    Always = 0,

    /// <summary>Only under the pointer and with the keyboard focus; its room never changes (WR-12).</summary>
    Pointer = 1,
}

/// <summary>
/// [S-18710] The parts a widget draws on the picture base, each optional: the <paramref name="Chip"/> at the picture's top
/// start, the foot <paramref name="Item"/> in an item base (the thin row or the row; null for none), where it stands
/// (<paramref name="At"/>) and when (<paramref name="Shown"/>), its parts (<paramref name="Shape"/>: its height is that base's
/// for them), how many controls it shows at most (<paramref name="Controls"/>) and whether it has a title
/// (<paramref name="Titled"/>: an item of controls alone, the slideshow's, is as narrow as they are).
/// </summary>
public sealed record PictureSpec(
    bool Chip = false,
    ItemBase? Item = null,
    PictureItemAt At = PictureItemAt.Over,
    PictureItemShown Shown = PictureItemShown.Always,
    ItemShape Shape = default,
    int Controls = 0,
    bool Titled = true)
{
    /// <summary>The picture alone, edge to edge.</summary>
    public static PictureSpec Bare { get; } = new();

    /// <summary>
    /// [S-18719] The foot item's own least width where the widget states it (an item whose parts give way as it narrows: now
    /// playing's, [S-16521]); null: the base's rule (<see cref="PictureLayout.ItemLeast"/>).
    /// </summary>
    public double? ItemLeast { get; init; }
}

/// <summary>
/// [S-18712] The chip: one small status at the picture's top start, never a row of them: its words (Caption, primary), led by a
/// round dot in <paramref name="Role"/> or, where <paramref name="Glyph"/> is set, that glyph (16) in it.
/// </summary>
public sealed record PictureChip(string Text, ColourRole Role = ColourRole.TextSecondary, string? Glyph = null);

/// <summary>
/// [S-18715] Where the parts of a picture stand in a card: the picture's box, the chip's top start (null: not drawn), the foot
/// item's box (null: none, or given way) and whether it stands over the picture.
/// </summary>
public sealed record PictureLay(DipRect Picture, DipRect? Chip, DipRect? Item, bool Over);

/// <summary>
/// [S-18710]..[S-18715] The picture base's one layout and sizing, pure (owner, 2026-12-16, WR-101: "you should basically move
/// all to a similar design ... you can also create a new base / new base designs if they are too different"): the picture
/// fills the card edge to edge (the card's corners, [S-11883]); an optional chip stands at its top start; an optional foot item,
/// an <see cref="Item"/> drawn by the item base's own view in the thin row or the row, stands over the picture's foot on the
/// scrim or under the picture on the card's ground, always or only under the pointer. The picture grows with its card
/// (pictures stay relaxed); its least is where every part it always draws stands whole with a thin row's height of picture
/// clear; under that (a card stored smaller) the chip gives way first, then the item.
/// </summary>
public static class PictureLayout
{
    /// <summary>[S-18712] The chip's height: one Caption line with 4 over and under it.</summary>
    public const double ChipHeight = FamilyType.CaptionLine + (2 * FamilySpace.S1);

    /// <summary>[S-18712] The chip's side padding: 8.</summary>
    public const double ChipPadding = FamilySpace.S2;

    /// <summary>[S-18712] The chip's dot, the strip's old state dot: a round 8.</summary>
    public const double ChipDot = FamilySpace.S2;

    /// <summary>[S-18712] How far the chip stands in from the picture's top and start edges: 8.</summary>
    public const double ChipInset = FamilySpace.S2;

    /// <summary>[S-18712] [S-18715] What the chip takes from the picture's top: its inset and its height.</summary>
    public const double ChipRoom = ChipInset + ChipHeight;

    /// <summary>[S-18715] The least picture a card keeps clear of its chip and its item: a thin row's height (30 on the default grid).</summary>
    public static double Band => ItemSize.Optimal(ItemLayout.CompactNatural(default), ItemGrid.Default());

    /// <summary>
    /// [S-18713] The foot item's height: its base's for its parts on the default grid, as the same item in a list (the thin row
    /// 30, the row 60, 80 with a bar under it); 0 for none.
    /// </summary>
    public static double ItemHeight(PictureSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return spec.Item is { } itemBase && itemBase != ItemBase.Tile ? ItemBases.Size(itemBase, spec.Shape, ItemGrid.Default()).Height : 0;
    }

    /// <summary>
    /// [S-18715] The foot item's least width: a titled item's row base's least (220); an item of controls alone (the slideshow's)
    /// its controls and the inset either side; 0 for none.
    /// </summary>
    public static double ItemLeast(PictureSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (ItemHeight(spec) <= 0)
        {
            return 0;
        }

        // [S-18719] The item's own least decides the card's.
        if (spec.ItemLeast is { } own && double.IsFinite(own))
        {
            return Math.Max(0, Math.Ceiling(own));
        }

        if (spec.Titled)
        {
            return ItemLayout.LeastWidth;
        }

        var controls = spec.Item == ItemBase.Thin ? ItemControls.Width(Math.Min(spec.Controls, ItemControls.MostShown)) : ItemControls.SlotWidth(Math.Min(spec.Controls, ItemControls.MostShown));
        return Math.Ceiling(controls + (2 * FamilySpace.Inset));
    }

    /// <summary>
    /// [S-18715] The least box that holds every part whole: the item's least width; the chip's room, a <see cref="Band"/> of
    /// picture clear and the item's height (counted however it shows: a hover item over a smaller picture would hide it).
    /// </summary>
    public static SizeDip Least(PictureSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var height = (spec.Chip ? ChipRoom : 0) + Band + ItemHeight(spec);
        return new SizeDip(ItemLeast(spec), height);
    }

    /// <summary>
    /// [S-18715] A picture widget's sizing on the base: its own range with its least raised to the base's (<see cref="Least"/>),
    /// its natural and most at least that; pictures stay relaxed (its own room kept).
    /// </summary>
    public static WidgetSizing Sizing(PictureSpec spec, WidgetSizing own)
    {
        ArgumentNullException.ThrowIfNull(own);
        var least = Least(spec);
        var min = new SizeDip(Math.Max(own.Min.Width, least.Width), Math.Max(own.Min.Height, least.Height));
        var natural = new SizeDip(Math.Max(own.Natural.Width, min.Width), Math.Max(own.Natural.Height, min.Height));
        var max = new SizeDip(Math.Max(own.Max.Width, natural.Width), Math.Max(own.Max.Height, natural.Height));
        return own with { Min = min, Natural = natural, Max = max };
    }

    /// <summary>
    /// [S-18718] A picture of a known shape (<paramref name="aspect"/>, its height per width: a square cover's 1): the card's
    /// height stops where the picture is that shape at the card's width (WR-17), an item under it adding its height, an item
    /// over it nothing; its width stays relaxed. The sizing's room becomes a face's (<see cref="StretchRoom.Face"/>) of that
    /// shape (<see cref="FaceShape"/>: no inset round a picture that runs to the card's edges).
    /// </summary>
    public static WidgetSizing Shaped(PictureSpec spec, WidgetSizing sizing, double aspect)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(sizing);
        if (!(aspect > 0) || !double.IsFinite(aspect) || !(sizing.Natural.Width > 0))
        {
            return sizing;
        }

        var under = spec.At == PictureItemAt.Under ? ItemHeight(spec) : 0;
        var face = new SizeDip(sizing.Natural.Width, sizing.Natural.Width * aspect);
        return sizing with { Room = StretchRoom.Face, Shape = new FaceShape(face, new SizeDip(0, under)) };
    }

    /// <summary>
    /// [S-18711]..[S-18715] The parts in a <paramref name="width"/> × <paramref name="height"/> card. Over: the picture the whole
    /// card, the item the band of its height at the foot. Under: the picture over the item, the item at the foot. The chip at
    /// the picture's top start, <see cref="ChipInset"/> in. A hover item's box is the same as an always item's (WR-12: nothing
    /// moves when it shows). In a card smaller than <see cref="Least"/> the chip gives way first, then the item; the picture
    /// never does.
    /// </summary>
    public static PictureLay Lay(PictureSpec spec, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(spec);
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var item = ItemHeight(spec);
        var over = spec.At == PictureItemAt.Over;

        // The item first: it stays while its box and a band of picture fit, else it gives way (never a cut item).
        var itemShown = item > 0 && height >= item + Band - LayoutMath.Tolerance;
        var picture = itemShown && !over ? new DipRect(0, 0, width, height - item) : new DipRect(0, 0, width, height);
        DipRect? itemBox = itemShown ? new DipRect(0, height - item, width, item) : null;

        // The chip: while the picture keeps a band clear between it and an item over the foot.
        var clear = picture.Height - (itemShown && over ? item : 0);
        var chip = spec.Chip && clear >= ChipRoom + Band - LayoutMath.Tolerance
            ? new DipRect(ChipInset, ChipInset, 0, ChipHeight)
            : (DipRect?)null;

        return new PictureLay(picture, chip, itemBox, over);
    }
}
