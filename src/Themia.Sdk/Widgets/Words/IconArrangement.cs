using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21310]..[S-21312] An icon and its name in a box: the glyph in the middle on one of the family's three icon sizes, the name
/// (while it has one) under it, or beside it in a low box. The glyph stops at 48: a larger card is room round it. Pure.
/// </summary>
public static class IconArrangement
{
    /// <summary>[S-21310] A new icon's card, square.</summary>
    public const double NaturalSide = 80;

    /// <summary>[S-21310] The glyph alone, by the box's short side.</summary>
    public static IReadOnlyList<(double Under, double Size)> Sizes { get; } =
        [(50, FamilyShape.Icon), (80, FamilyShape.IconLarge), (double.PositiveInfinity, FamilyShape.IconHuge)];

    /// <summary>[S-21311] The glyph over its name, by the smaller of the box's width and the height the name leaves.</summary>
    public static IReadOnlyList<(double Under, double Size)> OverName { get; } =
        [(40, FamilyShape.Icon), (80, FamilyShape.IconLarge), (double.PositiveInfinity, FamilyShape.IconHuge)];

    /// <summary>[S-21311] The gap between the glyph and the name under it, by the box's short side.</summary>
    public static IReadOnlyList<(double Under, double Gap)> Gaps { get; } = [(70, FamilySpace.S1), (200, FamilySpace.S2), (double.PositiveInfinity, FamilySpace.S3)];

    /// <summary>[S-21312] The least side with the name under the glyph, the height a name stands beside it up to, and the least width for that.</summary>
    public const double Under = 60, Beside = 70, BesideWidth = 80;

    public static WordPlan Arrange(string glyph, string name, double width, double height, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(measure);
        if (!(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        var (w, h) = (WordRules.Cells(width), WordRules.Cells(height));
        return WordRules.Fitted(w, bare: false, measure, side => In(glyph, name, w, h, side, measure));
    }

    private static WordPlan In(string glyph, string name, double w, double h, double side, WordMeasure measure)
    {
        // [S-21311] As the names of the desktop's own icons and of a fence's, whatever the box.
        var step = WordRules.Step(12, false);
        var (wide, inner) = (name.Length > 0 ? measure.Wide(name, step) : 0, w - (2 * side));

        // A named glyph too low for its name under it is the small one, with the name beside it or alone: so the name's coming never shrinks it.
        var low = WordRules.Glyph(h < Under ? FamilyShape.Icon : FamilyShape.IconLarge, w, h);
        if (name.Length > 0 && h < Beside && w >= BesideWidth && low + FamilySpace.GlyphGap + wide <= inner)
        {
            var x = Math.Round((w - low - FamilySpace.GlyphGap - wide) / 2);
            return new WordPlan([new WordPart("name", name, step, WordTone.Primary, x + low + FamilySpace.GlyphGap, Math.Round((h - step.LineHeight) / 2), wide, step.LineHeight)])
            {
                Glyph = new WordGlyph(glyph, low, x, Math.Round((h - low) / 2)),
            };
        }

        if (name.Length > 0 && w >= Under && h >= Under)
        {
            var gap = Of(Gaps, Math.Min(w, h));
            var size = Of(OverName, Math.Min(w, h - step.LineHeight - gap));
            var y = Math.Round((h - size - gap - step.LineHeight) / 2);
            return new WordPlan([new WordPart("name", WordRules.OneLine(name, step, inner, measure), step, WordTone.Primary, side, y + size + gap, inner, step.LineHeight) { Align = ContentAlign.Center }])
            {
                Glyph = new WordGlyph(glyph, size, Math.Round((w - size) / 2), y),
                LeftOut = wide > inner,
            };
        }

        var alone = WordRules.Glyph(name.Length > 0 && h < Under ? FamilyShape.Icon : Of(Sizes, Math.Min(w, h)), w, h);
        return new WordPlan([]) { Glyph = new WordGlyph(glyph, alone, Math.Round((w - alone) / 2), Math.Round((h - alone) / 2)), LeftOut = name.Length > 0 };
    }

    private static double Of(IReadOnlyList<(double Under, double Size)> table, double side) => table.First(t => side < t.Under).Size;
}
