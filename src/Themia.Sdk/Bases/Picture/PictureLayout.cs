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

    /// <summary>[S-20873] Beside the picture, on the card's ground: a strip's, only with a stated room (<see cref="PictureSpec.ItemRoom"/>).</summary>
    Beside = 2,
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

    /// <summary>
    /// [S-20873] The room the widget's own forms give the foot item, across the card from the picture: its height over or under
    /// the picture, its width beside it. The item is then drawn as a lone row fitted to that room (<see cref="RowForms"/>);
    /// null: the item at its base's one height, as in a list.
    /// </summary>
    public double? ItemRoom { get; init; }

    /// <summary>
    /// [S-20880] How the item stands in that room where the widget's forms say it all: the box it is laid in at scale 1 and the
    /// scale it is drawn at, in the room's middle; null: the row's own forms choose in the room.
    /// </summary>
    public PictureItemFit? ItemFit { get; init; }

    /// <summary>The least height a foot band is drawn in: at the thin row's scale there its text is at the floor (<see cref="ScaleFloor.Text"/>).</summary>
    public const double LeastFoot = 20;

    /// <summary>
    /// [S-20884] The spec with its foot band at a card's size: a list's thin row over the whole width, at its own size up to a new
    /// card (<paramref name="natural"/>), larger with a larger one (at most <see cref="MostFoot"/>), in a strip lower than it
    /// the strip itself with the row at the strip's scale, without buttons (<see cref="FootPressed"/>). Lower still: no foot.
    /// </summary>
    public PictureSpec Banded(double width, double height, SizeDip natural)
    {
        if (!(width > 0) || !(height >= LeastFoot))
        {
            return this with { Item = null };
        }

        var band = PictureLayout.Band;
        var scale = height < band ? height / band : Math.Clamp(Math.Min(width / natural.Width, height / natural.Height), 1, MostFoot);
        return this with
        {
            ItemRoom = band * scale,
            ItemFit = new PictureItemFit(width / scale, band, scale) { Listed = true },
        };
    }

    /// <summary>The most a foot band grows over a list's row: it is chrome, the picture is what grows.</summary>
    public const double MostFoot = 1.6;

    /// <summary>Whether a foot band in a card this high holds buttons: at the row's own size, where their glyphs read.</summary>
    public static bool FootPressed(double height) => height + LayoutMath.Tolerance >= PictureLayout.Band;
}

/// <summary>[S-20880] The foot item's box at scale 1, the scale it is drawn at, and how far it stands off the room's middle (at scale 1).</summary>
public readonly record struct PictureItemFit(double Width, double Height, double Scale, double Shift = 0)
{
    /// <summary>The item as a list draws it in that box, its parts not chosen by the row's own forms.</summary>
    public bool Listed { get; init; }

    /// <summary>The whole item on its line whatever its texts are, a long one cut: the widget chose it, the row's own forms do not choose again.</summary>
    public bool Whole { get; init; }
}

/// <summary>
/// [S-18712] The chip: one small status at the picture's top start, never a row of them: its words (Caption, primary), led by a
/// round dot in <paramref name="Role"/> or, where <paramref name="Glyph"/> is set, that glyph (16) in it.
/// </summary>
public sealed record PictureChip(string Text, ColourRole Role = ColourRole.TextSecondary, string? Glyph = null);

/// <summary>
/// [S-18715] Where the parts of a picture stand in a card: the picture's box, the chip's top start (null: not drawn), the foot
/// item's box (null: none, or given way), whether it stands over the picture and how many of its controls it shows.
/// </summary>
public sealed record PictureLay(DipRect Picture, DipRect? Chip, DipRect? Item, bool Over, int Controls = 0);

/// <summary>[S-20872] One form of the foot item at its natural size: the controls it shows and the least width it stands whole in.</summary>
public readonly record struct PictureFootForm(int Controls, double Width);

/// <summary>
/// [S-18710]..[S-18715] The picture base's one layout and sizing, pure (owner, 2026-12-16, WR-101: "you should basically move
/// all to a similar design ... you can also create a new base / new base designs if they are too different"): the picture
/// fills the card edge to edge (the card's corners, [S-11883]); an optional chip stands at its top start; an optional foot item,
/// an <see cref="Item"/> drawn by the item base's own view in the thin row or the row, stands over the picture's foot on the
/// scrim or under the picture on the card's ground, always or only under the pointer. The picture grows with its card; in <see cref="Least"/> every part it always draws stands whole with a thin row's height of picture
/// clear, and in a smaller card the chip gives way first, then the item.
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

    /// <summary>[S-20872] The room a foot item keeps for its words: a short status whole ("LIVE · now"), the start of a name.</summary>
    public const double FootWords = 4 * FamilySpace.S4;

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
    /// [S-20872] What the foot item shows as its card narrows, the richest first, never a part cut: all its controls beside the
    /// start of its words; the primary alone; no control, the words alone; under the last the item leaves. An item of
    /// controls alone (the slideshow's) shows them all, then its primary.
    /// </summary>
    public static IReadOnlyList<PictureFootForm> FootForms(PictureSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var most = Math.Min(spec.Controls, ItemControls.MostShown);
        double Wide(int controls)
        {
            var words = !spec.Titled ? 0 : (spec.Shape.Lead ? FamilyShape.Icon + FamilySpace.GlyphGap : 0) + FootWords;
            var buttons = spec.Item == ItemBase.Thin ? ItemControls.Width(controls) : ItemControls.SlotWidth(controls);
            return (2 * FamilySpace.Inset) + words + (words > 0 && buttons > 0 ? FamilySpace.S3 : 0) + buttons;
        }

        var forms = new List<PictureFootForm>(3);
        foreach (var controls in new[] { most, 1, 0 }.Where(n => n <= most).Distinct())
        {
            if (controls > 0 || spec.Titled)
            {
                forms.Add(new PictureFootForm(controls, Wide(controls)));
            }
        }

        return forms;
    }

    /// <summary>[S-20872] Whether a chip <paramref name="chip"/> wide stands whole in a card of <paramref name="width"/>: never its words cut.</summary>
    public static bool HoldsChip(double width, double chip) => chip + (2 * ChipInset) <= width + LayoutMath.Tolerance;

    /// <summary>[S-18715] A new picture card: <paramref name="width"/> × <paramref name="height"/>, or what holds every part whole (<see cref="Least"/>) where that is more.</summary>
    public static WidgetSizing Sizing(PictureSpec spec, double width, double height)
    {
        var least = Least(spec);
        return WidgetSizing.Of(Math.Max(width, least.Width), Math.Max(height, least.Height));
    }

    /// <summary>
    /// [S-18711]..[S-18715] The parts in a <paramref name="width"/> × <paramref name="height"/> card. Over: the picture the whole
    /// card, the item the band of its height at the foot. Under: the picture over the item, the item at the foot. The chip at
    /// the picture's top start, <see cref="ChipInset"/> in. A hover item's box is the same as an always item's (WR-12: nothing
    /// moves when it shows). In a card smaller than <see cref="Least"/> the chip gives way first, then the item (across the card
    /// by <see cref="FootForms"/>); the picture never does. [S-20873] With a stated room the item has exactly that.
    /// </summary>
    public static PictureLay Lay(PictureSpec spec, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(spec);
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        if (spec.ItemRoom is { } room && spec.Item is not null)
        {
            room = Math.Clamp(room, 0, spec.At == PictureItemAt.Beside ? width : height);
            return spec.At switch
            {
                PictureItemAt.Beside => new PictureLay(new DipRect(0, 0, width - room, height), null, new DipRect(width - room, 0, room, height), false, spec.Controls),
                PictureItemAt.Under => new PictureLay(new DipRect(0, 0, width, height - room), null, new DipRect(0, height - room, width, room), false, spec.Controls),
                _ => new PictureLay(new DipRect(0, 0, width, height), spec.Chip && height - room >= ChipRoom + Band - LayoutMath.Tolerance ? new DipRect(ChipInset, ChipInset, 0, ChipHeight) : null, new DipRect(0, height - room, width, room), true, spec.Controls),
            };
        }

        var item = ItemHeight(spec);
        var over = spec.At == PictureItemAt.Over;

        // The item first: it stays while its box and a band of picture fit, else it gives way (never a cut item).
        var form = FootForms(spec).Cast<PictureFootForm?>().FirstOrDefault(f => width >= f!.Value.Width - LayoutMath.Tolerance);
        var itemShown = item > 0 && form is not null && height >= item + Band - LayoutMath.Tolerance;
        var picture = itemShown && !over ? new DipRect(0, 0, width, height - item) : new DipRect(0, 0, width, height);
        DipRect? itemBox = itemShown ? new DipRect(0, height - item, width, item) : null;

        // The chip: while the picture keeps a band clear between it and an item over the foot.
        var clear = picture.Height - (itemShown && over ? item : 0);
        var chip = spec.Chip && clear >= ChipRoom + Band - LayoutMath.Tolerance
            ? new DipRect(ChipInset, ChipInset, 0, ChipHeight)
            : (DipRect?)null;

        return new PictureLay(picture, chip, itemBox, over, itemShown ? form!.Value.Controls : 0);
    }
}
