using Themia.Core.Widgets;
using Themia.Sdk.Items;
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
    /// [S-19408] The least a single item's tile is drawn at (WR-90 with WR-14): where its smallest text, the subtitle's Caption
    /// (and the value's smallest step), is 9 DIP, its glyph never under 12.
    /// </summary>
    public static double Least => ScaleFloor.Least(FamilyType.Caption.FontSize, LeadGlyph);

    /// <summary>
    /// [S-18685] How much larger a single item's tile is drawn in its card <paramref name="width"/> × <paramref name="height"/>
    /// (WR-60, owner 2026-12-11: "the base tile should be able to change its size"): its parts inside the inset scale as one
    /// until they fill the inset's width or its height, the inset itself kept (WR-17). [S-19408] Smaller too, never under
    /// <see cref="Least"/> (WR-90: the card keeps the tile's shape, down to where its smallest text is 9 DIP). A list's tiles
    /// are never scaled: a grid keeps its fixed cells (WR-4).
    /// </summary>
    public static double Scale(double width, double height)
    {
        var across = (width - (2 * FamilySpace.Inset)) / (Width - (2 * FamilySpace.Inset));
        var down = (height - (2 * FamilySpace.Inset)) / (Natural - (2 * FamilySpace.Inset));
        var scale = Math.Min(across, down);
        return double.IsFinite(scale) ? Math.Max(Least, scale) : 1;
    }

    /// <summary>
    /// [S-19408] Where a tile drawn <paramref name="scale"/> times its size stands in <paramref name="width"/> ×
    /// <paramref name="height"/>: its own box (110 × 100, the inset kept) centred in the card (WR-90: "On stretched screens it
    /// stands centred", WR-88), so its parts never drift apart in a card wider or taller than its shape; the offset of its
    /// top-left.
    /// </summary>
    public static (double X, double Y) Centred(double width, double height, double scale)
    {
        scale = double.IsFinite(scale) && scale > 0 ? scale : 1;
        static double Axis(double size, double own, double scale)
            => Math.Max(0, ((double.IsFinite(size) ? size : own) - ((own - (2 * FamilySpace.Inset)) * scale) - (2 * FamilySpace.Inset)) / 2);
        return (Axis(width, Width, scale), Axis(height, Natural, scale));
    }

    /// <summary>
    /// [S-18685] <paramref name="count"/> tiles of one item drawn alone (a price and its holding) in a card
    /// <paramref name="width"/> × <paramref name="height"/>: side by side, each an equal share of the width and the whole height,
    /// so each scales as one (<see cref="Scale"/>) and all of them alike.
    /// </summary>
    public static IReadOnlyList<ItemPlace> Alone(int count, double width, double height)
    {
        count = Math.Max(1, count);
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var each = width / count;
        return [.. Enumerable.Range(0, count).Select(i => new ItemPlace(i, i * each, 0, each, height))];
    }

    /// <summary>
    /// [S-18646] Where each part stands in a tile <paramref name="width"/> × <paramref name="height"/>, from its top-left: the
    /// lead and the band (the end right-aligned in it), the title, the subtitle, the texts' whole room (the title's two lines on
    /// an item without a subtitle, <see cref="TitleLines"/>) and the bar (its foot one inset over the cell's). [S-18693] An item
    /// with a control (WR-68) stands it at the head band's end, where the end was, and its value on the texts' second line under
    /// the title (<see cref="TileSlots.Value"/>: the subtitle gives it its place), the tile's one size kept.
    /// </summary>
    public static TileSlots Slots(double width, double height)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var top = FamilySpace.Inset;
        var title = top + Band + Gap;
        var subtitle = title + FamilyType.Body.LineHeight;
        var band = subtitle + FamilyType.Caption.LineHeight + Gap;
        var bar = Math.Max(band, height - FamilySpace.Inset - FamilyShape.Track);
        var texts = FamilyType.Body.LineHeight + FamilyType.Caption.LineHeight + Gap;
        return new TileSlots(
            new TileBox(FamilySpace.Inset, top, LeadSide, LeadSide),
            new TileBox(FamilySpace.Inset, top, inner, Band),
            new TileBox(FamilySpace.Inset, title, inner, FamilyType.Body.LineHeight),
            new TileBox(FamilySpace.Inset, subtitle, inner, FamilyType.Caption.LineHeight),
            new TileBox(FamilySpace.Inset, bar, inner, FamilyShape.Track))
        {
            Texts = new TileBox(FamilySpace.Inset, title, inner, texts),
            Value = new TileBox(FamilySpace.Inset, subtitle, inner, texts - FamilyType.Body.LineHeight),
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
    /// [S-18649] The steps a tile's value line may take, largest first: the value block's own (16 on 24), then the Body's 14 and
    /// the Caption's 12, all semibold, the unit at the number's size (WR-21).
    /// </summary>
    public static IReadOnlyList<TypeStep> ValueSteps => [ItemLayout.ValueType, FamilyType.BodyStrong, ItemLayout.ValueTypeOf(ItemDensity.Dense)];

    /// <summary>[S-18649] The value line of <paramref name="text"/> on <paramref name="step"/>: the number, a space and its unit at one size, estimated in DIPs.</summary>
    public static double LineWidth(TypeStep step, ReadoutText text)
    {
        var unit = (text.Unit ?? string.Empty).Trim();
        return Math.Ceiling((HeroFit.Ems(text.Value) + (unit.Length > 0 ? HeroFit.Ems(" " + unit) : 0)) * step.FontSize)
            + (text.Lead ? ItemLayout.ArrowRoom : 0);
    }

    /// <summary>
    /// [S-18649] The one step every tile of a kind draws its value at (owner, 2026-12-10, WR-51: "One size per kind"): the largest
    /// of <see cref="ValueSteps"/> at which the kind's <paramref name="widest"/> value (<see cref="ITileValue"/>) fits the head
    /// band's room right of the lead (<see cref="EndRoom"/> at the tile's one width), the smallest where none does; the value's
    /// own step where the kind has no reading. Never chosen from the value shown now: it does not change while running, and the
    /// tiles of a grid are equal by construction.
    /// </summary>
    public static TypeStep ValueStep(ReadoutText? widest, bool lead, bool control = false)
    {
        // [S-18693] A tile with a control draws its value on the texts' second line: the Body's step at most (its line's 20),
        // across the inset's whole width.
        var steps = control ? [.. ValueSteps.Skip(1)] : ValueSteps;
        if (widest is not { } text)
        {
            return steps[0];
        }

        var room = control ? Math.Max(0, Width - (2 * FamilySpace.Inset)) : EndRoom(Width, lead);
        foreach (var step in steps)
        {
            if (LineWidth(step, text) <= room + LayoutMath.Tolerance)
            {
                return step;
            }
        }

        return steps[^1];
    }

    /// <summary>
    /// [S-18649] Whether a kind's <paramref name="widest"/> value fits its tile at the smallest step; where it does not, a value
    /// that wide is cut with its ellipsis (the stock's prices, a rate of four figures).
    /// </summary>
    public static bool Fits(ReadoutText widest, bool lead) => LineWidth(ValueSteps[^1], widest) <= EndRoom(Width, lead) + LayoutMath.Tolerance;

    /// <summary>
    /// [S-19847] Where the status mark of <paramref name="mark"/> DIPs stands in a tile's head band of <paramref name="width"/>
    /// that holds an end <paramref name="end"/> wide, and what gives way: the mark and the end beside the lead where the band
    /// holds all three, else the lead gives way (as the clock's tile lets its lead go for its time, [S-6026]) and the mark
    /// keeps the corner, the end in what is left (cut with its ellipsis where it is still wider). A tile without a lead keeps
    /// the corner where its end fits, else the mark stands before its end. No mark: the band as laid.
    /// </summary>
    public static TileMarkPlace MarkPlace(double width, double end, double mark, bool lead)
    {
        if (mark <= 0)
        {
            return new TileMarkPlace(lead, Corner: false);
        }

        var fits = end <= EndRoom(width, lead) - mark + LayoutMath.Tolerance;
        return new TileMarkPlace(lead && fits, Corner: fits || lead);
    }
}

/// <summary>[S-19847] What a tile's head band keeps with its mark: whether the lead is drawn, and whether the mark is in the corner.</summary>
public readonly record struct TileMarkPlace(bool Lead, bool Corner);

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

    /// <summary>[S-18693] The value's line on a tile with a control (WR-68): the texts' second line, under the title.</summary>
    public TileBox Value { get; init; }
}
