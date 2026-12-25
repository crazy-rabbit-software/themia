namespace Themia.Core.Notes;

/// <summary>
/// [S-23546] The links of a line of the note: <c>[words](address)</c>, and an address typed as it is. Only what can be opened is a link
/// (http, https, <c>www.</c>, mailto); anything else stays the text it is. Pure.
/// </summary>
public static class NoteLinks
{
    /// <summary>The longest words and address looked through for a link's end: a line of brackets alone costs no more than its length.</summary>
    private const int Longest = 2000;

    /// <summary>The <c>[words](address)</c> that begins at <paramref name="at"/>: where its words end, where it ends, and what it opens.</summary>
    internal static (int LabelEnd, int End, string Target)? Labelled(string src, int at)
    {
        var depth = 0;
        for (var i = at; i < Math.Min(src.Length, at + Longest); i++)
        {
            depth += src[i] switch { '[' => 1, ']' => -1, _ => 0 };
            if (depth > 0)
            {
                continue;
            }

            if (i == at + 1 || i + 1 >= src.Length || src[i + 1] != '(')
            {
                return null;
            }

            var open = 0;
            for (var j = i + 1; j < Math.Min(src.Length, i + Longest) && !char.IsWhiteSpace(src[j]); j++)
            {
                open += src[j] switch { '(' => 1, ')' => -1, _ => 0 };
                if (open == 0)
                {
                    return Target(src[(i + 2)..j]) is { } target ? (i, j + 1, target) : null;
                }
            }

            return null;
        }

        return null;
    }

    /// <summary>The address typed at <paramref name="at"/>, at the start of a word: where it ends (a sentence's own punctuation after it is not its) and what it opens.</summary>
    internal static (int End, string Target)? Bare(string src, int at)
    {
        if (src[at] is not ('h' or 'H' or 'w' or 'W') || (at > 0 && char.IsLetterOrDigit(src[at - 1])) || !Starts(src, at))
        {
            return null;
        }

        var end = at;
        while (end < src.Length && !char.IsWhiteSpace(src[end]) && src[end] is not ('<' or '>' or '"' or '`'))
        {
            end++;
        }

        while (end > at && (src[end - 1] is '.' or ',' or ';' or ':' or '!' or '?' or '\'' or '*' or '_' or '~' || Unopened(src, at, end)))
        {
            end--;
        }

        return Target(src[at..end]) is { } target ? (end, target) : null;
    }

    /// <summary>What a click at <paramref name="offset"/> of the note opens; null where no link is.</summary>
    /// <param name="line">The parsed line the click is on.</param>
    /// <param name="offset">The offset in that line.</param>
    public static string? At(NoteLine line, int offset)
    {
        ArgumentNullException.ThrowIfNull(line);
        var at = 0;
        foreach (var span in line.Spans)
        {
            if (offset >= at && offset < at + span.Text.Length)
            {
                return span.Target;
            }

            at += span.Text.Length;
        }

        return null;
    }

    private static bool Starts(string src, int at)
        => string.Compare(src, at, "http://", 0, 7, StringComparison.OrdinalIgnoreCase) == 0
            || string.Compare(src, at, "https://", 0, 8, StringComparison.OrdinalIgnoreCase) == 0
            || string.Compare(src, at, "www.", 0, 4, StringComparison.OrdinalIgnoreCase) == 0;

    /// <summary>A closing bracket at the end whose opening one is not in the address: the sentence's.</summary>
    private static bool Unopened(string src, int at, int end)
    {
        var (open, close) = src[end - 1] switch { ')' => ('(', ')'), ']' => ('[', ']'), _ => default };
        return close != default && src.AsSpan(at, end - at).Count(close) > src.AsSpan(at, end - at).Count(open);
    }

    /// <summary>The address to open for what was typed; null for one that is not opened.</summary>
    private static string? Target(string typed)
    {
        var address = typed.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + typed : typed;
        return Uri.TryCreate(address, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeMailto || ((uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && uri.Host.Length > 0))
            ? address : null;
    }
}
