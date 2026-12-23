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

    /// <summary>[S-21311] The name under the glyph by the box's short side: its step and its gap.</summary>
    public static IReadOnlyList<(double Under, double Size, double Gap)> Names { get; } =
        [(70, 12, FamilySpace.S1), (200, 14, FamilySpace.S2), (double.PositiveInfinity, 20, FamilySpace.S3)];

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
        var side = WordRules.Side(w, h);
        if (name.Length > 0 && h < Beside && w >= BesideWidth)
        {
            // Too low for the name under it: a smaller glyph beside its name, then a smaller name, rather than a glyph alone.
            var least = (FamilyShape.Icon, 12.0, FamilySpace.S1);
            (double Glyph, double Name, double Gap)[] forms = h < 30 ? [least]
                : h < Under ? [(Of(Sizes, h), 14, FamilySpace.S2), (FamilyShape.Icon, 14, FamilySpace.S2), least]
                : [(Of(Sizes, h), 14, FamilySpace.S2)];
            foreach (var (size, text, gap) in forms)
            {
                var step = WordRules.Step(text, false);
                var wide = measure.Wide(name, step);
                if (size + gap + wide > w - (2 * WordRules.Side(w, 0)))
                {
                    continue;
                }

                var x = Math.Round((w - size - gap - wide) / 2);
                return new WordPlan([new WordPart("name", name, step, WordTone.Primary, x + size + gap, Math.Round((h - step.LineHeight) / 2), wide, step.LineHeight)])
                {
                    Glyph = new WordGlyph(glyph, size, x, Math.Round((h - size) / 2)),
                };
            }
        }

        if (name.Length > 0 && w >= Under && h >= Under)
        {
            // The box's own step sizes the glyph; a longer name takes the largest smaller one it stands whole on.
            var (_, most, gap) = Names.First(n => Math.Min(w, h) < n.Under);
            var size = Of(OverName, Math.Min(w, h - WordRules.Line(most) - gap));
            var step = Names.Select(n => n.Size).Where(s => s <= most).Reverse().Select(s => WordRules.Step(s, false))
                .Where(s => measure.Wide(name, s) <= w - (2 * side)).DefaultIfEmpty(WordRules.Step(12, false)).First();
            var y = Math.Round((h - size - gap - step.LineHeight) / 2);
            return new WordPlan([new WordPart("name", name, step, WordTone.Primary, side, y + size + gap, w - (2 * side), step.LineHeight) { Align = ContentAlign.Center }])
            {
                Glyph = new WordGlyph(glyph, size, Math.Round((w - size) / 2), y),
                LeftOut = measure.Wide(name, step) > w - (2 * side),
            };
        }

        var alone = Of(Sizes, Math.Min(w, h));
        return new WordPlan([]) { Glyph = new WordGlyph(glyph, alone, Math.Round((w - alone) / 2), Math.Round((h - alone) / 2)), LeftOut = name.Length > 0 };
    }

    private static double Of(IReadOnlyList<(double Under, double Size)> table, double side) => table.First(t => side < t.Under).Size;
}
