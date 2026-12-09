using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18647] The narrow column item, the column item's thin version (owner, 2026-12-09, WR-35: "there should also be a narrow
/// column design as well"; WR-38: "you can also rotate text if needed"): 40 × 240, a glance that stands beside the column item at
/// its height. From the top, 4 in from each side: the lead (a 32 slot, its glyph 24) upright; 8 under it the title (Body) turned
/// to read from the foot up (<see cref="ColumnLayout.Turn"/>), cut with its ellipsis at the run's top, a standing bar 4 beside
/// it; 8 under the run the foot, where the value stands upright where its line fits the column's width and turned along the foot
/// where it does not (its unit dropped only where even the foot cannot hold it). It leaves out the subtitle and the note (a
/// sentence there would be a word) and draws no unit it cannot hold. One fixed size; a part the kind does not draw gives its
/// room to the title's run. Pure.
/// </summary>
public static class NarrowLayout
{
    /// <summary>[S-18647] The narrow column's width: the lead, the title's turned line and the bar beside it.</summary>
    public const double Width = 40;

    /// <summary>[S-18647] The narrow column's height: the column item's, so the two stand side by side.</summary>
    public const double Height = ColumnLayout.Height;

    /// <summary>[S-18647] In from each side.</summary>
    public const double Side = FamilySpace.S1;

    /// <summary>[S-18647] The lead's slot.</summary>
    public const double LeadSide = FamilyShape.IconLarge;

    /// <summary>[S-18647] The lead's glyph in its slot.</summary>
    public const double LeadGlyph = FamilyShape.IconLarge - FamilySpace.S2;

    /// <summary>[S-18647] Between the lead, the run and the foot.</summary>
    public const double Gap = FamilySpace.S2;

    /// <summary>[S-18647] The foot's length: a turned value as long as "1.2 TB" or "88 %" whole.</summary>
    public const double Foot = 60;

    /// <summary>[S-18647] The room across the column inside its sides: what an upright value must fit.</summary>
    public const double Inner = Width - (2 * Side);

    /// <summary>[S-18647] The narrow column on <paramref name="grid"/>: one size for every kind, in whole cells.</summary>
    public static (double Width, double Height) Size(ItemGrid grid) => (ItemSize.Optimal(Width, grid), ItemSize.Optimal(Height, grid));

    /// <summary>[S-18647] The title's run in a narrow column <paramref name="height"/> tall: between the lead (or the inset) and the foot (or the inset).</summary>
    public static double Run(ItemShape shape, double height)
        => Math.Max(0, height - (2 * FamilySpace.Inset) - (shape.Lead ? LeadSide + Gap : 0) - (shape.End ? Foot + Gap : 0));

    /// <summary>[S-18647] Whether a value line <paramref name="width"/> wide stands upright in a column <paramref name="columnWidth"/> wide.</summary>
    public static bool Upright(double width, double columnWidth = Width)
        => width <= Math.Max(0, columnWidth - (2 * Side)) + LayoutMath.Tolerance;

    /// <summary>
    /// [S-18647] Where each part stands in a narrow column <paramref name="width"/> × <paramref name="height"/> drawing
    /// <paramref name="shape"/>'s parts, its value <paramref name="endTurned"/> or upright: the lead at the top, the title and the
    /// bar along the run, centred as one group on the axis; the value at the foot's foot when upright, along the foot when turned.
    /// No subtitle: it is left out.
    /// </summary>
    public static ColumnSlots Slots(ItemShape shape, double width, double height, bool endTurned)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var inner = Math.Max(0, width - (2 * Side));
        var top = FamilySpace.Inset;
        var foot = Math.Max(top, height - FamilySpace.Inset);

        var lead = new ColumnBox(Side, top, inner, shape.Lead ? LeadSide : 0);
        var line = shape.End ? ColumnLayout.EndLine(shape) : 0;
        var end = endTurned && shape.End
            ? new ColumnBox(Side + Math.Max(0, (inner - line) / 2), Math.Max(top, foot - Foot), line, Math.Min(Foot, foot - top), Turned: true)
            : new ColumnBox(Side, Math.Max(top, foot - line), inner, line);
        var runTop = top + (shape.Lead ? LeadSide + Gap : 0);
        var run = Run(shape, height);
        var title = FamilyType.Body.LineHeight;
        var bar = shape.Bar ? FamilySpace.S1 + FamilyShape.Track : 0;
        var gx = Side + Math.Max(0, (inner - (title + bar)) / 2);
        return new ColumnSlots(
            lead,
            end,
            new ColumnBox(gx, runTop, title, run, Turned: true),
            new ColumnBox(gx + title, runTop, 0, 0, Turned: true),
            new ColumnBox(gx + title + FamilySpace.S1, runTop, shape.Bar ? FamilyShape.Track : 0, shape.Bar ? run : 0));
    }
}
