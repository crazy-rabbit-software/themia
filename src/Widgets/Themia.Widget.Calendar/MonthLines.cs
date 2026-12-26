using Themia.Core.Office;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-24646] What a day of a month says by name in the lines its cell has: in the order of the day. What a week repeats every day (a standup)
/// gives way before the day's own events. Pure.
/// </summary>
public static class MonthLines
{
    /// <summary>[S-24646] An event stands this many days of one week: every working day but one.</summary>
    public const int Daily = 4;

    /// <summary>
    /// The indices of <paramref name="entries"/> that stand in <paramref name="room"/> lines with the lines each has, in their order; the rest are
    /// the day's "+2". As many as the room has lines stand, those that give way least first; a name takes its second line only where all of them stand.
    /// </summary>
    public static IReadOnlyList<(int Index, int Lines)> Kept(IReadOnlyList<(int Lines, int Gives)> entries, int room)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var kept = Enumerable.Range(0, entries.Count).OrderBy(i => entries[i].Gives).Take(Math.Max(0, room)).Order().ToList();
        var spare = kept.Count == entries.Count ? room - kept.Count : 0;
        var said = new List<(int Index, int Lines)>();
        foreach (var i in kept)
        {
            var more = Math.Clamp(entries[i].Lines - 1, 0, spare);
            spare -= more;
            said.Add((i, 1 + more));
        }

        return said;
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
