using Themia.Core.Localization;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar;

/// <summary>[S-21837] The sentences of the calendars' cards that hold a time or a length: each the app's one wording (<see cref="ScheduleWords"/>) in a sentence of ours. Pure.</summary>
public static class CardWords
{
    /// <summary>"Next at 11:00 AM", or in little room "Next 11:00 AM".</summary>
    public static string NextAt(Locale locale, DateTimeOffset start, TimeZoneInfo zone, bool brief = false)
        => (brief ? CalendarStr.Calendar_NextShort : CalendarStr.Calendar_NextAt).Format(locale, ("time", ScheduleWords.Clock(locale, start, zone)));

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
