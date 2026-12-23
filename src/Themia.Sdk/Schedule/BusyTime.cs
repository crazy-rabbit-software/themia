using Themia.Core.Office;

namespace Themia.Sdk.Schedule;

/// <summary>[S-21860] A stretch of time, its end after its start.</summary>
public readonly record struct BusySpan(DateTimeOffset Start, DateTimeOffset End)
{
    public TimeSpan Length => End - Start;
}

/// <summary>[S-21862] How much is left: the events not over yet, and the time still booked.</summary>
public readonly record struct TimeLeft(int Count, TimeSpan Time);

/// <summary>[S-21863] Two events at one time: the one that starts later says it, the other is what it runs into.</summary>
public readonly record struct Overlap(CalendarEvent Later, CalendarEvent Earlier);

/// <summary>
/// [S-21860]..[S-21863] What the events already loaded say about the user's time: booked, free, left, overlapping. No provider's free/busy
/// is read, so every timed event is busy; a declined one is not, and an all-day one is no booked time. Two events at once are booked once.
/// Pure: the moment and the zone are arguments.
/// </summary>
public static class BusyTime
{
    /// <summary>[S-21861] The shortest gap that is said.</summary>
    public static readonly TimeSpan LeastGap = TimeSpan.FromMinutes(30);

    /// <summary>Whether <paramref name="item"/> takes up time.</summary>
    public static bool Counts(CalendarEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return !item.AllDay && !item.Declined;
    }

    /// <summary>Whether <paramref name="item"/> has ended at <paramref name="now"/>: an all-day one with its last day, one with no length once it has begun.</summary>
    public static bool Over(CalendarEvent item, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(zone);
        return item.AllDay
            ? item.EndDay <= DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime)
            : item.End > item.Start ? item.End <= now : item.Start < now;
    }

    /// <summary>[S-21860] The booked stretches from <paramref name="from"/> to <paramref name="to"/>, in order, events that overlap or touch as one.</summary>
    public static IReadOnlyList<BusySpan> Spans(IEnumerable<CalendarEvent> events, DateTimeOffset from, DateTimeOffset to)
    {
        ArgumentNullException.ThrowIfNull(events);
        var spans = new List<BusySpan>();
        foreach (var item in events.Where(e => Counts(e) && e.End > e.Start && e.End > from && e.Start < to).OrderBy(e => e.Start))
        {
            var start = item.Start > from ? item.Start : from;
            var end = item.End < to ? item.End : to;
            if (spans.Count > 0 && start <= spans[^1].End)
            {
                spans[^1] = spans[^1] with { End = end > spans[^1].End ? end : spans[^1].End };
            }
            else
            {
                spans.Add(new BusySpan(start, end));
            }
        }

        return spans;
    }

    /// <summary>[S-21860] The time booked from <paramref name="from"/> to <paramref name="to"/>, an overlap counted once.</summary>
    public static TimeSpan Booked(IEnumerable<CalendarEvent> events, DateTimeOffset from, DateTimeOffset to)
        => Spans(events, from, to).Aggregate(TimeSpan.Zero, (sum, span) => sum + span.Length);

    /// <summary>[S-21860] The time booked on <paramref name="day"/>.</summary>
    public static TimeSpan Booked(IEnumerable<CalendarEvent> events, DateOnly day, TimeZoneInfo zone)
    {
        var (from, to) = CalendarRules.FetchWindow(day, day, zone);
        return Booked(events, from, to);
    }

    /// <summary>
    /// [S-21860] A day's booked time by calendar (<see cref="CalendarEvent.SourceIndex"/>), the calendars in their order: an overlap goes to the
    /// event that began first, so the parts add up to <see cref="Booked(IEnumerable{CalendarEvent}, DateOnly, TimeZoneInfo)"/> exactly.
    /// </summary>
    public static IReadOnlyList<(int Source, TimeSpan Time)> BookedBySource(IEnumerable<CalendarEvent> events, DateOnly day, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        var (from, to) = CalendarRules.FetchWindow(day, day, zone);
        var times = new SortedDictionary<int, TimeSpan>();
        var reached = from;
        foreach (var item in events.Where(e => Counts(e) && e.End > from && e.Start < to).OrderBy(e => e.Start).ThenBy(e => e.SourceIndex))
        {
            var start = item.Start > reached ? item.Start : reached;
            var end = item.End < to ? item.End : to;
            if (end > start)
            {
                times[item.SourceIndex] = times.GetValueOrDefault(item.SourceIndex) + (end - start);
                reached = end;
            }
        }

        return [.. times.Select(t => (t.Key, t.Value))];
    }

    /// <summary>[S-21862] What is still to come of <paramref name="first"/> to <paramref name="last"/> at <paramref name="now"/>: the events not over (one under way counts, with what is left of it).</summary>
    public static TimeLeft Left(IEnumerable<CalendarEvent> events, DateOnly first, DateOnly last, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        var (from, to) = CalendarRules.FetchWindow(first, last, zone);
        var since = now > from ? now : from;
        if (since >= to)
        {
            return default;
        }

        var coming = events.Where(e => Counts(e) && e.Start < to && !Over(e, since, zone)).ToList();
        return new TimeLeft(coming.Count, Booked(coming, since, to));
    }

    /// <summary>
    /// [S-21861] The free stretches between <paramref name="day"/>'s events, <see cref="LeastGap"/> or longer: never before its first nor after
    /// its last, and with <paramref name="now"/> on that day only those still to come (the one it is in is <see cref="FreeUntil"/>'s).
    /// </summary>
    public static IReadOnlyList<BusySpan> Gaps(IEnumerable<CalendarEvent> events, DateOnly day, DateTimeOffset now, TimeZoneInfo zone)
    {
        var (from, to) = CalendarRules.FetchWindow(day, day, zone);
        var busy = Spans(events, from, to);
        var gaps = new List<BusySpan>();
        for (var i = 1; i < busy.Count; i++)
        {
            var gap = new BusySpan(busy[i - 1].End, busy[i].Start);
            if (gap.Length >= LeastGap && gap.Start >= now)
            {
                gaps.Add(gap);
            }
        }

        return gaps;
    }

    /// <summary>[S-21861] When the free time <paramref name="now"/> is in ends: today's next start; null while an event runs or when none is left today.</summary>
    public static DateTimeOffset? FreeUntil(IEnumerable<CalendarEvent> events, DateTimeOffset now, TimeZoneInfo zone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var (_, to) = CalendarRules.FetchWindow(today, today, zone);
        var busy = Spans(events, now, to);
        return busy.Count > 0 && busy[0].Start > now ? busy[0].Start : null;
    }

    /// <summary>[S-21861] When <paramref name="day"/>'s booked time ends (its own end, also where that is the next day); null on a day with none.</summary>
    public static DateTimeOffset? DoneAt(IEnumerable<CalendarEvent> events, DateOnly day, TimeZoneInfo zone)
    {
        var last = Timed(events, day, zone).Where(Counts).MaxBy(e => e.End);
        return last?.End;
    }

    /// <summary>[S-21862] The first event of <paramref name="day"/> that takes time (tomorrow's: "from 09:00"); null when there is none.</summary>
    public static CalendarEvent? First(IEnumerable<CalendarEvent> events, DateOnly day, TimeZoneInfo zone) => Timed(events, day, zone).FirstOrDefault(Counts);

    /// <summary>The timed events that show on <paramref name="day"/>, declined ones too, as they start; a tie by title, so no redraw swaps them.</summary>
    public static IEnumerable<CalendarEvent> Timed(IEnumerable<CalendarEvent> events, DateOnly day, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        return events
            .Where(e => !e.AllDay && CalendarRules.OccursOn(e, day, zone))
            .OrderBy(e => e.Start)
            .ThenBy(e => e.Subject, StringComparer.Ordinal)
            .ThenBy(e => e.Id, StringComparer.Ordinal);
    }

    /// <summary>
    /// [S-21863] The overlaps among <paramref name="events"/>, by the later one's start: one for each event that starts while another runs (the
    /// first such one), so of a pair only the later says it. Events that touch do not overlap; declined and all-day ones never do.
    /// </summary>
    public static IReadOnlyList<Overlap> Overlaps(IEnumerable<CalendarEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        var ordered = events
            .Where(e => Counts(e) && e.End > e.Start)
            .OrderBy(e => e.Start)
            .ThenBy(e => e.Subject, StringComparer.Ordinal)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();
        var found = new List<Overlap>();
        var running = new List<CalendarEvent>();
        foreach (var item in ordered)
        {
            running.RemoveAll(e => e.End <= item.Start);
            if (running.Count > 0)
            {
                found.Add(new Overlap(item, running[0]));
            }

            running.Add(item);
        }

        return found;
    }

    /// <summary>[S-21864] Whole days from <paramref name="today"/> to <paramref name="day"/>; negative for one gone by.</summary>
    public static int DaysUntil(DateOnly day, DateOnly today) => day.DayNumber - today.DayNumber;
}
