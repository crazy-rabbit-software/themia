using Themia.Core.Localization;

namespace Themia.Sdk.Bases.Message;

/// <summary>
/// [S-22532] How a card writes a message, whatever sentence it was handed: one line of text without a closing full stop or a loading's dots, two
/// sentences as one with a comma, and never a pointer to the log, which is no help to who reads the card. Pure.
/// </summary>
public static class MessageWriting
{
    private const string Log = "themia.log";

    /// <summary>What ends a sentence without a tone of its own; the wide ones have no space after them.</summary>
    private const string Stops = ".\u3002\u0964\u06D4\u104B\u1362";

    /// <summary>Names a second sentence may begin with, which keep their capital.</summary>
    private static readonly string[] Names = ["Windows", "Themia", "Microsoft", "Google", "Bluetooth"];

    /// <summary><paramref name="sentence"/> as a card in <paramref name="locale"/> writes it.</summary>
    public static string OnCard(string sentence, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        var line = string.Join(' ', sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var said = Sentences(line).ToList();
        if (said.Count > 1)
        {
            said.RemoveAll(s => s.Text.Contains(Log, StringComparison.OrdinalIgnoreCase));
        }

        var text = said.Count == 0 ? string.Empty : said[0].Text;
        for (var n = 1; n < said.Count; n++)
        {
            // After a question or a call the next sentence stays one.
            text += said[n - 1].Stop switch
            {
                '\0' => " " + said[n].Text,
                '\u3002' => "\uFF0C" + said[n].Text,
                '\u06D4' => "\u060C " + said[n].Text,
                _ => ", " + Lowered(said[n].Text, locale),
            };
        }

        return text;
    }

    /// <summary>The sentences without their stops; a stop before a small letter or a figure is an abbreviation's or a number's.</summary>
    private static IEnumerable<(string Text, char Stop)> Sentences(string line)
    {
        var from = 0;
        for (var i = 0; i < line.Length; i++)
        {
            var last = i == line.Length - 1;
            if (line[i] is '?' or '!' && !last && line[i + 1] == ' ')
            {
                yield return (line[from..(i + 1)], '\0');
                from = i + 2;
                continue;
            }

            if (!Stops.Contains(line[i]) || (line[i] == '.' && i > 0 && line[i - 1] == '.'))
            {
                continue;
            }

            var next = line[i] == '\u3002' ? i + 1 : i + 2;
            if (!last && (next >= line.Length || (line[i] != '\u3002' && line[i + 1] != ' ') || char.IsLower(line[next]) || char.IsDigit(line[next])))
            {
                continue;
            }

            if (i > from)
            {
                yield return (line[from..i].TrimEnd('.', '\u2026', ' '), line[i]);
            }

            from = next;
        }

        if (from < line.Length && line[from..].TrimEnd('.', '\u2026', ' ') is { Length: > 0 } rest)
        {
            yield return (rest, '\0');
        }
    }

    /// <summary>A sentence's first letter small behind a comma; German keeps it (its nouns), and so do a name and an abbreviation.</summary>
    private static string Lowered(string text, Locale locale)
    {
        var word = text.Split(' ', 2)[0].TrimEnd(',', ':', ';');
        return locale == Locale.De || Names.Contains(word) || word is "I" || (word.Length > 1 && word.Skip(1).Any(char.IsUpper))
            ? text
            : char.ToLower(text[0], System.Globalization.CultureInfo.InvariantCulture) + text[1..];
    }
}
