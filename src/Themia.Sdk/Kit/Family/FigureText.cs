using System.Globalization;
using System.Text;
using Themia.Core.Localization;

namespace Themia.Sdk.Kit;

/// <summary>
/// [S-24184] Whether a text is a number a widget says ("84", "10:42 AM", "3h 41m", "€418.62", "60 of 60", "--") or words ("Saturday",
/// "Launch", "5 open"): the design's number weight is the numbers' at every size, and nothing else's. Asked where a text is drawn and
/// where it is measured, so no widget has to say which of its texts are numbers.
/// </summary>
public static class FigureText
{
    /// <summary>Letters in a row that are still a unit ("GHz", "hPa", "min"); longer ones are a word, except those of <see cref="Units"/>.</summary>
    private const int UnitLetters = 3;

    /// <summary>Units of one spelling in every language that are longer.</summary>
    private static readonly string[] LongUnits = ["Kbit", "Mbit", "Gbit", "Tbit"];

    private static readonly Str[] Templates =
    [
        Str.WidgetsB_Units_Days, Str.WidgetsB_Units_Hours, Str.WidgetsB_Units_Minutes, Str.WidgetsB_Units_Seconds, Str.WidgetsB_Units_SecondsWhole,
        Str.WidgetsB_Units_HoursMinutes, Str.WidgetsB_Units_UnderMinute, Str.WidgetsB_Units_Milliseconds, Str.WidgetsB_Units_Join, Str.WidgetsB_Units_PerSecond,
        Str.WidgetsB_Units_Bytes, Str.WidgetsB_Units_Kilobytes, Str.WidgetsB_Units_Megabytes, Str.WidgetsB_Units_Gigabytes, Str.WidgetsB_Units_Terabytes,
        Str.WidgetsB_Units_Petabytes, Str.Timers_Short_Hours, Str.Timers_Short_HoursMinutes, Str.Timers_Short_Minutes, Str.Timers_Short_Seconds,
    ];

    private static (Locale Locale, HashSet<string> Words, string[] Leads)? _units;

    /// <summary>Whether <paramref name="text"/> is a number in the language in use.</summary>
    public static bool Is(string? text) => Is(Strings.Current, text);

    /// <summary>Whether <paramref name="text"/> is a number in <paramref name="locale"/>: it begins with one, after a sign, a currency or "AM", and has no word in it. A dash alone stands for one.</summary>
    public static bool Is(Locale locale, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var (words, leads) = Units(locale);
        var said = text.AsSpan().Trim();
        foreach (var lead in leads)
        {
            if (said.StartsWith(lead, StringComparison.Ordinal))
            {
                said = said[lead.Length..];
                break;
            }
        }

        var digits = false;
        var signs = false;
        var word = new StringBuilder();
        foreach (var rune in said.EnumerateRunes())
        {
            // A word's vowel signs and joiners are in it and count for no letter of it.
            if (Rune.IsLetter(rune) || (word.Length > 0 && Joins(rune)))
            {
                if (!digits)
                {
                    return false;
                }

                word.Append(rune.ToString());
                continue;
            }

            if (!Unit(word, words))
            {
                return false;
            }

            word.Clear();
            digits |= Rune.IsDigit(rune);
            signs |= rune.Value is '-' or '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2212';
        }

        return Unit(word, words) && (digits || signs);
    }

    private static bool Joins(Rune rune)
        => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.Format;

    private static bool Unit(StringBuilder word, HashSet<string> words)
    {
        if (word.Length <= UnitLetters)
        {
            return true;
        }

        var said = word.ToString();
        return said.EnumerateRunes().Count(Rune.IsLetter) <= UnitLetters || words.Contains(said);
    }

    /// <summary>The words of the language's own units, and what may stand before a time.</summary>
    private static (HashSet<string> Words, string[] Leads) Units(Locale locale)
    {
        if (_units is { } known && known.Locale == locale)
        {
            return (known.Words, known.Leads);
        }

        var words = new HashSet<string>(LongUnits, StringComparer.Ordinal);
        string[] leads = [LocaleFormat.Am(locale), LocaleFormat.Pm(locale)];
        foreach (var from in Templates.Select(t => WithoutPlaces(Strings.Get(locale, t))).Concat(leads))
        {
            var word = new StringBuilder();
            foreach (var rune in from.EnumerateRunes())
            {
                if (Rune.IsLetter(rune) || (word.Length > 0 && Joins(rune)))
                {
                    word.Append(rune.ToString());
                }
                else
                {
                    words.Add(word.ToString());
                    word.Clear();
                }
            }

            words.Add(word.ToString());
        }

        _units = (locale, words, leads);
        return (words, leads);
    }

    /// <summary>A pattern without its placeholders: "{hours}h {minutes}m" is "h m".</summary>
    private static string WithoutPlaces(string pattern)
    {
        var text = new StringBuilder();
        var inside = false;
        foreach (var c in pattern)
        {
            inside = c == '{' || (inside && c != '}');
            text.Append(inside || c == '}' ? ' ' : c);
        }

        return text.ToString();
    }
}
