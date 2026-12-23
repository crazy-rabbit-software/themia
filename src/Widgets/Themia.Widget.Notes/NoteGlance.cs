using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Core.Notes;

/// <summary>How a small note's words stand in its card.</summary>
public enum GlanceWay
{
    /// <summary>Line under line, wrapped.</summary>
    Lines,

    /// <summary>One line, the note's lines after each other.</summary>
    Row,

    /// <summary>That line turned a quarter, up a card too narrow for a word.</summary>
    Turned,

    /// <summary>The note's first letter.</summary>
    Letter,
}

/// <summary>Where the mark of a note that was not saved stands: a place of its own, or the words give way to it.</summary>
public enum GlanceMark
{
    None,
    Beside,
    Under,
    Alone,
}

/// <summary>One line of a note to read: its words, and whether it is a heading or a task that is done.</summary>
public readonly record struct GlanceLine(string Text, bool Heading, bool Done);

/// <summary>[S-20854] A small note laid: the insets, the way its words stand, their size, how many lines there are, and the mark's place.</summary>
public readonly record struct GlancePlan(double Side, double Over, GlanceWay Way, double Size, int Lines, GlanceMark Mark);

/// <summary>
/// [S-20854] A note in a card too small to write in: its words without their marks, from the first, as many as the card holds, at the
/// largest size from the text's down to the smallest legible that keeps its first line's longest word whole. Pure.
/// </summary>
public static class NoteGlance
{
    /// <summary>The narrowest a cut word still says something in, the room of the not-saved mark, and the shortest a turned line is worth.</summary>
    private const double WordLeast = 30, Mark = FamilyShape.Icon + FamilySpace.S1, TurnedLeast = 56;

    /// <summary>The part of its first word a card shows before the words are turned up it: nearly all, for the measure is of the widest letters.</summary>
    private const double WordPart = 0.85;

    /// <summary>A line's height over its type size (Caption's 16 on 12).</summary>
    public const double Leading = 4.0 / 3;

    /// <summary>The words between two lines set after each other.</summary>
    public const string Between = " \u00B7 ";

    /// <param name="word">The first line's longest word, as wide as it is at size 1.</param>
    public static GlancePlan Plan(double width, double height, double word, bool unsaved)
    {
        var (side, over) = (FamilySpace.CentredInsetAt(width), FamilySpace.CentredInsetAt(height));
        var (w, h) = (Math.Max(0, width - (2 * side)), Math.Max(0, height - (2 * over)));
        var mark = !unsaved ? GlanceMark.None : w - Mark >= WordLeast ? GlanceMark.Beside : h - Mark >= ScaleFloor.Text * Leading ? GlanceMark.Under : GlanceMark.Alone;
        (w, h) = (mark == GlanceMark.Beside ? w - Mark : w, mark == GlanceMark.Under ? h - Mark : h);
        if (mark == GlanceMark.Alone)
        {
            return new GlancePlan(side, over, GlanceWay.Letter, ScaleFloor.Text, 0, mark);
        }

        // Up the card where the word would be cut across it and not, or less, along it.
        if ((w < WordLeast || w < word * ScaleFloor.Text * WordPart) && h >= Math.Max(TurnedLeast, w))
        {
            return new GlancePlan(side, over, GlanceWay.Turned, SizeFor(h, word, SizeIn(w, FamilyType.Body.FontSize)), 1, mark);
        }

        if (w < WordLeast)
        {
            return new GlancePlan(side, over, GlanceWay.Letter, SizeIn(Math.Min(w, h), FamilyType.Body.FontSize), 1, mark);
        }

        // The text's own size where three lines of it fit, a small text's else, less for a long word.
        var most = SizeIn(h, h >= 3 * FamilyType.Body.LineHeight && w >= OneSize.BarLeast ? FamilyType.Body.FontSize : FamilyType.Caption.FontSize);
        var size = SizeFor(w, word, most);
        var lines = Math.Max(1, (int)Math.Floor((h + LayoutMath.Tolerance) / (size * Leading)));
        return new GlancePlan(side, over, lines == 1 ? GlanceWay.Row : GlanceWay.Lines, size, lines, mark);
    }

    /// <summary>The largest size up to <paramref name="most"/> the word stands whole at in <paramref name="length"/>.</summary>
    private static double SizeFor(double length, double word, double most)
        => word > 0 ? Math.Clamp(Math.Floor(length / word * 2) / 2, ScaleFloor.Text, most) : most;

    /// <summary>Whether the first <paramref name="lines"/> of the note wrap in <paramref name="room"/> without breaking a word; else each is cut at its end.</summary>
    public static bool Wraps(IReadOnlyList<GlanceLine> note, int lines, double size, double room)
        => note.Take(lines).All(line => HeroFit.Ems(LongestWord(line.Text)) * size <= room);

    private static double SizeIn(double height, double most) => Math.Clamp(Math.Floor(height / Leading * 2) / 2, ScaleFloor.Text, most);

    /// <summary>The lines of <paramref name="text"/> with words in them, without their marks, at most <paramref name="most"/>.</summary>
    public static IReadOnlyList<GlanceLine> LinesOf(string? text, int most = 40)
    {
        var lines = new List<GlanceLine>();
        foreach (var line in NoteMarkdown.Parse(text ?? string.Empty))
        {
            var words = NoteSearch.Words(line);
            if (words.Length > 0)
            {
                lines.Add(new GlanceLine(words, line.Kind is NoteLineKind.Heading1 or NoteLineKind.Heading2 or NoteLineKind.Heading3, line is { Kind: NoteLineKind.Task, Checked: true }));
                if (lines.Count == most)
                {
                    break;
                }
            }
        }

        return lines;
    }

    /// <summary>The longest word of <paramref name="text"/>.</summary>
    public static string LongestWord(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).MaxBy(w => w.Length) ?? string.Empty;
}
