using Themia.Core.Office;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>[S-21886] [S-21893] Hours of a field: which it covers, and where its events' blocks stand. Pure.</summary>
public static class BoardHours
{
    /// <summary>A block's top and height as drawn, and the height its time has.</summary>
    public readonly record struct Block(double Top, double Height, double True);

    /// <summary>
    /// The full hours from the first start to the last end of <paramref name="events"/> on <paramref name="days"/>. An event that began the day
    /// before does not pull the field to midnight: what is left of it is cut at the first hour, unless the day has nothing else.
    /// </summary>
    public static (int First, int End) Of(IEnumerable<CalendarEvent> events, IReadOnlyList<DateOnly> days, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(days);
        var (first, end, carried) = (24, 0, 0);
        var all = events.ToList();
        foreach (var day in days)
        {
            foreach (var item in all.Where(e => CalendarRules.OccursOn(e, day, zone)))
            {
                var to = (int)Math.Ceiling(DaySpan.Hour(item.End > item.Start ? item.End : item.Start, day, zone));
                if (CalendarRules.StartDay(item, zone) < day)
                {
                    carried = Math.Max(carried, to);
                    continue;
                }

                first = Math.Min(first, (int)Math.Floor(DaySpan.Hour(item.Start, day, zone)));
                end = Math.Max(end, to);
            }
        }

        first = first == 24 ? 0 : Math.Min(first, 23);
        end = Math.Max(end, carried);
        return (first, Math.Clamp(end, first + 1, 24));
    }

    /// <summary>
    /// The blocks of events from top to foot of each, <paramref name="least"/> high at least and one whole line under the one before: two that
    /// start together are both read. None passes <paramref name="foot"/>.
    /// </summary>
    public static IReadOnlyList<Block> Place(IReadOnlyList<(double From, double To)> events, double least, double foot)
    {
        ArgumentNullException.ThrowIfNull(events);
        var tops = new double[events.Count];
        var held = double.NegativeInfinity;
        for (var i = 0; i < events.Count; i++)
        {
            tops[i] = held = Math.Max(Math.Round(events[i].From), held + least);
        }

        // Pushed past the foot: up again from the last, each still a line over the next.
        var most = foot - least;
        for (var i = events.Count - 1; i >= 0; i--)
        {
            tops[i] = Math.Min(tops[i], most);
            most = tops[i] - least;
        }

        return [.. events.Select((e, i) =>
        {
            var time = Math.Max(0, Math.Round(e.To) - Math.Round(e.From) - 1);
            return new Block(tops[i], Math.Min(foot - tops[i], Math.Max(least, time)), time);
        })];
    }
}
