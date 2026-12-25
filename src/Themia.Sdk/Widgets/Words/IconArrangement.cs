using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21310]..[S-21312] An icon and its name in a box: the glyph fills the box but for the inset, in its middle; the name (while it has
/// one) stands under it, or beside it in a low box. Pure.
/// </summary>
public static class IconArrangement
{
    /// <summary>[S-21310] A new icon's card, square.</summary>
    public const double NaturalSide = 80;

    /// <summary>[S-21311] The gap between the glyph and the name under it.</summary>
    public const double Gap = 6;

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

    /// <summary>
    /// [S-21310] What a glyph keeps to the edges of a box this short: the cards' 8 under 100 and 12 over it, a fifth of a tiny one. Between them it
    /// grows half as fast as the box, so a larger box never draws a smaller glyph.
    /// </summary>
    public static double Inset(double side) => side < 100
        ? Math.Clamp(Math.Round(side / 5), FamilySpace.LeastInset, FamilySpace.S2)
        : Math.Min(FamilySpace.Inset, FamilySpace.S2 + Math.Floor((side - 100) / 2));

    private static WordPlan In(string glyph, string name, double w, double h, double side, WordMeasure measure)
    {
        // [S-21311] As the names of the desktop's own icons and of a fence's, whatever the box.
        var step = WordRules.Step(12, false);
        var (wide, inner) = (name.Length > 0 ? measure.Wide(name, step) : 0, w - (2 * side));
        var alone = Fill(Math.Min(w, h));

        // A named glyph too low for its name under it stands beside it or alone, no larger than there: so the name's coming under it never shrinks it.
        var low = Math.Min(alone, NamedLeast);
        if (name.Length > 0 && h < Beside && w >= BesideWidth && NamedLeast + FamilySpace.GlyphGap + wide <= inner)
        {
            var x = Math.Round((w - low - FamilySpace.GlyphGap - wide) / 2);
            return new WordPlan([new WordPart("name", name, step, WordTone.Primary, x + low + FamilySpace.GlyphGap, Math.Round((h - step.LineHeight) / 2), wide, step.LineHeight)])
            {
                Glyph = new WordGlyph(glyph, low, x, Math.Round((h - low) / 2)),
            };
        }

        if (name.Length > 0 && w >= Under && h >= Under)
        {
            var room = h - Inset(h) - Gap - step.LineHeight - FamilySpace.S2;
            var size = Math.Max(NamedLeast, Math.Min(w - (2 * Inset(w)), room));
            var y = Math.Round((h - size - Gap - step.LineHeight) / 2);
            return new WordPlan([new WordPart("name", WordRules.OneLine(name, step, inner, measure), step, WordTone.Primary, side, y + size + Gap, inner, step.LineHeight) { Align = ContentAlign.Center }])
            {
                Glyph = new WordGlyph(glyph, size, Math.Round((w - size) / 2), y),
                LeftOut = wide > inner,
            };
        }

        var only = name.Length > 0 ? low : alone;
        return new WordPlan([]) { Glyph = new WordGlyph(glyph, only, Math.Round((w - only) / 2), Math.Round((h - only) / 2)), LeftOut = name.Length > 0 };
    }

    /// <summary>The glyph with its name under it in the least box that has both.</summary>
    private const double NamedLeast = 24;

    private static double Fill(double side) => Math.Max(1, Math.Floor(side - (2 * Inset(side))));
}
