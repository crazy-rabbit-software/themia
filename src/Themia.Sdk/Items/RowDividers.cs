using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-2139] [S-20495] The one rule of the design's row dividers (<see cref="FamilyLook.Rows"/>), whatever draws the rows (the item
/// base's list, the kit's rows, a file list): which row has one over it, and from where to where it runs. A divider stands inside
/// its row's own box at the top edge, so no height or size ever follows it. Pure.
/// </summary>
public static class RowDividers
{
    /// <summary>
    /// Whether a list drawn in <paramref name="style"/> on <paramref name="ground"/> has rows that touch: a List of any density and a
    /// Table. A Grid's and a Horizontal list's items are no rows, and items standing apart, each on a card of its own
    /// (<see cref="ItemLayout.Apart"/>), have nothing to part.
    /// </summary>
    public static bool Between(ItemStyle style, WidgetGround ground)
        => (ItemDensities.IsRow(style) || style == ItemStyle.Table || ItemShares.Rows(style)) && !ItemLayout.Apart(style, ground);

    /// <summary>Whether the item standing in <paramref name="box"/> of <paramref name="lay"/> follows a shown row: every one but the first line's and one right under a heading or a quiet line ([S-21615]), in each column.</summary>
    public static bool Over(ItemPlace box, ItemLay lay, WidgetGround ground)
    {
        ArgumentNullException.ThrowIfNull(lay);
        return box.Y > lay.Header + LayoutMath.Tolerance && !lay.Across && Between(lay.Style, ground)
            && !lay.Between.Any(l => Math.Abs(l.Y + l.Height - box.Y) < LayoutMath.Tolerance);
    }

    /// <summary>
    /// How far a divider stands in from its row's start and end edges: a Hairline from inset to inset, an Inset one from the row's
    /// text (<paramref name="text"/>, from the row's start edge) to the inset. Null: <paramref name="rows"/> draws none.
    /// </summary>
    public static (double Start, double End)? Ends(RowDivider rows, double text) => rows switch
    {
        RowDivider.Hairline => (FamilySpace.Inset, FamilySpace.Inset),
        RowDivider.Inset => (Math.Max(FamilySpace.Inset, text), FamilySpace.Inset),
        _ => null,
    };

    /// <summary>Where a row's text starts, from its start edge: past its inset, and past a lead of <paramref name="lead"/> (0: none) and the gap after it.</summary>
    public static double TextStart(double lead) => FamilySpace.Inset + (lead > 0 ? lead + FamilySpace.GlyphGap : 0);

    /// <summary>
    /// Whether a widget of <paramref name="config"/> lists rows that a divider parts, its items <paramref name="apart"/> or not: a
    /// fence's rows are the desktop's icons, each a thing of its own, and take none; a list by its kind; a kit list always.
    /// </summary>
    public static bool Lists(WidgetConfig config, bool apart) => !apart && config switch
    {
        IHoldsDesktopItems => false,
        IListLayout list => list.ListKind is { } kind && Between(kind, WidgetGround.Card),
        IKitRows => true,
        _ => false,
    };
}
