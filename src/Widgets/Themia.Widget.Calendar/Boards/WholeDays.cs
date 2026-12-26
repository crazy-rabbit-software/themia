using Themia.Core.Office;
using Themia.Core.Widgets;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-24282] What lasts whole days in a week: one low row an event over its hours, one unbroken bar over all its days, two rows at the most; what a
/// day has beyond them is told in its second row ("+2"). No event, no row. Pure.
/// </summary>
/// <param name="Rows">The rows that stand, 0 to 2.</param>
/// <param name="Bars">The events that stand, by the index of their first and last shown day.</param>
/// <param name="More">What the days' second rows tell in place of an event, a day each.</param>
public sealed record WholeDays(int Rows, IReadOnlyList<WholeDays.Bar> Bars, IReadOnlyList<WholeDays.Rest> More)
{
    public readonly record struct Bar(CalendarEvent Event, int First, int Last, int Row);

    public readonly record struct Rest(int Day, IReadOnlyList<CalendarEvent> Events);

    /// <summary>The most rows: a third takes from the hours what one day alone asks for.</summary>
    public const int Most = 2;

    /// <summary>The whole-day events of the <paramref name="days"/> shown, a declined one left out; the longer of two that begin together first.</summary>
    public static WholeDays Of(IReadOnlyList<CalendarEvent> events, IReadOnlyList<DateOnly> days, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(days);
        var spans = events.Where(e => e.AllDay && !e.Declined)
            .Select(e => (Event: e, On: Enumerable.Range(0, days.Count).Where(d => CalendarRules.OccursOn(e, days[d], zone)).ToList()))
            .Where(s => s.On.Count > 0)
            .Select(s => (s.Event, First: s.On[0], Last: s.On[^1]))
            .OrderBy(s => s.First).ThenByDescending(s => s.Last)
            .ToList();
        var lanes = BoardLanes.Of([.. spans.Select(s => ((double)s.First, (double)s.Last + 1))]);

        // Where a day has more than the rows, its last row says so: an event that stood in that row there is told with the others, never cut in two.
        var full = spans.Where((_, i) => lanes[i].Lane >= Most).SelectMany(s => Enumerable.Range(s.First, s.Last - s.First + 1)).ToHashSet();
        bool Told(int i) => lanes[i].Lane >= Most || (lanes[i].Lane == Most - 1 && full.Any(d => d >= spans[i].First && d <= spans[i].Last));
        var bars = spans.Select((s, i) => (s, i)).Where(s => !Told(s.i)).Select(s => new Bar(s.s.Event, s.s.First, s.s.Last, lanes[s.i].Lane)).ToList();
        var told = spans.Where((_, i) => Told(i)).ToList();
        var more = Enumerable.Range(0, days.Count)
            .Select(d => new Rest(d, [.. told.Where(s => d >= s.First && d <= s.Last).Select(s => s.Event)]))
            .Where(r => r.Events.Count > 0).ToList();
        return new WholeDays(more.Count > 0 ? Most : bars.Count == 0 ? 0 : bars.Max(b => b.Row) + 1, bars, more);
    }
}
