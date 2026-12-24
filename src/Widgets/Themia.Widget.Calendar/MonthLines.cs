using Themia.Core.Office;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-21825] What a day of a month with events says in the lines its cell has: in the order of the day, a name on one line or two. What a week
/// repeats every day (a standup) is the first to give way, so the day's own events stand. Pure.
/// </summary>
public static class MonthLines
{
    /// <summary>A line's height, and the least column in which a start stands before its name.</summary>
    public const double Line = 16, TimesFrom = 136;

    /// <summary>[S-21825] An event stands this many days of one week: every working day but one.</summary>
    public const int Daily = 4;

    /// <summary>
    /// The indices of <paramref name="entries"/> that stand in <paramref name="room"/> lines, in their order; the rest are the day's "+2". An
    /// entry takes its <c>Lines</c>, or one, cut, where nothing else would stand.
    /// </summary>
    public static IReadOnlyList<int> Kept(IReadOnlyList<(int Lines, bool Daily)> entries, int room)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var kept = new List<int>();
        var left = room;
        foreach (var i in Enumerable.Range(0, entries.Count).OrderBy(i => entries[i].Daily))
        {
            if (entries[i].Lines <= left)
            {
                kept.Add(i);
                left -= entries[i].Lines;
            }
        }

        if (kept.Count == 0 && entries.Count > 0 && room > 0)
        {
            kept.Add(0);
        }

        return [.. kept.Order()];
    }

    /// <summary>[S-21825] Whether entries of <paramref name="lines"/> lines each stand in <paramref name="room"/> whole, none left over: what a day's starts wait for.</summary>
    public static bool StandWhole(IReadOnlyList<int> lines, int room)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return lines.Sum() <= room;
    }

    /// <summary>The names that stand on <see cref="Daily"/> days or more of the seven from <paramref name="weekStart"/>, at one time of day.</summary>
    public static IReadOnlySet<string> Repeated(IEnumerable<CalendarEvent> events, DateOnly weekStart, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        return events.Where(e => !e.AllDay)
            .Select(e => (e.Subject, On: TimeZoneInfo.ConvertTime(e.Start, zone).DateTime))
            .Where(e => DateOnly.FromDateTime(e.On) >= weekStart && DateOnly.FromDateTime(e.On) < weekStart.AddDays(7))
            .GroupBy(e => (e.Subject, e.On.TimeOfDay))
            .Where(g => g.Select(e => e.On.Date).Distinct().Count() >= Daily)
            .Select(g => g.Key.Subject)
            .ToHashSet(StringComparer.Ordinal);
    }
}
