using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18643] The column item, designed anew (owner, 2026-12-09, WR-35: "the column items look very bad. they need to be
/// overworked extremely"): a portrait piece on one centred axis whose hero is its lead. In the inset, top down: the lead in a
/// 48 slot (its glyph 40), 8, the value's line (the row item's value block: 16 semibold, its unit regular, a text, or the
/// button), 4, the texts (the title in Body on up to two lines, the subtitle in Caption secondary on the lines the title left,
/// the note in Caption under them), and the bar along the foot across the inset, 12 under the texts. Type sizes differ on
/// purpose (48 glyph, 16 value, 14 title, 12 subtitle). Its height is what the kind's parts take (no empty room at its foot): a
/// part the kind does not draw takes none, one an item has none of keeps its place empty (WR-11). 140 wide; whole cells. Pure.
/// </summary>
public static class ColumnLayout
{
    /// <summary>[S-18643] The column's width: a name of two short words on a line, a value as wide as "88,888.88" whole.</summary>
    public const double Width = 140;

    /// <summary>[S-18643] The lead's slot, the hero.</summary>
    public const double LeadSide = FamilyShape.IconHuge;

    /// <summary>[S-18643] The lead's glyph in its slot.</summary>
    public const double LeadGlyph = FamilyShape.IconHuge - FamilySpace.S2;

    /// <summary>[S-18643] Under the lead.</summary>
    public const double LeadGap = FamilySpace.S2;

    /// <summary>[S-18643] Between the value's line and the texts.</summary>
    public const double Gap = FamilySpace.S1;

    /// <summary>[S-18643] Over the bar at the foot.</summary>
    public const double BarGap = FamilySpace.S3;

    /// <summary>[S-18643] The most lines the title takes before it is cut with its ellipsis.</summary>
    public const int TitleLines = 2;

    /// <summary>[S-18643] The value's line: a Body text, a reading's line (the row item's value), or the action's button.</summary>
    public static double EndLine(ItemShape shape)
        => Math.Max(FamilyType.Body.LineHeight, Math.Max(shape.Reading ? ItemLayout.ValueType.LineHeight : 0, shape.Action ? FamilyShape.Button : 0));

    /// <summary>
    /// [S-18643] The texts' room: the title's two Body lines, a Caption line for the subtitle (it takes a second where the title
    /// keeps to one) and one for the note, each where the kind draws it.
    /// </summary>
    public static double Texts(ItemShape shape)
        => (TitleLines * FamilyType.Body.LineHeight) + (shape.Subtitle ? FamilyType.Caption.LineHeight : 0) + (shape.Note ? FamilyType.Caption.LineHeight : 0);

    /// <summary>[S-18643] The column's natural height for <paramref name="shape"/>'s parts: the inset, the parts it draws, the inset.</summary>
    public static double Natural(ItemShape shape)
        => FamilySpace.Inset
            + (shape.Lead ? LeadSide + LeadGap : 0)
            + (shape.End ? EndLine(shape) + Gap : 0)
            + Texts(shape)
            + (shape.Bar ? BarGap + FamilyShape.Track : 0)
            + FamilySpace.Inset;

    /// <summary>[S-18643] The column on <paramref name="grid"/>: its natural in whole cells.</summary>
    public static (double Width, double Height) Size(ItemShape shape, ItemGrid grid)
        => (ItemSize.Optimal(Width, grid), ItemSize.Optimal(Natural(shape), grid));

    /// <summary>[S-18643] The subtitle's lines under a title of <paramref name="titleLines"/>: two under a one-line title, else one.</summary>
    public static int SubtitleLines(int titleLines) => Math.Clamp(titleLines, 1, TitleLines) == 1 ? 2 : 1;

    /// <summary>
    /// [S-18643] Where each part stands in a column <paramref name="width"/> × <paramref name="height"/> drawing
    /// <paramref name="shape"/>'s parts, its title on <paramref name="titleLines"/> lines and its subtitle on
    /// <paramref name="subtitleLines"/> of the lines it may take (all of them by default): every box across the inset, from the
    /// top, the note right under the subtitle's last line; the bar at the foot, one inset over the column's edge, never over the
    /// texts. A part the kind does not draw has an empty box at its place.
    /// </summary>
    public static ColumnSlots Slots(ItemShape shape, double width, double height, int titleLines, int? subtitleLines = null)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        titleLines = Math.Clamp(titleLines, 1, TitleLines);
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var x = FamilySpace.Inset;
        var y = FamilySpace.Inset;

        var lead = new ColumnBox(x, y, inner, shape.Lead ? LeadSide : 0);
        y += shape.Lead ? LeadSide + LeadGap : 0;
        var end = new ColumnBox(x, y, inner, shape.End ? EndLine(shape) : 0);
        y += shape.End ? EndLine(shape) + Gap : 0;
        var textsTop = y;
        var title = new ColumnBox(x, y, inner, titleLines * FamilyType.Body.LineHeight);
        y += title.Height;
        var allowed = SubtitleLines(titleLines);
        var subtitle = new ColumnBox(x, y, inner, shape.Subtitle ? allowed * FamilyType.Caption.LineHeight : 0);
        y += shape.Subtitle ? Math.Clamp(subtitleLines ?? allowed, 1, allowed) * FamilyType.Caption.LineHeight : 0;
        var note = new ColumnBox(x, y, inner, shape.Note ? FamilyType.Caption.LineHeight : 0);
        var textsBottom = textsTop + Texts(shape);
        var barY = Math.Max(textsBottom + BarGap, height - FamilySpace.Inset - FamilyShape.Track);
        var bar = new ColumnBox(x, barY, inner, shape.Bar ? FamilyShape.Track : 0);
        return new ColumnSlots(lead, end, title, subtitle, note, bar, allowed);
    }
}

/// <summary>[S-18643] A box of a column item, in DIPs from its top-left.</summary>
public readonly record struct ColumnBox(double X, double Y, double Width, double Height)
{
    public double Bottom => Y + Height;
}

/// <summary>[S-18643] A column item's parts' places (<see cref="ColumnLayout.Slots"/>) and the lines its subtitle may take.</summary>
public readonly record struct ColumnSlots(ColumnBox Lead, ColumnBox End, ColumnBox Title, ColumnBox Subtitle, ColumnBox Note, ColumnBox Bar, int SubtitleLines);
