using Themia.Core.Localization;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar;

/// <summary>[S-21837] The sentences of the calendars' cards that hold a time or a length: each the app's one wording (<see cref="ScheduleWords"/>) in a sentence of ours. Pure.</summary>
public static class CardWords
{
    /// <summary>"12h booked": the week strip's bar.</summary>
    public static string Booked(Locale locale, TimeSpan time) => CalendarStr.Calendar_Booked.Format(locale, ("time", ScheduleWords.Length(locale, time)));

    /// <summary>"3h today".</summary>
    public static string BookedToday(Locale locale, TimeSpan time) => CalendarStr.Calendar_BookedToday.Format(locale, ("time", ScheduleWords.Length(locale, time)));

    /// <summary>The most a day's booked time is expected to say, by which a card decides whether every day's stands.</summary>
    public static TimeSpan LongDay { get; } = new(9, 45, 0);

    /// <summary>A length in the least room: "3h", or whole where it is under an hour ("45m").</summary>
    public static string Hours(Locale locale, TimeSpan time)
        => ScheduleWords.Length(locale, time < TimeSpan.FromHours(1) ? time : TimeSpan.FromHours(Math.Round(time.TotalHours)));

    /// <summary>"Next at 11:00 AM", or in little room "Next 11:00 AM".</summary>
    public static string NextAt(Locale locale, DateTimeOffset start, TimeZoneInfo zone, bool brief = false)
        => (brief ? CalendarStr.Calendar_NextShort : CalendarStr.Calendar_NextAt).Format(locale, ("time", ScheduleWords.Clock(locale, start, zone)));

    /// <summary>
    /// A name in one line of <paramref name="room"/>: whole, else cut with an ellipsis, never right after a space or a hyphen: the word that would end so
    /// goes whole ("Budget…", not "Budget check-…").
    /// </summary>
    public static string Name(string name, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(wide);
        if (wide(name) <= room)
        {
            return name;
        }

        const string Cut = "\u2026";
        var ends = System.Globalization.StringInfo.ParseCombiningCharacters(name);
        for (var i = ends.Length - 1; i > 0; i--)
        {
            var kept = name[..ends[i]];
            if (wide(kept.TrimEnd() + Cut) > room)
            {
                continue;
            }

            if (kept[^1] is '-' or '\u2010' or '\u2011')
            {
                var word = kept.LastIndexOf(' ');
                kept = word > 0 ? kept[..word] : kept.TrimEnd('-', '\u2010', '\u2011');
            }

            return kept.TrimEnd() + Cut;
        }

        return name;
    }

    /// <summary>How many lines <paramref name="text"/> takes in <paramref name="room"/>, broken at its spaces alone (never at one that does not break); <paramref name="wide"/> measures.</summary>
    public static int Lines(string text, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(wide);
        var (lines, line) = (1, string.Empty);
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && wide(longer) > room)
            {
                (lines, line) = (lines + 1, word);
            }
            else
            {
                line = longer;
            }
        }

        return lines;
    }
}
