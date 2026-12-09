using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18643] The column item, the row item stood upright (owner, 2026-12-09, WR-38: "none of these. the column items are more like
/// tiles, they almost have an aspect ratio of 1 to 1. this should obviously not be. you can also rotate text if needed.
/// redesign"): a tall, narrow column, 80 × 240 (the row item's 300 × 60 turned on its end). In the inset, top down: the row
/// item's lead (its 36 slot, upright, centred); 8 under it the texts' run, the title (Body) and beside it the subtitle (Caption,
/// secondary, the note after it on its line as in the row), both turned to read from the foot up (<see cref="Turn"/>) and cut
/// with their ellipsis at the run's top; beside them a standing bar as long as the run, filling from its foot; 8 under the run
/// the value's line upright at the foot (the row item's value block, a text or the button), centred. The texts and the bar stand
/// centred on the column's axis as one group. One fixed size for every kind (a column in a Row list stands beside its
/// neighbours, all one size): a part the kind does not draw gives its room to the run (no lead: the run starts at the inset; no
/// end: it reaches the inset at the foot), a shorter name leaves its room at the run's top, in the middle of the column. Pure.
/// </summary>
public static class ColumnLayout
{
    /// <summary>[S-18643] The column's width: the row lead, a value as wide as "100 %" upright, the two turned lines and the bar.</summary>
    public const double Width = 80;

    /// <summary>[S-18643] The column's height: a name of about twenty letters along the run between the lead and the value.</summary>
    public const double Height = 240;

    /// <summary>
    /// [S-18643] The one reading direction of every turned text of the bases: a quarter turn counter-clockwise, so a line reads
    /// from the foot up, its start at the foot, as a chart's axis title.
    /// </summary>
    public const double Turn = -90;

    /// <summary>[S-18643] The lead's slot: the row item's.</summary>
    public static double LeadSide => ItemLayout.LeadSide(ItemDensity.Regular);

    /// <summary>[S-18643] The lead's glyph in its slot: the row item's.</summary>
    public static double LeadGlyph => ItemLayout.LeadGlyph(ItemDensity.Regular);

    /// <summary>[S-18643] Between the lead, the run and the value; between the texts and the bar.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>[S-18643] The value's line: a Body text, a reading's line (the row item's value), or the action's button.</summary>
    public static double EndLine(ItemShape shape)
        => Math.Max(FamilyType.Body.LineHeight, Math.Max(shape.Reading ? ItemLayout.ValueType.LineHeight : 0, shape.Action ? FamilyShape.Button : 0));

    /// <summary>[S-18643] The column on <paramref name="grid"/>: one size for every kind, in whole cells.</summary>
    public static (double Width, double Height) Size(ItemGrid grid) => (ItemSize.Optimal(Width, grid), ItemSize.Optimal(Height, grid));

    /// <summary>
    /// [S-18643] The turned texts' run in a column <paramref name="height"/> tall drawing <paramref name="shape"/>'s parts: from
    /// under the lead (or the inset) to over the value (or the inset); the length a turned line has before its ellipsis.
    /// </summary>
    public static double Run(ItemShape shape, double height)
        => Math.Max(0, height - (2 * FamilySpace.Inset) - (shape.Lead ? LeadSide + Gap : 0) - (shape.End ? EndLine(shape) + Gap : 0));

    /// <summary>
    /// [S-18643] Where each part stands in a column <paramref name="width"/> × <paramref name="height"/> drawing
    /// <paramref name="shape"/>'s parts: the lead and the value upright across the inset, at its top and its foot; the title, the
    /// subtitle and the bar standing along the run, centred as one group on the column's axis (a turned box is its drawn box,
    /// tall and narrow). A part the kind does not draw has an empty box; the note rides the subtitle's line.
    /// </summary>
    public static ColumnSlots Slots(ItemShape shape, double width, double height)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var inner = Math.Max(0, width - (2 * FamilySpace.Inset));
        var x = FamilySpace.Inset;
        var top = FamilySpace.Inset;

        var lead = new ColumnBox(x, top, inner, shape.Lead ? LeadSide : 0);
        var endLine = shape.End ? EndLine(shape) : 0;
        var end = new ColumnBox(x, Math.Max(top, height - FamilySpace.Inset - endLine), inner, endLine);
        var runTop = top + (shape.Lead ? LeadSide + Gap : 0);
        var run = Run(shape, height);

        // The group across: the title's line, the subtitle's (with the note) and the bar, centred on the axis.
        var title = FamilyType.Body.LineHeight;
        var subtitle = shape.Subtitle || shape.Note ? FamilyType.Caption.LineHeight : 0;
        var bar = shape.Bar ? Gap + FamilyShape.Track : 0;
        var gx = x + Math.Max(0, (inner - (title + subtitle + bar)) / 2);
        return new ColumnSlots(
            lead,
            end,
            new ColumnBox(gx, runTop, title, run, Turned: true),
            new ColumnBox(gx + title, runTop, subtitle, subtitle > 0 ? run : 0, Turned: true),
            new ColumnBox(gx + title + subtitle + Gap, runTop, shape.Bar ? FamilyShape.Track : 0, shape.Bar ? run : 0));
    }
}

/// <summary>
/// [S-18643] [S-18647] A box of a column item, in DIPs from its top-left: what it covers as drawn. A <paramref name="Turned"/>
/// box holds a line turned by <see cref="ColumnLayout.Turn"/>: its height is the line's length, its width the line's height.
/// </summary>
public readonly record struct ColumnBox(double X, double Y, double Width, double Height, bool Turned = false)
{
    public double Bottom => Y + Height;

    public double Right => X + Width;

    /// <summary>The length a text has along its line in the box: its height when turned, else its width.</summary>
    public double Length => Turned ? Height : Width;
}

/// <summary>[S-18643] [S-18647] A column item's parts' places (<see cref="ColumnLayout.Slots"/>, <see cref="NarrowLayout.Slots"/>).</summary>
public readonly record struct ColumnSlots(ColumnBox Lead, ColumnBox End, ColumnBox Title, ColumnBox Subtitle, ColumnBox Bar);
