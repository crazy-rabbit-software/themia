using Themia.Core.Office;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-20232] What the head's search finds in a calendar: the events and birthdays already loaded for the days on screen,
/// never another request. Pure.
/// </summary>
public static class CalendarFind
{
    /// <summary>
    /// The events whose subject or place holds every word of <paramref name="query"/> (root [S-18804]) and the birthdays whose
    /// name does, from <paramref name="first"/> to <paramref name="last"/>, by day: each event once, on its day nearest
    /// <paramref name="today"/>; today and the days after it first, in order, then the days gone by, the latest first. A
    /// day's items stand as a day lists them ([S-570]). Nothing typed finds nothing (the calendar shows its own face).
    /// </summary>
    public static IReadOnlyList<(DateOnly Day, DayItem Item)> Of(
        string? query,
        IEnumerable<CalendarEvent> events,
        IEnumerable<Birthday> birthdays,
        DateOnly first,
        DateOnly last,
        DateOnly today,
        TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(birthdays);
        ArgumentNullException.ThrowIfNull(zone);

        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var days = new Dictionary<DateOnly, (List<CalendarEvent> Events, List<Birthday> Birthdays)>();
        (List<CalendarEvent> Events, List<Birthday> Birthdays) On(DateOnly day)
            => days.TryGetValue(day, out var held) ? held : days[day] = ([], []);

        foreach (var e in events)
        {
            var from = CalendarRules.StartDay(e, zone);
            var to = CalendarFit.LastDay(e, zone);
            if (from > last || to < first || !HeadSearch.Matches(query, e.Subject, e.Location))
            {
                continue;
            }

            On(Nearest(from > first ? from : first, to < last ? to : last, today)).Events.Add(e);
        }

        foreach (var b in birthdays.Where(b => HeadSearch.Matches(query, b.Name)))
        {
            for (var year = first.Year; year <= last.Year; year++)
            {
                if (BirthdayRules.OccurrenceIn(b, year) is { } on && on >= first && on <= last)
                {
                    On(on).Birthdays.Add(b);
                }
            }
        }

        var order = days.Keys.Where(d => d >= today).Order().Concat(days.Keys.Where(d => d < today).OrderDescending());
        return [.. order.SelectMany(day => CalendarRules.DayItems(days[day].Events, days[day].Birthdays, day, zone).Select(item => (day, item)))];
    }

    /// <summary>The day from <paramref name="from"/> to <paramref name="to"/> nearest <paramref name="today"/>.</summary>
    private static DateOnly Nearest(DateOnly from, DateOnly to, DateOnly today) => today < from ? from : today > to ? to : today;
}
