namespace Themia.Core.Notes;

/// <summary>What a line of a note is, read.</summary>
public enum ReadKind
{
    Text,

    /// <summary>A heading of any level.</summary>
    Heading,
    Bullet,

    /// <summary>A numbered line; its number is the line's mark.</summary>
    Ordered,

    /// <summary>A task not done yet, and one that is.</summary>
    Open,
    Done,
    Quote,

    /// <summary>A line across.</summary>
    Rule,

    /// <summary>A line between two fences, as it was typed.</summary>
    Code,
}

/// <summary>A run of a read line's words: its style, and where in the note it starts.</summary>
public readonly record struct ReadRun(string Text, NoteSpanStyle Style, int At);

/// <summary>One line of a note to read: the source line it is, its indent, its mark (a number) and its words without their marks.</summary>
/// <param name="Line">The source line's index.</param>
/// <param name="At">Where its words start in the note: where a click past them puts the caret.</param>
/// <param name="End">Where the source line ends in the note.</param>
public sealed record ReadLine(ReadKind Kind, int Line, int At, int End, int Indent, string Mark, IReadOnlyList<ReadRun> Runs)
{
    /// <summary>The line's words alone.</summary>
    public string Words => string.Concat(Runs.Select(r => r.Text)).Trim();

    /// <summary>A line of a list: its words stand after a ring, a dot or a number.</summary>
    public bool Marked => Kind is ReadKind.Bullet or ReadKind.Ordered or ReadKind.Open or ReadKind.Done;

    /// <summary>A task, done or not: a click on its ring ticks it.</summary>
    public bool Ticks => Kind is ReadKind.Open or ReadKind.Done;
}

/// <summary>
/// [S-21720] A note as it is read: the lines of its markdown (<see cref="NoteMarkdown"/>) without their marks. Every line with something on it is
/// there once and in its order, told by its place in the note; a mark the editor does not know is text; the note itself is never written. Pure.
/// </summary>
public static class NoteReading
{
    /// <summary>
    /// The lines of <paramref name="text"/> that draw something. <paramref name="named"/> is the name standing over them: a first heading that
    /// says it again is left out; null where no name stands.
    /// </summary>
    public static IReadOnlyList<ReadLine> Of(string? text, string? named = null)
    {
        var lines = new List<ReadLine>();
        var at = 0;
        var index = 0;
        foreach (var line in NoteMarkdown.Parse(text))
        {
            var length = line.Spans.Sum(s => s.Text.Length);
            if (Read(line, index, at, at + length) is { } read && !(lines.Count == 0 && Says(read, named)))
            {
                lines.Add(read);
            }

            at += length + 1;
            index++;
        }

        return lines;
    }

    /// <summary>The tasks still open, by their words: what "3 left" counts and the small cards show.</summary>
    public static IReadOnlyList<ReadLine> Open(IReadOnlyList<ReadLine> lines) => [.. lines.Where(l => l.Kind == ReadKind.Open && l.Words.Length > 0)];

    /// <summary>
    /// The open tasks that stand first in a card whose room ends before them: the first few, as many as the largest card shows that has the open tasks
    /// alone. So a larger one, with the rest of the note after them, never says less of what is left.
    /// </summary>
    public static IReadOnlyList<ReadLine> Ahead(IReadOnlyList<ReadLine> lines) => [.. Open(lines).Take(AheadMost)];

    private const int AheadMost = 4;

    /// <summary>Whether <paramref name="after"/> is <paramref name="before"/> but for tasks ticked or unticked: the lines then stay where they are.</summary>
    public static bool OnlyTicked(IReadOnlyList<ReadLine> before, IReadOnlyList<ReadLine> after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return before.Count == after.Count && before.Zip(after).All(p => p.First.Line == p.Second.Line
            && (p.First.Kind == p.Second.Kind || (p.First.Ticks && p.Second.Ticks)) && p.First.Words == p.Second.Words);
    }

    /// <summary>What stands over a line's words and under them, in a list its neighbours' halves of the pitch.</summary>
    /// <param name="before">The line drawn before it; null: it is the first.</param>
    public static (double Over, double Under) Gaps(ReadLine line, ReadLine? before)
    {
        ArgumentNullException.ThrowIfNull(line);
        return (before is null || line.Marked ? Half
            : line.Kind == ReadKind.Heading ? HeadingOver
            : line.Kind == ReadKind.Code && before.Kind == ReadKind.Code ? 0
            : TextOver, line.Kind == ReadKind.Code ? 0 : Half);
    }

    /// <summary>Half of what stands between two lines of a list, whose pitch is the text's line and twice this.</summary>
    public const double Half = 2;

    private const double HeadingOver = 10, TextOver = 6;

    private static bool Says(ReadLine line, string? name)
        => name is not null && line.Kind == ReadKind.Heading && string.Equals(line.Words, name.Trim(), StringComparison.CurrentCultureIgnoreCase);

    private static ReadLine? Read(NoteLine line, int index, int start, int end)
    {
        var runs = new List<ReadRun>();
        var at = start;
        foreach (var span in line.Spans)
        {
            if (!span.Has(NoteSpanStyle.Marker) && !span.Has(NoteSpanStyle.Box))
            {
                runs.Add(new ReadRun(span.Text, span.Style, at));
            }

            at += span.Text.Length;
        }

        var kind = line.Kind switch
        {
            NoteLineKind.Heading1 or NoteLineKind.Heading2 or NoteLineKind.Heading3 => ReadKind.Heading,
            NoteLineKind.Bullet => ReadKind.Bullet,
            NoteLineKind.Ordered => ReadKind.Ordered,
            NoteLineKind.Task => line.Checked ? ReadKind.Done : ReadKind.Open,
            NoteLineKind.Quote => ReadKind.Quote,
            NoteLineKind.Rule => ReadKind.Rule,
            NoteLineKind.Code => ReadKind.Code,
            _ => ReadKind.Text,
        };

        var read = new ReadLine(kind, index, runs.Count > 0 ? runs[0].At : end, end, line.Indent, kind == ReadKind.Ordered ? line.Spans[0].Text.Trim() : string.Empty, runs);

        // A fence is the mark of the lines between it; a blank line and a mark with nothing behind it draw nothing, but for a list's, a line across and code.
        return line.Kind != NoteLineKind.Fence && (read.Words.Length > 0 || read.Marked || kind is ReadKind.Rule or ReadKind.Code) ? read : null;
    }
}
