using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20761] How a text face stands in its card.</summary>
public enum TextShape
{
    /// <summary>The whole text, wrapped to the card.</summary>
    Upright,

    /// <summary>The whole text on one line, turned a quarter, read from the top down as on a book's spine: a column its words are too wide for.</summary>
    Turned,

    /// <summary>As much of the text as stands in the card, cut at a word.</summary>
    Cut,

    /// <summary>One line of it turned a quarter and cut: a column its first word is too wide for.</summary>
    CutTurned,

    /// <summary>The widget's glyph: a card no word stands in.</summary>
    Glyph,
}

/// <summary>[S-20761] A text face's form: its shape and which of the face's parts it draws beside the text; <paramref name="Over"/>: the lead stands over the text, not before it.</summary>
public readonly record struct TextForm(TextShape Shape, bool Mark = false, bool Under = false, bool Lead = false, bool Over = false)
{
    /// <summary>Whether its line runs from the card's top down.</summary>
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

    /// <summary>The width of its first word, with the ellipsis after it where it has more; 0: <see cref="Least"/>.</summary>
    public double First { get; init; }

    /// <summary>The line under's width on one line (0: the face has none).</summary>
    public double UnderWhole { get; init; }

    /// <summary>Room the face keeps over and under its text beyond the inset, which scales with it (the Header's strip).</summary>
    public double Pad { get; init; }

    /// <summary>[S-20766] The face's own card, where it has parts beside its text; zero: a text alone, which shrinks and wraps.</summary>
    public (double Width, double Height) Natural { get; init; }

    /// <summary>[S-20766] In its own card a text too long for its size there shrinks and wraps (a title), in place of being cut at it (a quote).</summary>
    public bool Shrinks { get; init; }

    /// <summary>The lead glyph's room before the text (0: the face has none).</summary>
    public double Lead { get; init; }

    /// <summary>The size of the face's glyph, its lead or its mark (0: it has neither).</summary>
    public double Glyph { get; init; }

    /// <summary>The card's inset along an axis: the family's, or none on a Transparent ground ([S-20768]).</summary>
    public Func<double, double> Inset { get; init; } = FamilySpace.InsetAt;
}

/// <summary>[S-20761] A text face as its card holds it: its form, the width its lines are set at and the scale they are drawn at, the most lines where it is cut (0: all), and its insets along and across its lines.</summary>
public readonly record struct TextPlan(TextForm Form, double Set, double Scale, int Lines, double Along, double Across);

/// <summary>
/// [S-20761] A text face's forms (WR-156, WR-157). The person's words are the one thing: the whole text wraps to the card and its
/// type fills it (<see cref="TextFill"/>); only where it would stand under the legibility floor is it cut, at a word; a card no word
/// stands in shows the widget's glyph. [S-20767] Growing takes nothing away: the line under joins from the size every part is legible
/// at beside a text of <see cref="Joined"/>, the mark or the lead with it or after it, and a card without them holds its text to the
/// size it has where they join. A text is turned as one line only, in a column narrower than <see cref="TurnWithin"/>. Pure.
/// </summary>
public static class TextForms
{
    /// <summary>The share of the largest size at which a text keeps its own card's lines: with more to gain it is set anew, so a card is filled.</summary>
    public const double Hold = 0.97;

    /// <summary>The text's size from which its other parts join it.</summary>
    public const double Joined = 14;

    /// <summary>A card narrower than this may turn its text; a wider one never does.</summary>
    public const double TurnWithin = 48;

    /// <summary>How much larger a turned text has to be than the upright one: it is slower to read.</summary>
    public const double TurnGain = 2;

    /// <summary>[S-20766] The lines a text too long for its own card keeps at its size in a smaller one, before it shrinks.</summary>
    public const int KeptLines = 2;

    /// <summary>The least of its own size a text in its own card counts as whole at: under it the measured lines are wider than the family's advances said.</summary>
    private const double WholeLeast = 0.97;

    /// <summary>A grid cell, and how readily a card within one of a face's own keeps its lines.</summary>
    private const double Cell = 10, OwnHold = 0.7;

    /// <summary>The plan for <paramref name="text"/> in a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static TextPlan Fit(TextMeasure text, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(text);
        var (nw, nh) = text.Natural;
        var floor = ScaleFloor.Least(text.Step.FontSize);
        var full = new TextForm(TextShape.Upright, text.Mark, text.Under > 0, text.Lead > 0);
        var bare = new TextForm(TextShape.Upright);
        if (nw > 0 && width + LayoutMath.Tolerance >= nw && height + LayoutMath.Tolerance >= nh)
        {
            return Own(text, full, width, height);
        }

        // [S-20766] A text its own card cuts keeps its size in a smaller one, cut, while two of its lines stand there.
        var cut = nw > 0 && !text.Shrinks && Set(text, full, nw, nh).Scale < WholeLeast;
        var join = Math.Max(Math.Min(1, Joined / text.Step.FontSize), Math.Max(text.Under > 0 ? ScaleFloor.Least(text.Under) : 0, text.Glyph > 0 ? ScaleFloor.Glyph / text.Glyph : 0));
        var most = cut ? 1 : double.PositiveInfinity;
        var ornament = full.Mark || full.Lead;
        if (full != bare)
        {
            // Its own card is a corner too: what the full form has there, no smaller card passes.
            var own = nw > 0 && !cut ? Own(text, full, Math.Max(width, nw), Math.Max(height, nh)).Scale : double.PositiveInfinity;
            var whole = Best(text, full, width, height, cut);
            whole = whole with { Scale = Math.Min(whole.Scale, own) };
            if (whole.Scale >= (cut && ornament ? 1 : join) - 0.001)
            {
                return whole;
            }

            most = Math.Min(most, Math.Min(own, cut ? 1 : join));

            if (full.Under && ornament)
            {
                var under = Best(text, bare with { Under = true }, width, height, cut);
                if (under.Scale >= join - 0.001)
                {
                    return under with { Scale = Math.Min(under.Scale, most) };
                }
            }

            most = Math.Min(most, join);
        }

        var upright = Best(text, bare, width, height, cut);
        var (x, y) = (text.Inset(width), text.Inset(height));
        var first = text.First > 0 ? text.First : text.Least;
        if (width < TurnWithin && height > width)
        {
            var line = text.Block(bare, text.Whole);
            var turned = Math.Min((height - (2 * y)) / line.Width, (width - (2 * x)) / line.Height);
            if (turned >= floor && (upright.Scale < floor - 0.001 || turned >= TurnGain * upright.Scale))
            {
                return new TextPlan(bare with { Shape = TextShape.Turned }, text.Whole, turned, 0, y, x);
            }
        }

        if (upright.Scale >= floor - 0.001)
        {
            return upright with { Scale = Math.Min(upright.Scale, Math.Max(floor, most)) };
        }

        // The room a title keeps over and under itself goes before its words do.
        if (text.Pad > 0 && Set(text with { Pad = 0 }, bare, width, height).Scale >= floor - 0.001)
        {
            return Set(text with { Pad = 0 }, bare, width, height) with { Scale = floor };
        }

        // At the floor, cut: where its first word stands, or a few letters of one too long for any card like this.
        var tall = text.Step.FontSize * LineInk.FaceCap * floor;
        var (across, down) = (width - (2 * x), height - (2 * y));
        var letters = Math.Min(first, LongWord * text.Step.FontSize) * floor;
        if (across >= letters && down >= tall)
        {
            return Cut(text, bare, width, height, floor);
        }

        return width < TurnWithin && height > width && down >= letters && across >= tall
            ? new TextPlan(bare with { Shape = TextShape.CutTurned }, down / floor, floor, 1, y, x)
            : new TextPlan(new TextForm(TextShape.Glyph), 1, floor, 0, x, y);
    }

    /// <summary>The letters of a word longer than its card that say something of it, in ems with the ellipsis: about five.</summary>
    private const double LongWord = 3.6;

    /// <summary>
    /// [S-20766] A card at least as large as the face's own: every part it has, none smaller than there. A text too long for that is
    /// cut at a word at its own size, in as many lines as the card holds between its mark and its line under; a title shrinks and wraps.
    /// </summary>
    private static TextPlan Own(TextMeasure text, TextForm full, double width, double height)
    {
        // The card it comes in is drawn as it always was; from a cell more on its lines are set anew.
        var own = width <= text.Natural.Width + Cell && height <= text.Natural.Height + Cell;
        var plan = Best(text, full, width, height, cut: false, own ? OwnHold : Hold);
        var floor = Math.Max(ScaleFloor.Least(text.Step.FontSize), text.Glyph > 0 ? Math.Min(1, ScaleFloor.Glyph / text.Glyph) : 0);
        var kept = text.Shrinks ? floor : Kept(text, full);
        var whole = text.Shrinks ? floor : Set(text, full, text.Natural.Width, text.Natural.Height, OwnHold).Scale >= WholeLeast ? WholeLeast : WholeLeast * kept;
        return plan.Scale >= whole ? plan : Cut(text, full, width, height, kept);
    }

    /// <summary>The size a text its own card cuts is drawn at there and in every larger one: the whole lines that card holds fill its height.</summary>
    private static double Kept(TextMeasure text, TextForm full)
    {
        var room = text.Natural.Height - (2 * text.Inset(text.Natural.Height));
        var one = One(text, full);
        return Math.Max(1, room / (one + (Math.Floor(Math.Max(0, room - one + LayoutMath.Tolerance) / text.Step.LineHeight) * text.Step.LineHeight)));
    }

    /// <summary>
    /// The largest <paramref name="form"/> stands in the card: whole, its lead before the text or over it; or, for a text
    /// <paramref name="cut"/> in its own card, cut in the lines it keeps, at most at its own size.
    /// </summary>
    private static TextPlan Best(TextMeasure text, TextForm form, double width, double height, bool cut, double hold = Hold)
    {
        var best = Set(text, form, width, height, hold);
        if (form.Lead && Set(text, form with { Over = true }, width, height) is var over && over.Scale > best.Scale + 0.001)
        {
            best = over;
        }

        if (cut)
        {
            var (across, down) = (width - (2 * text.Inset(width)), height - (2 * text.Inset(height)));
            var tall = One(text, form) + ((KeptLines - 1) * text.Step.LineHeight);
            var kept = Math.Min(1, Math.Min(down / tall, across / Math.Max(text.Least + (form.Lead ? text.Lead : 0), form.Under ? Math.Min(text.UnderWhole, text.Natural.Width - (2 * text.Inset(text.Natural.Width))) : 0)));
            if (kept > best.Scale)
            {
                return Cut(text, form, width, height, kept);
            }
        }

        return best;
    }

    /// <summary>The whole text in <paramref name="form"/>.</summary>
    private static TextPlan Set(TextMeasure text, TextForm form, double width, double height, double hold = Hold)
    {
        var (x, y) = (text.Inset(width), text.Inset(height));
        var set = TextFill.Fit(width - (2 * x), height - (2 * y), text.Least, text.Whole,
            at => text.Block(form, at) is var (wide, tall) ? (wide, tall + (2 * text.Pad)) : default, text.Held > 0 ? text.Held : text.Whole, hold);
        return new TextPlan(form, set.Width, set.Scale, 0, x, y + (text.Pad * set.Scale));
    }

    /// <summary>As many lines of the text as the card holds at <paramref name="scale"/>.</summary>
    private static TextPlan Cut(TextMeasure text, TextForm form, double width, double height, double scale)
    {
        var (x, y) = (text.Inset(width), text.Inset(height));
        var lines = 1 + (int)Math.Floor(Math.Max(0, ((height - (2 * y)) / scale) - One(text, form) + LayoutMath.Tolerance) / text.Step.LineHeight);
        return new TextPlan(form with { Shape = TextShape.Cut }, Math.Max(1, ((width - (2 * x)) / scale) - (form.Lead && !form.Over ? text.Lead : 0)), scale, lines, x, y + (text.Pad * scale));
    }

    /// <summary>The height of <paramref name="form"/> with one line of the text.</summary>
    private static double One(TextMeasure text, TextForm form) => text.Block(form, text.Whole).Height + (2 * text.Pad);
}
