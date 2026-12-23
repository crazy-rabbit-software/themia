using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-22481] The key of a list's graph of two values (owner, 2026-12-22: "the disk graph should show the read and write in differnet shades for
/// example so that you can actually see them"): a square in each series' shade before its word, "■ Read ■ Write", then the span. A graph of one
/// value has none.
/// </summary>
/// <param name="First">The word of the series in the graph's own colour (<see cref="ChartModel.Series"/>).</param>
/// <param name="Second">The word of the one in its second shade (<see cref="ChartModel.Second"/> of a <see cref="ChartModel.Pair"/>, <see cref="FamilyShape.SecondShade"/>).</param>
/// <param name="Span">The time both show ("1 hour"); empty for none.</param>
public sealed record ListGraphKey(string First, string Second, string Span = "")
{
    /// <summary>A square's side, its gap to its word, and the gap between the parts.</summary>
    public const double Square = FamilySpace.S2, WordGap = FamilySpace.S1, PartGap = FamilySpace.ColumnGap;

    /// <summary>The width of the whole key on the line's step.</summary>
    public double Wide(ItemMeasure measure)
        => (2 * (Square + WordGap)) + PartGap + measure.Wide(First, FamilyType.Caption) + measure.Wide(Second, FamilyType.Caption)
            + (string.IsNullOrEmpty(Span) ? 0 : PartGap + measure.Wide(Span, FamilyType.Caption));

    /// <summary>
    /// Whether the key stands in a graph <paramref name="width"/> wide, whole between the insets beside <paramref name="peak"/>, which is never
    /// cut; else the line says its words without it.
    /// </summary>
    public bool Stands(double width, string peak, ItemMeasure measure)
        => Wide(measure) + PartGap + (string.IsNullOrEmpty(peak) ? 0 : measure.Wide(peak, FamilyType.Caption)) <= width - (2 * FamilySpace.Inset) + LayoutMath.Tolerance;
}
