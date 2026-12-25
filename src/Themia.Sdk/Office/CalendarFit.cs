using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Office;

/// <summary>What a key does to the calendar ([S-1269], [S-2710]).</summary>
public enum CalendarKeyCommand
{
    None,

    /// <summary>One unit back: a month, a week, a day, a year, or a day of the agenda.</summary>
    Back,

    Forward,

    /// <summary>The cursor day a week back (month and week layouts).</summary>
    WeekBack,

    WeekForward,

    /// <summary>Back to today (the agenda's start).</summary>
    Today,

    /// <summary>Open the first event of the cursor day, none in the agenda.</summary>
    OpenFirst,
}

/// <summary>[S-2702] How much of a weekday's name a column header has room for.</summary>
public enum WeekdayLabel
{
    /// <summary>No header row: the day numbers need the height more.</summary>
    None,

    /// <summary>One letter ("M").</summary>
    Narrow,

    /// <summary>The two-letter initials ("Mo").</summary>
    Initials,

    /// <summary>The abbreviation ("Mon").</summary>
    Short,
}

/// <summary>
/// [S-2703] One item of a week row as a bar: the columns it covers (clipped to the row), the line
/// it sits on, and whether it runs on past either end of the row.
/// </summary>
public sealed record LaneItem(DayItem Item, int First, int Last, int Lane, bool ContinuesBefore, bool ContinuesAfter);

/// <summary>
/// [S-2700] The calendar's layout math: each configured layout fitted to the box it has. The widget
/// draws only the configured layout; at a small size the layout sheds detail within itself (a month
/// keeps being a month), it never becomes another one. Pure, so the thresholds are pinned by tests
/// rather than by eye. Sizes are the view's own slot (the card less its header), in DIPs; line
/// heights come from the type ramp, so the user's text size moves every threshold with it.
/// </summary>
public static class CalendarFit
{
    // ---- month ([S-2702]) ------------------------------------------------------------------------

    /// <summary>[S-572] A day's dot: the track's thickness, 4 from its neighbour and from the number.</summary>
    public const double Dot = FamilyShape.Track;

    // ---- bars ([S-2703]) ---------------------------------------------------------------------------

    /// <summary>The last local day an event shows on: an all-day one's last date, a timed one's last minute.</summary>
    public static DateOnly LastDay(CalendarEvent item, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(zone);

        if (item.AllDay)
        {
            return item.EndDay > item.FirstDay ? item.EndDay.AddDays(-1) : item.FirstDay;
        }

        if (item.End <= item.Start)
        {
            return CalendarRules.StartDay(item, zone);
        }

        // The end is exclusive: a meeting that ends at midnight does not show on the next day.
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.End.AddTicks(-1), zone).DateTime);
    }

    /// <summary>Whether an event covers more than one local day: a bar across a week's columns.</summary>
    public static bool IsMultiDay(CalendarEvent item, TimeZoneInfo zone)
        => LastDay(item, zone) > CalendarRules.StartDay(item, zone);

    /// <summary>
    /// [S-2703] A week row's items as bars on lines, so a multi-day event is one bar across its days
    /// rather than a copy in each cell. All-day and multi-day events and birthdays always; single-day
    /// timed events only when <paramref name="singleTimed"/> (the month, where every item is a chip
    /// line; the week lists those in its columns). Packed greedily from the first column, the
    /// longest first, so no two bars share a line on the same day and the fewest lines are used.
    /// </summary>
    public static IReadOnlyList<LaneItem> Bars(
        IEnumerable<CalendarEvent> events,
        IEnumerable<Birthday> birthdays,
        DateOnly first,
        int days,
        TimeZoneInfo zone,
        bool singleTimed)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(birthdays);

        days = Math.Max(1, days);
        var last = first.AddDays(days - 1);
        var spans = new List<(DayItem Item, DateOnly Start, DateOnly End, int Rank)>();

        foreach (var b in birthdays)
        {
            for (var day = first; day <= last; day = day.AddDays(1))
            {
                if (BirthdayRules.OccursOn(b, day))
                {
                    spans.Add((new DayItem(null, b), day, day, 0));
                }
            }
        }

        foreach (var e in events)
        {
            var start = CalendarRules.StartDay(e, zone);
            var end = LastDay(e, zone);
            if (end < first || start > last || (!e.AllDay && !singleTimed && end == start))
            {
                continue;
            }

            spans.Add((new DayItem(e, null), start, end, e.AllDay ? 1 : 2));
        }

        var ordered = spans
            .Select(s => (s.Item, s.Start, s.End, s.Rank, First: Column(s.Start), Last: Column(s.End)))
            .OrderBy(s => s.First)
            .ThenByDescending(s => s.Last - s.First)
            .ThenBy(s => s.Rank)
            .ThenBy(s => s.Item.Event?.Start ?? DateTimeOffset.MinValue)
            .ThenBy(s => s.Item.Event?.Subject ?? s.Item.Birthday?.Name, StringComparer.Ordinal)
            .ToList();

        var laneEnds = new List<int>();
        var result = new List<LaneItem>(ordered.Count);

        foreach (var s in ordered)
        {
            var lane = laneEnds.FindIndex(end => end < s.First);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(s.Last);
            }
            else
            {
                laneEnds[lane] = s.Last;
            }

            result.Add(new LaneItem(s.Item, s.First, s.Last, lane, s.Start < first, s.End > last));
        }

        return result;

        int Column(DateOnly day) => Math.Clamp(day.DayNumber - first.DayNumber, 0, days - 1);
    }

    // ---- week ([S-2704]) ---------------------------------------------------------------------------

    /// <summary>
    /// [S-2284] A week strip's chosen day: the selected day while it is in the week, else today
    /// while the week holds it, else the week's first day.
    /// </summary>
    public static DateOnly ChosenDay(DateOnly? selected, DateOnly first, int days, DateOnly today)
    {
        bool InWeek(DateOnly day) => day >= first && day.DayNumber < first.DayNumber + Math.Max(1, days);
        return selected is { } s && InWeek(s) ? s : InWeek(today) ? today : first;
    }

    // ---- year ([S-2707]) ---------------------------------------------------------------------------

    /// <summary>
    /// [S-2707] Every day from <paramref name="first"/> to <paramref name="last"/> that has something on
    /// it, with its items in a day's order ([S-570]): one pass over the events rather than one per
    /// day, since a year is 365 days of them.
    /// </summary>
    public static IReadOnlyDictionary<DateOnly, IReadOnlyList<DayItem>> ByDay(
        IEnumerable<CalendarEvent> events,
        IEnumerable<Birthday> birthdays,
        DateOnly first,
        DateOnly last,
        TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(birthdays);

        var byDay = new Dictionary<DateOnly, List<DayItem>>();
        void Add(DateOnly day, DayItem item)
        {
            if (!byDay.TryGetValue(day, out var list))
            {
                byDay[day] = list = [];
            }

            list.Add(item);
        }

        foreach (var b in birthdays)
        {
            for (var year = first.Year; year <= last.Year; year++)
            {
                if (BirthdayRules.OccurrenceIn(b, year) is { } on && on >= first && on <= last)
                {
                    Add(on, new DayItem(null, b));
                }
            }
        }

        foreach (var e in events
            .OrderBy(e => e.AllDay ? 0 : 1)
            .ThenBy(e => e.Start)
            .ThenBy(e => e.Subject, StringComparer.Ordinal))
        {
            var from = CalendarRules.StartDay(e, zone);
            var to = LastDay(e, zone);
            for (var day = from < first ? first : from; day <= to && day <= last; day = day.AddDays(1))
            {
                Add(day, new DayItem(e, null));
            }
        }

        return byDay.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<DayItem>)kv.Value);
    }

    /// <summary>[S-2707] The day cells of one small month: its weeks' days, null outside the month, six rows.</summary>
    public static IReadOnlyList<DateOnly?> MiniMonth(int year, int month, WeekStartDay start)
    {
        var first = new DateOnly(year, month, 1);
        var gridStart = CalendarDays.StartOfWeek(first, start);
        var cells = new DateOnly?[42];
        for (var i = 0; i < 42; i++)
        {
            var day = gridStart.AddDays(i);
            cells[i] = day.Month == month && day.Year == year ? day : null;
        }

        return cells;
    }

    // ---- keys ([S-2710]) ---------------------------------------------------------------------------

    /// <summary>
    /// [S-2710] One key map for every layout: Left / Right and Page Up / Page Down step the layout's
    /// own unit (a month, a week, a day, a year, the agenda's day); Up / Down move the cursor day a week
    /// in the month and week; Home goes to today; Enter opens the cursor day's first event. A year has
    /// no events to open; the agenda's cursor keys are its list's ([S-3652]).
    /// </summary>
    public static CalendarKeyCommand Key(WidgetKey key, CalendarStyle layout)
    {
        var weeks = layout is CalendarStyle.Month or CalendarStyle.Week;

        return key switch
        {
            WidgetKey.Left or WidgetKey.PageUp => CalendarKeyCommand.Back,
            WidgetKey.Right or WidgetKey.PageDown => CalendarKeyCommand.Forward,
            WidgetKey.Up when weeks => CalendarKeyCommand.WeekBack,
            WidgetKey.Down when weeks => CalendarKeyCommand.WeekForward,
            WidgetKey.Home => CalendarKeyCommand.Today,
            // [S-3652] [S-23340] The agenda's and the day's Enter is their list's: the row the cursor is on.
            WidgetKey.Enter when layout is not (CalendarStyle.Year or CalendarStyle.Agenda or CalendarStyle.Day) => CalendarKeyCommand.OpenFirst,
            _ => CalendarKeyCommand.None,
        };
    }
}
