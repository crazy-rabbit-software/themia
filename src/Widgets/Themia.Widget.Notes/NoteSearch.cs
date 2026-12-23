using Themia.Sdk.Bases.Head;

namespace Themia.Core.Notes;

/// <summary>[S-20237] A note the head's search found: its name and a line of its text round the find.</summary>
/// <param name="Line">The first line of the text holding a word searched for, its markdown marks left out; the note's first line where only the name holds them; empty for an empty note.</param>
public readonly record struct NoteFound(string Id, string Name, string Line);

/// <summary>
/// [S-20237] What the head's search finds among the notes on this PC: every word typed is in the note's name or its text
/// (root [S-18804]), the notes in the list's order. Pure.
/// </summary>
public static class NoteSearch
{
    /// <summary>The most letters of a line that stand before the find: a longer line starts at a word near it, so the find is seen on a narrow card.</summary>
    public const int Before = 16;

    /// <summary>
    /// The notes of <paramref name="notes"/> that hold every word of <paramref name="query"/>; nothing typed finds nothing (the
    /// note itself shows). <paramref name="read"/> gives a note's text (null: it could not be read, its name alone is
    /// searched) and is asked only where the name does not settle it or the line is needed.
    /// </summary>
    public static IReadOnlyList<NoteFound> Find(IReadOnlyList<NoteMeta> notes, Func<string, string?> read, string? query, string untitled)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(read);

        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return [];
        }

        var found = new List<NoteFound>();
        foreach (var note in notes)
        {
            var text = read(note.Id) ?? string.Empty;
            if (HeadSearch.Matches(query, note.Title, text))
            {
                found.Add(new NoteFound(note.Id, string.IsNullOrWhiteSpace(note.Title) ? untitled : note.Title, Line(text, words)));
            }
        }

        return found;
    }

    /// <summary>The line of <paramref name="text"/> to show for <paramref name="words"/>: the first holding one, else the first with words in it.</summary>
    public static string Line(string text, IReadOnlyList<string> words)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(words);

        string? first = null;
        foreach (var source in text.AsSpan().EnumerateLines())
        {
            if (source.IsWhiteSpace())
            {
                continue;
            }

            var hit = false;
            foreach (var word in words)
            {
                hit |= source.Contains(word, StringComparison.OrdinalIgnoreCase);
            }

            if (!hit && first is not null)
            {
                continue;
            }

            var plain = Plain(source.ToString());
            if (plain.Length == 0)
            {
                continue;
            }

            var at = words.Select(word => plain.IndexOf(word, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
            if (at >= 0)
            {
                return From(plain, at);
            }

            first ??= plain;
        }

        return first ?? string.Empty;
    }

    /// <summary>[S-20847] The first line of <paramref name="text"/> with words in it, without its markdown marks; empty for a note with none.</summary>
    public static string FirstLine(string? text) => Line(text ?? string.Empty, []);

    /// <summary>A line's words without its markdown marks.</summary>
    private static string Plain(string source)
        => string.Concat(NoteMarkdown.Parse(source)[0].Spans.Where(s => !s.Has(NoteSpanStyle.Marker) && !s.Has(NoteSpanStyle.Box)).Select(s => s.Text)).Trim();

    /// <summary><paramref name="line"/> from a word at most <see cref="Before"/> letters before <paramref name="at"/>, an ellipsis where words were left out.</summary>
    private static string From(string line, int at)
    {
        if (at <= Before)
        {
            return line;
        }

        var space = line.IndexOf(' ', at - Before, Before);
        return "…" + line[(space >= 0 ? space + 1 : at)..];
    }
}
