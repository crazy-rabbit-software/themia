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

    public double Right => X + Width;

    public double Bottom => Y + Height;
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

    /// <summary>A text's own width on one line.</summary>
    internal static double Wide(this WordMeasure measure, string text, TypeStep step) => measure(text, step, double.PositiveInfinity).Width;

    /// <summary>[S-21281] The inset left and right, always alike: 2 under 30 wide, 4 under 50 (or up to 100 while under 30 high), 8 under 100, else the family's 12.</summary>
    public static double Side(double width, double height)
        => width < 30 ? FamilySpace.LeastInset : width < 50 || (width <= 100 && height < 30) ? FamilySpace.S1 : width < 100 ? FamilySpace.S2 : FamilySpace.S3;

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
        if (measure(text, step, width).Lines <= lines)
        {
            return text;
        }

        var ends = Ends(text).ToList();
        var (low, high) = (1, Math.Max(1, ends.Count - 1));
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = measure(At(middle), step, width).Lines <= lines ? (middle, high) : (low, middle - 1);
        }

        return At(low);

        string At(int words) => text[..ends[words - 1]].TrimEnd('.', ',', ';', ':', '-', ' ', '\u2026') + "\u2026";
    }

    /// <summary>
    /// [S-21281] The narrowest width that keeps <paramref name="text"/> in as many lines as <paramref name="width"/> gives it: its
    /// lines come out about as long as one another.
    /// </summary>
    public static double Balanced(string text, TypeStep step, double width, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        var lines = measure(text, step, width).Lines;
        if (lines < 2)
        {
            return width;
        }

        var (low, high) = (0.0, width);
        while (high - low > 1)
        {
            var middle = Math.Ceiling((low + high) / 2);
            if (middle >= high)
            {
                break;
            }

            var box = measure(text, step, middle);
            (low, high) = !box.Broken && box.Lines <= lines ? (low, middle) : (middle, high);
        }

        return high;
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
