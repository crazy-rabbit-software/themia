using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18646] The tile, the grid's cell as a design of its own (owner, 2026-12-09: "the grid types should be designed not just rows
/// inside an item, but actual fluent design. maybe icon on the topleft, etc... also so that it can be reused everywhere"): a
/// Fluent card-like cell, everything from its top-left. In the inset, the head band: the lead at its start (a 32 slot, its
/// glyph 24) and the end at its other end (the value block's line, a text or the button), centred down the band; under it, 8
/// apart, the title (Body) over the subtitle (Caption; the note after it on its line); the bar along the foot across the inset.
/// One size for every kind (WR-19): 160 × 112, 160 × 120 in whole cells of the default grid; a part an item has none of is left
/// empty in its place, never moving the others (WR-11), and the room a taller cell leaves stands between the texts and the bar.
/// Pure.
/// </summary>
public static class TileLayout
{
    /// <summary>[S-18646] The tile's width: the lead, a value as wide as "88,888.88" and the gap between them in the inset.</summary>
    public const double Width = 160;

    /// <summary>[S-18646] The head band: the lead's slot and the end's line, a button's height inside it.</summary>
    public const double Band = FamilyShape.IconLarge;

    /// <summary>[S-18646] The lead's slot in the band.</summary>
    public const double LeadSide = FamilyShape.IconLarge;

    /// <summary>[S-18646] The lead's glyph in its slot.</summary>
    public const double LeadGlyph = FamilyShape.IconLarge - FamilySpace.S2;

    /// <summary>[S-18646] Between the band and the title, and between the subtitle and the bar.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>[S-18646] The rows from the inset down: the band, the gap, the title, the subtitle, the room left, the bar.</summary>
    public static IReadOnlyList<double> Rows => [Band, Gap, FamilyType.Body.LineHeight, FamilyType.Caption.LineHeight, Gap, FamilyShape.Track];

    /// <summary>[S-18646] The tile's natural height: the inset, its rows, the inset (112).</summary>
    public static double Natural => (2 * FamilySpace.Inset) + Rows.Sum();

    /// <summary>[S-18646] The tile on <paramref name="grid"/>: its natural in whole cells (160 × 120 on the default grid).</summary>
    public static (double Width, double Height) Size(ItemGrid grid) => (ItemSize.Optimal(Width, grid), ItemSize.Optimal(Natural, grid));

    /// <summary>
    /// [S-18646] Where each part stands in a tile <paramref name="width"/> × <paramref name="height"/>, from its top-left: the
    /// lead and the band (the end right-aligned in it), the title, the subtitle and the bar (its foot one inset over the cell's).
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
            new TileBox(FamilySpace.Inset, bar, inner, FamilyShape.Track));
    }
}

/// <summary>[S-18646] A box of a tile, in DIPs from its top-left.</summary>
public readonly record struct TileBox(double X, double Y, double Width, double Height)
{
    public double Bottom => Y + Height;
}

/// <summary>[S-18646] A tile's parts' places (<see cref="TileLayout.Slots"/>).</summary>
public readonly record struct TileSlots(TileBox Lead, TileBox Band, TileBox Title, TileBox Subtitle, TileBox Bar);
