using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Widget.Calendar.Boards;

namespace Themia.Widget.Calendar;

/// <summary>
/// [S-23340]..[S-23343] The day calendar: the agenda's list for one day (owner, 2026-12-25: "it should be more closely designed to those ones"). Its rows
/// say when they begin and end in a column before their colour; what overlaps stands in lanes, a longer gap is said, now is a line. Pure.
/// </summary>
/// <param name="Lines">Its items.</param>
/// <param name="Next">The first item not over, today; -1 with none and on another day.</param>
public sealed record DayTimeline(AgendaLines Lines, int Next)
{
    /// <summary>The most lanes drawn beside each other; an event past them shares the last.</summary>
    private const int Lanes = 3;

    /// <summary><paramref name="day"/>'s whole days first, then its events as they begin; declined ones are no part of it.</summary>
    public static DayTimeline Of(BoardFacts facts, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var (scope, zone, now, today) = (facts.Scope, facts.Scope.Zone, facts.Scope.Now, day == facts.Today);
        var times = Times(facts, day);
        var plain = new EventTrack(times);
        var rows = EventRows.Lines(facts.Events, facts.Birthdays, day, day, scope, new EventListing(Headings: false))
            .Where(l => l.Kind == EventLineKind.AllDay && !l.Row!.Declined).Select(l => l.Row! with { Track = plain }).ToList();
        var before = rows.Count;
        var events = Counted(facts, day);
        var lanes = BoardLanes.Of([.. events.Select(e => ((double)e.Start.UtcTicks, (double)e.End.UtcTicks))]);
        int Lane(int i) => Math.Min(lanes[i].Lane, Lanes - 1);
        bool GoesOn(int i, int past) => past + 1 < events.Count && events[i].End > events[past + 1].Start;

        // The mark of now stands in the one that began last of those that run.
        var running = today ? events.FindLastIndex(e => e.Start <= now && e.End > now) : -1;
        for (var i = 0; i < events.Count; i++)
        {
            var e = events[i];
            var own = (e.End - e.Start).TotalMinutes;
            var beside = Enumerable.Range(0, i).Where(j => events[j].End > e.Start && Lane(j) != Lane(i))
                .Select(j => new EventBeside(Lane(j), scope.Colour(events[j]), facts.Over(events[j]), own > 0 ? Math.Clamp((events[j].End - e.Start).TotalMinutes / own, 0, 1) : 1, GoesOn(j, i))).ToList();
            rows.Add(EventRows.Of(e, scope, facts.Next) with
            {
                Track = new EventTrack(times, ScheduleWords.Brief(scope.Locale, e.End, zone), Lane(i), beside, GoesOn(i, i), i == running && own > 0 ? (now - e.Start).TotalMinutes / own : null),
            });
        }

        // [S-23341] The line of now stands over what comes next while nothing runs; a gap still to come is said, on another day every one.
        var next = today ? events.FindIndex(e => !facts.Over(e)) : -1;
        var free = next >= 0 && events[next].Start > now;
        var gaps = BusyTime.Gaps(events, day, today ? now : DateTimeOffset.MinValue, zone);
        var items = AgendaLines.Rows(day, rows).Items.ToList();
        for (var i = 0; i < events.Count; i++)
        {
            var at = before + i;
            if (free && i == next)
            {
                items[at] = items[at] with { Now = ScheduleWords.Clock(scope.Locale, now, zone) };
            }

            if (i + 1 < events.Count && gaps.FirstOrDefault(g => g.End == events[i + 1].Start) is { Length.Ticks: > 0 } gap && !(free && i + 1 == next))
            {
                items[at] = items[at] with { After = ScheduleWords.Free(scope.Locale, gap.Length) };
            }
        }

        return new DayTimeline(new AgendaLines(items, [.. items.Select(_ => day)]), next < 0 ? -1 : before + next);
    }

    /// <summary>[S-22913] What the title bar says beside the day: "4 left", "Done", "Free"; of another day how many events it has.</summary>
    public static string Phrase(BoardFacts facts, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var count = Counted(facts, day).Count;
        if (count == 0)
        {
            return CalendarStr.Calendar_Board_FreeDay.Text(facts.Locale);
        }

        if (day != facts.Today)
        {
            return ScheduleWords.Events(facts.Locale, count, TimeSpan.Zero);
        }

        var left = BusyTime.Left(facts.Events, day, day, facts.Scope.Now, facts.Scope.Zone).Count;
        return left > 0 ? ScheduleWords.Left(facts.Locale, left) : CalendarStr.Calendar_Board_DoneShort.Text(facts.Locale);
    }

    /// <summary>[S-23344] The facts of <paramref name="day"/> alone, for the few words of a card with no room for its list.</summary>
    public static BoardFacts Only(BoardFacts facts, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return new BoardFacts(Counted(facts, day), [], facts.Scope, facts.Wide);
    }

    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day) => [.. BusyTime.Timed(facts.Events, day, facts.Scope.Zone).Where(BusyTime.Counts)];

    /// <summary>One column for every day, by the widest a time gets.</summary>
    private static EventTimes Times(BoardFacts facts, DateOnly day)
    {
        double Widest(Func<Core.Localization.Locale, DateTimeOffset, TimeZoneInfo, string> says) => new[] { 10, 20 }.Max(h =>
        {
            var at = day.ToDateTime(new TimeOnly(h, 0));
            return Math.Ceiling(facts.Wide(says(facts.Locale, new DateTimeOffset(at, facts.Scope.Zone.GetUtcOffset(at)), facts.Scope.Zone), FamilyType.Caption)) + 2;
        });
        return new EventTimes(Widest(ScheduleWords.Clock), Widest(ScheduleWords.Brief));
    }
}
