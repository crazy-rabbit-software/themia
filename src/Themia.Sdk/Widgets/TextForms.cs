using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20761] How a text face stands in its card.</summary>
public enum TextShape
{
    /// <summary>The whole text, wrapped to the card.</summary>
    Upright,

    /// <summary>The whole text turned a quarter, read from the top down as on a book's spine: a column its words are too wide for.</summary>
    Turned,

    /// <summary>As much of the text as stands in the card at the legibility floor, cut at a word.</summary>
    Cut,

    /// <summary><see cref="Cut"/>, turned a quarter.</summary>
    CutTurned,

    /// <summary>The widget's glyph: a card no text is read in.</summary>
    Glyph,
}

/// <summary>[S-20761] A text face's form: its shape and which of the face's parts it draws beside the text.</summary>
public readonly record struct TextForm(TextShape Shape, bool Mark = false, bool Under = false, bool Lead = false)
{
    /// <summary>Whether its lines run from the card's top down.</summary>
    public bool Turned => Shape is TextShape.Turned or TextShape.CutTurned;

    /// <summary>Whether the text is cut.</summary>
    public bool Cuts => Shape is TextShape.Cut or TextShape.CutTurned;
}

/// <summary>
/// [S-20761] What a text face has to stand in a card, at its own size: its steps, the parts it has, its longest word and its whole
/// line, the width its own card sets it at, and its block measured with the lines set at a width.
/// </summary>
/// <param name="Step">The text's step.</param>
/// <param name="Under">The line under's size (0: the face has none).</param>
/// <param name="Mark">Whether the face has a mark over its text.</param>
/// <param name="Least">Its longest word's width.</param>
/// <param name="Whole">Its width on one line.</param>
/// <param name="Block">The block's own width and its ink's height for a form, its text's lines set at a width.</param>
public sealed record TextMeasure(TypeStep Step, double Under, bool Mark, double Least, double Whole, Func<TextForm, double, (double Width, double Height)> Block)
{
    /// <summary>The width its own card sets its lines at, kept while the text is about as large there; 0: one line.</summary>
    public double Held { get; init; }

    /// <summary>[S-20611] Whether it stands on a transparent card, which takes its inset back.</summary>
    public bool Bare { get; init; }

    /// <summary>The share of the largest size at which <see cref="Held"/> is kept.</summary>
    public double Hold { get; init; } = TextForms.Hold;

    /// <summary>Room the face keeps over and under its text beyond the inset, which scales with it (the Header's strip).</summary>
    public double Pad { get; init; }

    /// <summary>
    /// [S-20766] The face's own card, where it is one of several parts (a quote with its author, a title with its caption); zero:
    /// a line alone, which shrinks and wraps.
    /// </summary>
    public (double Width, double Height) Natural { get; init; }

    /// <summary>The lead glyph's room before the text (0: the face has none).</summary>
    public double Lead { get; init; }

    /// <summary>The size of the face's glyph, its lead or its mark (0: it has neither).</summary>
    public double Glyph { get; init; }
}

/// <summary>[S-20761] A text face as its card holds it: its form, the width its lines are set at and the scale they are drawn at, the most lines where it is cut (0: all), and its insets along and across its lines.</summary>
public readonly record struct TextPlan(TextForm Form, double Set, double Scale, int Lines, double Along, double Across);

/// <summary>
/// [S-20761] A text face's forms (WR-156, WR-157), over <see cref="FormFit"/>. The person's words are the one thing: the whole text
/// wraps to the card and its type fills it (<see cref="TextFill"/>), the mark or the lead glyph leaving first and the line under second; in
/// a column its words are too wide for it is turned; only where it would stand under the legibility floor is it cut, at a word;
/// a card no word is read in shows the widget's glyph. Pure.
/// </summary>
public static class TextForms
{
    /// <summary>The least run of a cut text worth showing, drawn: a few letters and the ellipsis.</summary>
    public const double CutLeast = 30;

    /// <summary>The share of the largest size at which a text keeps its own card's lines: with more to gain it is set anew, so a large card is filled.</summary>
    public const double Hold = 0.9;

    /// <summary>In a card narrower than this a turned text is taken over an upright one where it stands at least <see cref="TurnGain"/> times as large; a wider one turns only a text it cannot hold upright.</summary>
    public const double TurnWithin = 48;

    /// <summary>How much larger a turned text has to be (<see cref="TurnWithin"/>): it is slower to read.</summary>
    public const double TurnGain = 2;

    /// <summary>The plan for <paramref name="text"/> in a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static TextPlan Fit(TextMeasure text, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Natural.Width > 0 && width + LayoutMath.Tolerance >= text.Natural.Width && height + LayoutMath.Tolerance >= text.Natural.Height)
        {
            return Whole(text, width, height);
        }

        var forms = new List<(TextForm Form, TextSet Set, FormNeed Need)>();
        foreach (var turned in height > width ? new[] { false, true } : [false])
        {
            foreach (var under in text.Under > 0 ? new[] { true, false } : [false])
            {
                foreach (var ornament in text.Mark || text.Lead > 0 ? new[] { true, false } : [false])
                {
                    var form = new TextForm(turned ? TextShape.Turned : TextShape.Upright, ornament && text.Mark, under, ornament && text.Lead > 0);
                    var (along, across) = turned ? (height, width) : (width, height);
                    (double Width, double Height) Padded(double at)
                    {
                        var (wide, tall) = text.Block(form, at);
                        return (wide, tall + (2 * text.Pad));
                    }

                    var set = TextFill.Fit(along - (2 * FamilySpace.InsetAt(along)), across - (2 * FamilySpace.InsetAt(across)), text.Least, text.Whole, Padded, text.Held > 0 ? text.Held : text.Whole, text.Hold);
                    var (w, h) = Padded(set.Width);
                    var detail = (turned && width >= TurnWithin ? 2 : 6) + (under ? 2 : 0) + (ornament ? 1 : 0);
                    var smallest = under ? Math.Min(text.Under, text.Step.FontSize) : text.Step.FontSize;
                    forms.Add((form, set, new FormNeed(detail, turned ? h : w, turned ? w : h, smallest, ornament ? text.Glyph : 0) { Reads = text.Step.FontSize / (turned ? TurnGain : 1) }));
                }
            }
        }

        // Cut: at the floor whatever the card, so its need is a line (its capitals over a descender) and a few letters there.
        var floor = ScaleFloor.Least(text.Step.FontSize);
        var line = text.Step.FontSize;
        forms.Add((new TextForm(TextShape.Cut), default, new FormNeed(1, CutLeast / floor, line, line)));
        forms.Add((new TextForm(TextShape.CutTurned), default, new FormNeed(1, line, CutLeast / floor, line)));
        forms.Add((new TextForm(TextShape.Glyph), default, new FormNeed(0, line, line, 0) { Centred = !text.Bare }));

        var chosen = FormFit.Fit([.. forms.Select(f => f.Need)], width, height);
        var (picked, lines, need) = forms[chosen.Index];
        var (insetX, insetY) = (need.InsetAt(width), need.InsetAt(height));
        var (runs, stands) = picked.Turned ? (insetY, insetX) : (insetX, insetY);
        if (!picked.Cuts)
        {
            return new TextPlan(picked, lines.Width, chosen.Scale, 0, runs, stands + (text.Pad * chosen.Scale));
        }

        var (run, stand) = picked.Turned ? (height, width) : (width, height);
        var most = 1 + (int)Math.Floor(Math.Max(0, ((stand - (2 * stands)) / floor) - line) / text.Step.LineHeight);
        return new TextPlan(picked, Math.Max(1, ((run - (2 * runs)) / floor)), floor, most, runs, stands);
    }

    /// <summary>The least of its own size a text in its own card counts as whole at: under it the measured lines are wider than the family's advances said.</summary>
    private const double WholeLeast = 0.97;

    /// <summary>
    /// [S-20766] A card at least as large as the face's own: every part it has, none smaller than there. A text too long for that is
    /// cut at a word at its own size, in as many lines as the card holds between its mark and its line under.
    /// </summary>
    private static TextPlan Whole(TextMeasure text, double width, double height)
    {
        var form = new TextForm(TextShape.Upright, text.Mark, text.Under > 0, text.Lead > 0);
        var (x, y) = (FamilySpace.InsetAt(width), FamilySpace.InsetAt(height));
        var (across, down) = (width - (2 * x), height - (2 * y));
        var set = TextFill.Fit(across, down, text.Least, text.Whole, at => text.Block(form, at) is var (wide, tall) ? (wide, tall + (2 * text.Pad)) : default, text.Held > 0 ? text.Held : text.Whole, text.Hold);
        if (set.Scale >= WholeLeast)
        {
            return new TextPlan(form, set.Width, set.Scale, 0, x, y + (text.Pad * set.Scale));
        }

        var one = text.Block(form, text.Whole).Height + (2 * text.Pad);
        var lines = 1 + (int)Math.Floor(Math.Max(0, down - one + LayoutMath.Tolerance) / text.Step.LineHeight);
        return new TextPlan(form with { Shape = TextShape.Cut }, Math.Max(1, across - text.Lead), 1, lines, x, y + text.Pad);
    }
}
