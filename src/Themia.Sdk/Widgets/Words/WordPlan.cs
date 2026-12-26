using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21280] How loud a line of a word face is: primary, secondary, tertiary, or unavailable (nothing set yet).</summary>
public enum WordTone
{
    Primary,
    Secondary,
    Tertiary,
    Disabled,
}

/// <summary>[S-21280] What a text takes when its lines are set in a width: as wide and as many lines as it is, where its last line ends, and whether a word is wider than the width.</summary>
public readonly record struct WordBox(double Width, int Lines, double Last, bool Broken);

/// <summary>[S-21280] Measures <paramref name="words"/> on <paramref name="step"/>, wrapped in <paramref name="width"/> (infinity: on one line).</summary>
public delegate WordBox WordMeasure(string words, TypeStep step, double width);

/// <summary>[S-21280] One text of a word face: its words, step and tone, and the box it stands in, in whole DIPs from the card's corner.</summary>
/// <param name="Role">What it is in its face ("lead", "rest", "count", "quote", "author", "title", ...): what a test asks for.</param>
public sealed record WordPart(string Role, string Text, TypeStep Step, WordTone Tone, double X, double Y, double Width, double Height)
{
    /// <summary>Where its lines stand in its box.</summary>
    public ContentAlign Align { get; init; } = ContentAlign.Left;

    /// <summary>The lines drawn; the last is cut after a whole word where there are more. One: cut with a character ellipsis.</summary>
    public int Lines { get; init; } = 1;

    /// <summary>[S-21290] A mark whose ink fills a part of its line (an opening quotation mark, high in one language and low in another): its ink stands in the box's middle, not its line.</summary>
    public bool ByInk { get; init; }

    /// <summary>[S-23701] The stretch of its line that is its own to type in, up to what stands beside it; null: its box alone.</summary>
    public (double From, double To)? Free { get; init; }

    public double Right => X + Width;

    public double Bottom => Y + Height;

    /// <summary>
    /// [S-23701] Where an input standing in for it types: its letters where the part's are, and the free room of its line with them. In the middle as much on
    /// both sides; a line in the middle with its glyph before it is typed on from its start, since the glyph never moves.
    /// </summary>
    public (double X, double Width, ContentAlign Align) Typed()
    {
        var (from, to) = Free is { } free ? (Math.Min(X, free.From), Math.Max(Right, free.To)) : (X, Right);
        switch (Align)
        {
            case ContentAlign.Left:
                return (X, to - X, Align);
            case ContentAlign.Right:
                return (from, Right - from, Align);
            case ContentAlign.Center when Free is not null && from >= X && Lines == 1:
                return (X, to - X, ContentAlign.Left);
            default:
                var side = Math.Min(X - from, to - Right);
                return (X - side, Width + (2 * side), Align);
        }
    }
}

/// <summary>[S-21280] The glyph of a word face, a square in whole DIPs from the card's corner.</summary>
public sealed record WordGlyph(string Glyph, double Size, double X, double Y)
{
    public double Right => X + Size;

    public double Bottom => Y + Size;
}

/// <summary>[S-21280] A hairline of a word face.</summary>
public readonly record struct WordRule(double X, double Y, double Width);

/// <summary>[S-21280] What a word face draws in one box: its texts, its glyph, its hairline.</summary>
public sealed record WordPlan(IReadOnlyList<WordPart> Parts)
{
    public static WordPlan Empty { get; } = new([]);

    public WordGlyph? Glyph { get; init; }

    public WordRule? Rule { get; init; }

    /// <summary>[S-21281] Something of the widget is not drawn whole here: its tooltip says all of it.</summary>
    public bool LeftOut { get; init; }

    /// <summary>[S-21300] The face is the lists' title bar here: the head base draws it, not this plan's parts.</summary>
    public bool Bar { get; init; }

    public WordPart? Of(string role) => Parts.FirstOrDefault(p => p.Role == role);

    public IEnumerable<WordPart> All(string role) => Parts.Where(p => p.Role == role);
}

/// <summary>
/// [S-21280] [S-21281] What the faces made of words alone share (own text, the quote, the header, the icon's name): the family's
/// steps by their size, one side inset per width, and how words are cut. No free size: a face picks a step, and a text the step
/// does not hold takes the next one down.
/// </summary>
public static class WordRules
{
    /// <summary>The steps of the faces read across a room, largest first.</summary>
    public static IReadOnlyList<double> Sizes { get; } = [192, 136, 96, 68, 40, 28, 20, 14, 12];

    /// <summary>The step of <paramref name="size"/> at the user's text size, semibold or regular.</summary>
    public static TypeStep Step(double size, bool strong) => (size switch
    {
        >= 192 => FamilyType.Hero192,
        >= 136 => FamilyType.Hero136,
        >= 96 => FamilyType.Hero96,
        >= 68 => FamilyType.Hero68,
        >= 40 => FamilyType.Big40,
        >= 28 => FamilyType.Big28,
        >= 20 => FamilyType.Title,
        >= 14 => FamilyType.Body,
        _ => FamilyType.Caption,
    }) with { SemiBold = strong };

    /// <summary>The line of <paramref name="size"/>'s step.</summary>
    public static double Line(double size) => Step(size, false).LineHeight;

    /// <summary>How far under a line's top a smaller text on the same baseline starts: Segoe's baseline stands about four fifths down its line.</summary>
    public static double OnBaseline(double line, double smaller) => Math.Round((Line(line) - Line(smaller)) * 0.8);

    /// <summary>A text's own width on one line, in the whole DIPs it takes.</summary>
    internal static double Wide(this WordMeasure measure, string text, TypeStep step) => Math.Ceiling(measure(text, step, double.PositiveInfinity).Width);

    /// <summary>
    /// [S-21281] The insets left and right a width may take, always alike: its own (2 under 30 wide, 4 under 50, 8 under 100, else the
    /// family's 12), then the smaller one a narrow box gives its words where they need it. Never by the height: a taller box of one
    /// width has no less room for a word.
    /// </summary>
    public static IReadOnlyList<double> Sides(double width) => width switch
    {
        < 30 => [FamilySpace.LeastInset],
        < 50 => [FamilySpace.S1],
        < 100 => [FamilySpace.S2, FamilySpace.S1],
        < 110 => [FamilySpace.S3, FamilySpace.S2],
        _ => [FamilySpace.S3],
    };

    /// <summary>[S-21281] A width's own inset.</summary>
    public static double Side(double width) => Sides(width)[0];

    /// <summary>How much of the widget's words <paramref name="plan"/> says: a text the engine would cut in its line, or break inside a word, is not said.</summary>
    internal static int Said(WordPlan plan, WordMeasure measure)
        => plan.Parts.Where(p => p.Role != "count" && Stands(p, measure)).Sum(p => p.Text.TrimEnd('\u2026').Length);

    /// <summary>[S-21281] Whether a part is drawn as its text says: whole in its line, no word broken over two.</summary>
    public static bool Stands(WordPart part, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(measure);
        return part.ByInk || (part.Lines == 1 ? measure.Wide(part.Text, part.Step) <= part.Width : !measure(part.Text, part.Step, part.Width).Broken);
    }

    /// <summary>[S-21310] A glyph of <paramref name="size"/> in a box: a card scaled up is a smaller box, and the glyph keeps the least inset on all sides of it.</summary>
    internal static double Glyph(double size, double width, double height)
        => Math.Max(1, Math.Min(size, Math.Floor(Math.Min(width, height)) - (2 * FamilySpace.LeastInset)));

    /// <summary>[S-21281] The face at the width's own inset, or at the smaller one where that says more words, as many larger, or more letters of one cut at both; on no card (<paramref name="bare"/>) at none.</summary>
    internal static WordPlan Fitted(double width, bool bare, WordMeasure measure, Func<double, WordPlan> at)
    {
        if (bare)
        {
            return at(0);
        }

        var plan = at(Side(width));
        foreach (var side in Sides(width).Skip(1))
        {
            if (plan.LeftOut && at(side) is var tight && (!tight.LeftOut || Said(tight, measure) > Said(plan, measure) || (Said(tight, measure) == Said(plan, measure) && (Leads(tight) > Leads(plan) || !plan.Parts.All(p => Stands(p, measure))))))
            {
                plan = tight;
            }
        }

        return plan;

        static double Leads(WordPlan plan) => plan.Parts.Count > 0 ? plan.Parts[0].Step.FontSize : 0;
    }

    /// <summary>A card's side as its grid cells say it: a cell edge rounded to a pixel is a fraction of a DIP off.</summary>
    public static double Cells(double length) => Math.Round(length);

    /// <summary>[S-21281] As many whole first words of <paramref name="text"/> as stand on one line of <paramref name="width"/>, no ellipsis; its first letter where none does.</summary>
    public static string FirstWords(string text, TypeStep step, double width, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        var kept = string.Empty;
        foreach (var end in Ends(text))
        {
            var next = text[..end];
            if (measure(next, step, double.PositiveInfinity).Width > width)
            {
                break;
            }

            kept = next;
        }

        return kept.Length > 0 ? kept : text.Length > 0 ? System.Globalization.StringInfo.GetNextTextElement(text) : string.Empty;
    }

    /// <summary>
    /// [S-21281] <paramref name="text"/> cut after a whole word so that it stands in <paramref name="lines"/> lines of
    /// <paramref name="width"/>, an ellipsis in place of the rest; whole where it fits.
    /// </summary>
    public static string Cut(string text, TypeStep step, double width, int lines, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        return measure(text, step, width).Lines <= lines ? text : Longest(text, Ends(text).ToList(), 1, int.MaxValue, step, width, lines, measure);
    }

    /// <summary>
    /// [S-21281] The one line <paramref name="text"/> takes in <paramref name="width"/>: whole, else its first whole words with an
    /// ellipsis, else the first word alone; a first word wider than the line stands by itself, left to
    /// the text engine's own ellipsis.
    /// </summary>
    public static string OneLine(string text, TypeStep step, double width, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        if (measure.Wide(text, step) <= width)
        {
            return text;
        }

        var ends = Ends(text).ToList();
        return Longest(text, ends, 1, int.MaxValue, step, width, 1, measure) is var cut && measure.Wide(cut, step) <= width ? cut
            : ends.Count > 0 ? text[..ends[0]] : text;
    }

    /// <summary>
    /// [S-21291] The opening words of a text too long for its box: as many as stand in <paramref name="lines"/> whole lines of
    /// <paramref name="width"/>, an ellipsis after the last, none broken; null where not <see cref="Fewest"/> of them do.
    /// </summary>
    public static string? Opening(string text, TypeStep step, double width, int lines, WordMeasure measure, int most = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        var ends = Ends(text).ToList();
        var from = 0;
        for (var i = 0; i < Math.Min(ends.Count, most); i++)
        {
            if (measure.Wide(text[from..ends[i]].Trim() + "\u2026", step) > width)
            {
                most = i;
            }

            from = ends[i];
        }

        return lines >= 1 && Math.Min(most, ends.Count - 1) >= Fewest && Longest(text, ends, Fewest, most, step, width, lines, measure) is var cut
            && measure(cut, step, width) is { Broken: false } box && box.Lines <= lines ? cut : null;
    }

    /// <summary>[S-21291] The fewest words that open a quote: one alone says nothing of it.</summary>
    public const int Fewest = 2;

    /// <summary>The most words of <paramref name="text"/>, from <paramref name="least"/> to <paramref name="most"/> and never all of them, that stand with their ellipsis in the lines.</summary>
    private static string Longest(string text, List<int> ends, int least, int most, TypeStep step, double width, int lines, WordMeasure measure)
    {
        var (low, high) = (least, Math.Max(least, Math.Min(most, ends.Count - 1)));
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = measure(At(middle), step, width).Lines <= lines ? (middle, high) : (low, middle - 1);
        }

        // The ellipsis may make the last word wider than the line: the word before it ends the cut then, never a part of one.
        while (low > least && measure(At(low), step, width).Broken && !measure(text[..ends[low - 1]], step, width).Broken)
        {
            low--;
        }

        return At(low);

        string At(int words) => text[..ends[words - 1]].TrimEnd('.', ',', ';', ':', '-', ' ', '\u2026') + "\u2026";
    }

    /// <summary>Where each word of <paramref name="text"/> ends in it.</summary>
    private static IEnumerable<int> Ends(string text)
    {
        var from = 0;
        foreach (var word in TextFill.Words(text))
        {
            from = text.IndexOf(word, from, StringComparison.Ordinal) + word.Length;
            yield return from;
        }
    }
}
