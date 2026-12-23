using System.Globalization;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-20708] What a tile says of a value where the whole of it has no room, always a figure and never a picture alone: the value
/// on two lines, a shorter statement of it, and its least one of about three characters.
/// </summary>
/// <param name="Lines">The whole value on two lines, broken where it reads; null where it is one word.</param>
/// <param name="Short">Shorter: the hours and minutes, the first figure with its unit, a price in thousands.</param>
/// <param name="Least">The shortest: a day's number, the first unit of a length of time, an address' last part.</param>
public sealed record TileWords((string First, string Second)? Lines, string Short, string Least)
{
    /// <summary>Whether there is no reading now ("--").</summary>
    public static bool Missing(string? value) => string.IsNullOrWhiteSpace(value) || value.TrimStart().StartsWith("--", StringComparison.Ordinal);

    /// <summary>
    /// The shorter statements of <paramref name="value"/> and its <paramref name="unit"/>. <paramref name="span"/>: it is a length
    /// of time (a timer's "1:02:03" is an hour), not a time of day. <paramref name="dotted"/>: the language writes a time "10.42".
    /// </summary>
    public static TileWords Of(string value, string unit, bool span = false, bool dotted = false)
    {
        value = (value ?? string.Empty).Trim();
        if (dotted && DottedTime(value))
        {
            var said = Of(value.Replace('.', ':'), unit, span);
            return new TileWords(said.Lines is { } two ? (two.First.Replace(':', '.'), two.Second) : null, said.Short.Replace(':', '.'), said.Least);
        }

        unit = (unit ?? string.Empty).Trim();
        if (unit.Length == 0 && value.Split(' ', '\u00A0', '\u202F') is [var number, ['°', ..] or "%"])
        {
            (value, unit) = (number, value[(number.Length + 1)..]);
        }

        var tight = unit.StartsWith('°') ? "°" : unit == "%" ? "%" : string.Empty;
        var lines = tight.Length > 0 ? null : unit.Length > 0 && !value.Contains(" / ", StringComparison.Ordinal) ? (value, unit.TrimStart('·', ' ')) : Break(unit.Length > 0 ? value + " " + unit : value);
        if (Missing(value))
        {
            return new TileWords(null, value, value);
        }

        if (value.Contains(" / ", StringComparison.Ordinal))
        {
            // Used of all: what is used, with its own unit.
            var used = value[..value.IndexOf(" / ", StringComparison.Ordinal)].Trim();
            return new TileWords(lines, used.Any(char.IsLetter) || unit.Length == 0 ? used : used + " " + unit, Number(used));
        }

        if (value.Contains(" · ", StringComparison.Ordinal))
        {
            // "25 · Fair": the figure; "Local Disk · NTFS": the shorter word.
            var parts = value.Split(" · ", StringSplitOptions.TrimEntries);
            var said = parts.FirstOrDefault(p => p.Any(char.IsAsciiDigit)) ?? parts.MinBy(p => p.Length)!;
            return new TileWords(lines, said, said.Any(char.IsAsciiDigit) ? Number(said) : said);
        }

        var dots = value.Split('.');
        if (dots.Length == 4 && dots.All(p => p.Length is > 0 and <= 3 && p.All(char.IsAsciiDigit)))
        {
            return new TileWords(lines, dots[2] + "." + dots[3], dots[3]);
        }

        if (value.Contains(':', StringComparison.Ordinal) && Clock(value, span) is { } clock)
        {
            return clock with { Lines = lines };
        }

        value = Grouped(value);
        var words = value.Split((char[])[' ', '\u00A0', '\u202F'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length > 1)
        {
            var figures = words.Where(w => w.Any(char.IsAsciiDigit)).Select(w => w.Trim(',')).ToList();
            if (figures.Count == 0)
            {
                return new TileWords(lines, words[0].Trim(','), words[0].Trim(','));
            }

            // "3d 5h": its first unit. "H 13° L 6°": both figures, then the first. "Thu, Dec 24": the day's number.
            var several = figures.Count > 1 && figures.TrueForAll(f => f.EndsWith('°')) ? string.Join(" ", figures) : figures[0];
            if (several == figures[0] && !several.Any(char.IsAsciiLetter) && !several.EndsWith('°'))
            {
                // Its word goes with it: "12 days", "24 Dec", "Dec 24".
                var at = Array.FindIndex(words, w => w.Any(char.IsAsciiDigit));
                several = at + 1 < words.Length ? several + " " + words[at + 1] : words[at - 1].Trim(',') + " " + several;
            }

            return new TileWords(lines, several, figures[0]);
        }

        var (shorter, least) = Figure(value);
        return new TileWords(lines, shorter + tight, tight == "°" ? least + tight : least);
    }

    /// <summary>Whether it is a time of day written with points: one or two digits, a point, two digits.</summary>
    private static bool DottedTime(string value)
    {
        var parts = value.Split(' ')[0].Split('.');
        return parts.Length is 2 or 3 && parts[0].Length is 1 or 2 && parts.All(p => p.All(char.IsAsciiDigit)) && parts.Skip(1).All(p => p.Length == 2);
    }

    /// <summary>A number whose thousands stand apart ("4 186,20") as one word.</summary>
    private static string Grouped(string value)
    {
        for (var i = value.Length - 4; i > 0; i--)
        {
            if (value[i] is ' ' or '\u00A0' or '\u202F' && char.IsAsciiDigit(value[i - 1]) && value.Skip(i + 1).Take(3).All(char.IsAsciiDigit) && (i + 4 == value.Length || !char.IsAsciiLetterOrDigit(value[i + 4])))
            {
                value = value.Remove(i, 1).Insert(i, "\u2019");
            }
        }

        return value;
    }

    /// <summary>"10:42:18" as "10:42", then its hour; of a length of time its first unit that counts: "1h", "12m".</summary>
    private static TileWords? Clock(string value, bool span)
    {
        var time = value.Split(' ')[0];
        var parts = time.Split(':');
        if (!parts.All(p => p.Length > 0 && char.IsAsciiDigit(p[0])))
        {
            return null;
        }

        var shorter = parts[0] + ":" + parts[1].Split('.', ',')[0];
        return new TileWords(null, shorter, !span ? parts[0] : parts.Length > 2 ? parts[0] + "h" : parts[0].TrimStart('0') is { Length: > 0 } minutes ? minutes + "m" : parts[1].Split('.', ',')[0] + "s");
    }

    /// <summary>The words of <paramref name="text"/> on two lines, broken at its own mark or at the space nearest its middle.</summary>
    private static (string, string)? Break(string text)
    {
        foreach (var (mark, before, after) in new[] { (" / ", "", "/ "), (" · ", "", ""), (", ", "", ""), ("  ", "", "") })
        {
            var at = text.IndexOf(mark, StringComparison.Ordinal);
            if (at > 0)
            {
                return (text[..at].TrimEnd() + before, after + text[(at + mark.Length)..].Trim());
            }
        }

        var dots = text.Split('.');
        if (dots.Length == 4 && dots.All(p => p.Length is > 0 and <= 3 && p.All(char.IsAsciiDigit)))
        {
            return ($"{dots[0]}.{dots[1]}.", $"{dots[2]}.{dots[3]}");
        }

        var space = Enumerable.Range(0, text.Length).Where(i => text[i] is ' ' or '\u00A0').OrderBy(i => Math.Abs(i - (text.Length / 2))).Select(i => (int?)i).FirstOrDefault();
        return space is { } middle ? (text[..middle].Trim(), text[(middle + 1)..].Trim()) : null;
    }

    /// <summary>The least width <paramref name="text"/> takes on two lines broken between its words, by <paramref name="measure"/>; one word: its own.</summary>
    public static double OnLines(string text, Func<string, double> measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length < 2 ? measure(text)
            : Enumerable.Range(1, words.Length - 1).Min(at => Math.Max(measure(string.Join(' ', words[..at])), measure(string.Join(' ', words[at..]))));
    }

    /// <summary>The first figure in <paramref name="text"/> without its unit.</summary>
    private static string Number(string text)
    {
        var word = text.Split(' ').First(w => w.Any(char.IsAsciiDigit) || !text.Any(char.IsAsciiDigit));
        return Figure(word).Least;
    }

    /// <summary>
    /// A number shorter: "4,186.20" as "4.2k", then "4k"; "418.62" as "419"; "3.41" as "3.4". One whose separator could be either a
    /// decimal point or a thousands mark ("1.085") is left whole: a wrong figure is worse than none.
    /// </summary>
    private static (string Short, string Least) Figure(string text)
    {
        var marks = text.Where(c => c is '.' or ',' or '\'' or '\u2019').ToList();
        var sign = text.StartsWith('-') || text.StartsWith('\u2212') ? text[..1] : string.Empty;
        var bare = text[sign.Length..];
        if (bare.Length == 0 || !bare.All(c => char.IsAsciiDigit(c) || c is '.' or ',' or '\'' or '\u2019'))
        {
            return (text, text);
        }

        var last = marks.Count > 0 ? bare.LastIndexOf(marks[^1]) : -1;
        var behind = last < 0 ? 0 : bare.Length - last - 1;
        var several = marks.Distinct().Count() > 1;
        if ((last >= 0 && behind == 3 && !several) || (last < 0 && bare.Length <= 4))
        {
            return (text, text);
        }

        var (whole, part) = last >= 0 ? (bare[..last], bare[(last + 1)..]) : (bare, string.Empty);
        var digits = string.Concat(whole.Where(char.IsAsciiDigit)) + "." + part;
        if (!double.TryParse(digits, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return (text, text);
        }

        var point = last >= 0 ? bare[last].ToString() : ".";
        string Said(double n, int places) => sign + n.ToString(places > 0 ? "0.#" : "0", CultureInfo.InvariantCulture).Replace(".", point, StringComparison.Ordinal);
        return number switch
        {
            >= 1_000_000 => (Said(number / 1_000_000, 1) + "M", Said(number / 1_000_000, 0) + "M"),
            >= 10_000 => (Said(number / 1000, 0) + "k", Said(number / 1000, 0) + "k"),
            >= 1000 => (Said(number / 1000, 1) + "k", Said(number / 1000, 0) + "k"),
            >= 100 => (Said(number, 0), Said(number, 0)),
            >= 10 => (Said(number, 1), Said(number, 0)),
            _ => (Said(number, 1), Said(number, 1)),
        };
    }
}
