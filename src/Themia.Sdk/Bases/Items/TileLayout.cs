using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18646] The tile, the grid's cell as a design of its own (owner, 2026-12-09: "the grid types should be designed not just rows
/// inside an item, but actual fluent design. maybe icon on the topleft, etc... also so that it can be reused everywhere"; "for
/// the tiles i like how variant C looks"): a compact Fluent card-like cell, everything from its top-left. In the inset, the head
/// band: the lead at its start (a 28 slot, its glyph 20) and the end at its other end (the value block's line, a text or the
/// button), centred down the band; under it, 4 apart, the title (Body) over the subtitle (Caption; the note after it on its
/// line); 4 over the bar along the foot across the inset. One size for every kind (WR-19): 110 × 100, whole cells of the default
/// grid; a part an item has none of is left empty in its place, never moving the others (WR-11), and the room a taller cell
/// leaves stands between the texts and the bar. Pure.
/// </summary>
public static class TileLayout
{
    /// <summary>[S-18646] The tile's width: the lead and a value as wide as "100 %" side by side in the inset, a name's start under them.</summary>
    public const double Width = 110;

    /// <summary>[S-18646] The head band: the lead's slot and the end's line, a button's height inside it.</summary>
    public const double Band = FamilyShape.Row1;

    /// <summary>[S-18646] The lead's slot in the band.</summary>
    public const double LeadSide = FamilyShape.Row1;

    /// <summary>[S-18646] The lead's glyph in its slot.</summary>
    public const double LeadGlyph = FamilyShape.Row1 - FamilySpace.S2;

    /// <summary>[S-18646] Between the band and the title, and between the subtitle and the bar.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>[S-18646] The rows from the inset down: the band, the gap, the title, the subtitle, the room left, the bar.</summary>
    public static IReadOnlyList<double> Rows => [Band, Gap, FamilyType.Body.LineHeight, FamilyType.Caption.LineHeight, Gap, FamilyShape.Track];

    /// <summary>[S-18646] The tile's natural height: the inset, its rows, the inset (100).</summary>
    public static double Natural => (2 * FamilySpace.Inset) + Rows.Sum();

    /// <summary>[S-18646] The tile on <paramref name="grid"/>: its natural in whole cells (110 × 100 on the default grid).</summary>
    public static (double Width, double Height) Size(ItemGrid grid) => (ItemSize.Optimal(Width, grid), ItemSize.Optimal(Natural, grid));

    /// <summary>
    /// [S-18646] Where each part stands in a tile <paramref name="width"/> × <paramref name="height"/>, from its top-left: the
    /// lead and the band (the end right-aligned in it), the title, the subtitle, the texts' whole room (the title's two lines on
    /// an item without a subtitle, <see cref="TitleLines"/>) and the bar (its foot one inset over the cell's).
    /// </summary>
    public static TileSlots Slots(double width, double height)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var top = FamilySpace.Inset;
        var title = top + Band + Gap;
        var subtitle = title + FamilyType.Body.LineHeight;
        var bar = Math.Max(subtitle + FamilyType.Caption.LineHeight + Gap, height - FamilySpace.Inset - FamilyShape.Track);
        return new TileSlots(
            new TileBox(FamilySpace.Inset, top, LeadSide, LeadSide),
            new TileBox(FamilySpace.Inset, top, inner, Band),
            new TileBox(FamilySpace.Inset, title, inner, FamilyType.Body.LineHeight),
            new TileBox(FamilySpace.Inset, subtitle, inner, FamilyType.Caption.LineHeight),
            new TileBox(FamilySpace.Inset, bar, inner, FamilyShape.Track))
        {
            Texts = new TileBox(FamilySpace.Inset, title, inner, FamilyType.Body.LineHeight + FamilyType.Caption.LineHeight + Gap),
        };
    }

    /// <summary>
    /// [S-18646] The lines a tile's title may take (owner, 2026-12-09, of the compact tile's names cut early): two where the item
    /// has no subtitle (its line and the gap over the bar hold a second Body line), else one, cut with its ellipsis.
    /// </summary>
    public static int TitleLines(bool subtitle) => subtitle ? 1 : 2;

    /// <summary>
    /// [S-18646] The end's room in the band: right of the lead's slot and the gap after it where a lead is drawn, the band's whole
    /// width where none is.
    /// </summary>
    public static double EndRoom(double width, bool lead)
        => Math.Max(0, Math.Max(0, width - (2 * FamilySpace.Inset)) - (lead ? LeadSide + FamilySpace.S2 : 0));

    /// <summary>
    /// [S-18646] The size a value's line (the number and its unit, one line at one size, WR-21) is drawn at in
    /// <paramref name="room"/> when at <paramref name="size"/> it is <paramref name="width"/> wide: its own size where it fits,
    /// else the line smaller as one until it does, never under the legibility floor (<see cref="Themia.Core.Widgets.ScaleFloor.Text"/>).
    /// The unit is never dropped ("866 KB/s" in a tile had read "866").
    /// </summary>
    public static double ValueSize(double width, double room, double size)
    {
        if (!(width > room + Themia.Core.Widgets.LayoutMath.Tolerance) || !(width > 0) || !(size > 0))
        {
            return size;
        }

        return Math.Max(Math.Min(size, Themia.Core.Widgets.ScaleFloor.Text), Math.Floor(size * Math.Max(0, room) / width * 2) / 2);
    }
}

/// <summary>[S-18646] A box of a tile, in DIPs from its top-left.</summary>
public readonly record struct TileBox(double X, double Y, double Width, double Height)
{
    public double Bottom => Y + Height;
}

/// <summary>[S-18646] A tile's parts' places (<see cref="TileLayout.Slots"/>); <see cref="Texts"/> the title's and the subtitle's room together.</summary>
public readonly record struct TileSlots(TileBox Lead, TileBox Band, TileBox Title, TileBox Subtitle, TileBox Bar)
{
    /// <summary>[S-18646] The title's and the subtitle's room together, down to the gap over the bar: a two-line title's.</summary>
    public TileBox Texts { get; init; }
}
