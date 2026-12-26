using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;

namespace Themia.Sdk.Schedule;

/// <summary>[S-21870] What a row of events is said with: the moment, the zone, the language, and what the config gives an event.</summary>
/// <param name="Colour">An event's calendar colour as #rrggbb; null: the accent (one calendar, none chosen).</param>
/// <param name="Calendar">The name of an event's calendar, said where nobody is named ("Home" gives "Home calendar"); null: not known.</param>
public sealed record EventScope(DateTimeOffset Now, TimeZoneInfo Zone, Locale Locale, Func<CalendarEvent, string?> Colour, Func<CalendarEvent, string?> Calendar)
{
    /// <summary>The day it is.</summary>
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);
}

/// <summary>[S-23342] The widths of a day's column of times: the widest on the user's clock, and without the half of the day.</summary>
public readonly record struct EventTimes(double Whole, double Brief);

/// <summary>[S-23342] An event that still runs beside a row's own: its lane, its colour, whether it is over, and where on the row's own time it ends (1: with it or after it).</summary>
/// <param name="GoesOn">It still runs when the next event begins.</param>
public readonly record struct EventBeside(int Lane, string? Colour, bool Quiet, double Ends, bool GoesOn);

/// <summary>[S-23342] What a row of one day's list knows of the day: the times' column, its lane among the events it overlaps, and where now is in it.</summary>
/// <param name="EndBrief">Its end without the half of the day.</param>
/// <param name="Lane">Its bar's place: 0, or further in while others run beside it.</param>
/// <param name="Beside">What began before it and still runs.</param>
/// <param name="GoesOn">It still runs when the next event begins: its bar goes on into that row.</param>
/// <param name="Now">How much of it has passed, 0 to 1, on the one row that marks now; null on every other.</param>
public sealed record EventTrack(EventTimes Times, string EndBrief = "", int Lane = 0, IReadOnlyList<EventBeside>? Beside = null, bool GoesOn = false, double? Now = null);

/// <summary>
/// [S-21870] One event (or birthday) as every list of the calendar and meeting widgets says it: its facts in words, its state, and nothing of
/// where they stand (<see cref="EventRowLayout"/>). An empty text is a fact it does not have.
/// </summary>
public sealed record EventRow
{
    /// <summary>The event; null for a birthday.</summary>
    public CalendarEvent? Event { get; init; }

    /// <summary>The birthday; null for an event.</summary>
    public Birthday? Birthday { get; init; }

    /// <summary>What it is called.</summary>
    public required string Name { get; init; }

    /// <summary>Of a span of days its last one, "until Sun"; empty for any other.</summary>
    public string Until { get; init; } = string.Empty;

    /// <summary>Its start, its end and its length: "11:00", "11:45", "45m". Empty for an entry of whole days.</summary>
    public string Start { get; init; } = string.Empty;

    /// <summary>Its start without the half of the day, "11:00" of "11:00 AM", for a row too narrow for both; the start itself on the 24-hour clock.</summary>
    public string Brief { get; init; } = string.Empty;

    public string End { get; init; } = string.Empty;

    public string Length { get; init; } = string.Empty;

    /// <summary>From when to when, "11:00–11:45 AM"; its start alone where it has no length.</summary>
    public string Range { get; init; } = string.Empty;

    /// <summary>Where: the whole place, then shorter ones by whole parts from its end ("Room 4.12 · Microsoft Teams", "Room 4.12"). Empty: none.</summary>
    public IReadOnlyList<string> Places { get; init; } = [];

    /// <summary>The organiser; empty: none named.</summary>
    public string Organizer { get; init; } = string.Empty;

    /// <summary>"Home calendar".</summary>
    public string Calendar { get; init; } = string.Empty;

    /// <summary>"in 18m" for the next event, "Now, 25m left" for a running one; empty for any other, and for a next one on a later day (its day's heading says when).</summary>
    public string Soon { get; init; } = string.Empty;

    /// <summary>The event it runs into (<see cref="BusyTime.Overlaps"/>) and that one's start; empty: none.</summary>
    public string Clash { get; init; } = string.Empty;

    public string ClashStart { get; init; } = string.Empty;

    /// <summary>Its colour bar, #rrggbb; null: the accent, and for a birthday the tertiary text.</summary>
    public string? Colour { get; init; }

    /// <summary>The one event that comes next (<see cref="NextMeetingRules.Pick"/>, a running one included): its name is strong.</summary>
    public bool Next { get; init; }

    public bool Running { get; init; }

    /// <summary>It has ended: quiet.</summary>
    public bool Over { get; init; }

    /// <summary>Declined: struck through and quiet, never next.</summary>
    public bool Declined { get; init; }

    /// <summary>An entry of whole days, or a birthday.</summary>
    public bool AllDay { get; init; }

    /// <summary>It has a link to join, and is not over.</summary>
    public bool Joins { get; init; }

    /// <summary>The part of its place that only names the service its link opens ("Microsoft Teams"); empty: none. Join says the same.</summary>
    public string Service { get; init; } = string.Empty;

    /// <summary>
    /// [S-21872] In a list the first row with a link, the running or the next meeting's: where that one has no Join, none has (<see cref="EventRows.Led"/>).
    /// Null on that row itself, on a row without a link and on a row that is no list's.
    /// </summary>
    public EventRow? Lead { get; init; }

    /// <summary>The row without its service's name: what it says where Join has that room.</summary>
    public EventRow WithoutService => Service.Length == 0 || Places.Count == 0
        ? this
        : this with { Places = EventRows.PlacesOf(string.Join(ScheduleWords.Dot, Places[0].Split(ScheduleWords.Dot).Where(p => p != Service))) };

    /// <summary>Joining is what the user needs now: from <see cref="NextMeetingRules.LeadIn"/> before its start until its end. Join takes the accent then only.</summary>
    public bool Near { get; init; }

    /// <summary>[S-23342] Its place in a day's list, whose rows say their times in a column; null in every other list.</summary>
    public EventTrack? Track { get; init; }

    /// <summary>Whether its text is quiet.</summary>
    public bool Quiet => Over || Declined;
}

/// <summary>[S-21871] What a line of a list of events is.</summary>
public enum EventLineKind
{
    /// <summary>A day's heading: no item.</summary>
    Heading,

    /// <summary>An event at its time: an item.</summary>
    Event,

    /// <summary>Free time between two events: no item, a quiet line.</summary>
    Free,

    /// <summary>An entry of whole days or a birthday, after the day's events: an item.</summary>
    AllDay,
}

/// <summary>[S-21871] One line of a list of events.</summary>
/// <param name="Text">A heading's day ("Tomorrow"), or a free line's words ("45m free").</param>
/// <param name="Unit">A heading's date after it ("Thu, Dec 24"); empty where the day's name says it.</param>
/// <param name="End">A heading's count at the right ("3 events · 1h 15m"); empty without events.</param>
/// <param name="Row">The event of an item; null for the other lines.</param>
public sealed record EventLine(EventLineKind Kind, DateOnly Day, string Text = "", string Unit = "", string End = "", EventRow? Row = null)
{
    /// <summary>Whether it is an item of the list, and not a heading or a quiet line between two.</summary>
    public bool IsItem => Kind is EventLineKind.Event or EventLineKind.AllDay;
}

/// <summary>[S-21871] What a list of events says beside its events.</summary>
/// <param name="Headings">Which days have a heading; <paramref name="TodayHeading"/> today's own (a card whose title is the day leaves it out).</param>
/// <param name="Gaps">Free time between today's events.</param>
/// <param name="AllDay">Entries of whole days and birthdays (the meetings have none).</param>
/// <param name="Over">Today's events that are over too.</param>
/// <param name="EachDay">[S-571] What lasts several days under every day it covers, with that day's part of it (the agenda); else once.</param>
public sealed record EventListing(bool Headings = true, bool TodayHeading = false, bool Gaps = false, bool AllDay = true, bool Over = false, bool EachDay = false);

/// <summary>[S-21870] [S-21871] The rows and the lines of lists of events, from the events loaded. Pure.</summary>
public static class EventRows
{
    private static readonly string[] PlaceParts = [ScheduleWords.Dot];

    /// <summary>[S-21870] <paramref name="item"/> as a row; <paramref name="next"/> is the event that comes next, <paramref name="clash"/> what it runs into.</summary>
    public static EventRow Of(CalendarEvent item, EventScope scope, CalendarEvent? next = null, CalendarEvent? clash = null, DateOnly? shownFrom = null, DateOnly? on = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(scope);
        var (locale, zone, now) = (scope.Locale, scope.Zone, scope.Now);
        var over = BusyTime.Over(item, now, zone);
        var calendar = scope.Calendar(item) is { Length: > 0 } named ? Strings.Format(locale, Str.Schedule_Calendar, ("name", named)) : string.Empty;
        var plain = new EventRow
        {
            Event = item,
            Name = NameOf(locale, item),
            Places = PlacesOf(item.Location),
            Organizer = item.Organizer?.Trim() ?? string.Empty,
            Calendar = calendar,
            Colour = scope.Colour(item),
            Over = over,
            Declined = item.Declined,
            AllDay = item.AllDay,
        };
        if (item.AllDay)
        {
            var last = item.EndDay.AddDays(-1);
            var first = shownFrom is { } from && from > item.FirstDay ? from : item.FirstDay;
            return last > first
                ? plain with { Until = Strings.Format(locale, Str.Schedule_Until, ("day", DayOf(locale, last, scope.Today))) }
                : plain;
        }

        // [S-571] Under one day of several it is that day's part: what is on now is said today, what comes next where it starts.
        var part = on is { } day ? PartOn(item, day, zone) : item;
        if (on is not null && !ReferenceEquals(part, item) && IsWholeDay(part, on.Value, zone))
        {
            var last = CalendarFit.LastDay(item, zone);
            return plain with { AllDay = true, Until = last > on ? Strings.Format(locale, Str.Schedule_Until, ("day", DayOf(locale, last, scope.Today))) : string.Empty };
        }

        var running = !over && !item.Declined && item.Start <= now && (on is null || on == scope.Today);
        var joins = item.JoinUrl is not null && !over && !item.Declined;
        var isNext = !over && !item.Declined && (on is null || on == CalendarRules.StartDay(item, zone)) && next is not null && CalendarShare.Key(next).Equals(CalendarShare.Key(item));
        var soonToday = CalendarRules.StartDay(item, zone) == scope.Today || ScheduleWords.Until(item.Start, now) < TimeSpan.FromHours(1);
        return plain with
        {
            Start = ScheduleWords.Clock(locale, part.Start, zone),
            Brief = ScheduleWords.Brief(locale, part.Start, zone),
            End = part.End > part.Start ? ScheduleWords.Clock(locale, part.End, zone) : string.Empty,
            Length = part.End > part.Start ? ScheduleWords.Length(locale, part.End - part.Start) : string.Empty,
            Range = ScheduleWords.Range(locale, part, zone),
            Soon = running ? ScheduleWords.NowLeft(locale, item, now) : isNext && soonToday ? ScheduleWords.When(locale, item, now, zone) : string.Empty,
            Clash = clash is null ? string.Empty : NameOf(locale, clash),
            ClashStart = clash is null ? string.Empty : ScheduleWords.Clock(locale, clash.Start, zone),
            Next = isNext,
            Running = running,
            Joins = joins,
            Service = joins && plain.Places.Count > 0 ? plain.Places[0].Split(ScheduleWords.Dot).FirstOrDefault(p => MeetingLinks.IsServiceName(p, item.JoinUrl!)) ?? string.Empty : string.Empty,
            Near = joins && item.Start - now <= NextMeetingRules.LeadIn,
        };
    }

    /// <summary>The part of a timed event that stands on <paramref name="day"/>, cut at its midnights.</summary>
    private static CalendarEvent PartOn(CalendarEvent item, DateOnly day, TimeZoneInfo zone)
    {
        var (from, to) = (CalendarDays.LocalMidnight(day, zone), CalendarDays.LocalMidnight(day.AddDays(1), zone));
        return item.Start >= from && item.End <= to ? item
            : item with { Start = item.Start > from ? item.Start : from, End = item.End < to ? item.End : to };
    }

    private static bool IsWholeDay(CalendarEvent part, DateOnly day, TimeZoneInfo zone)
        => part.Start == CalendarDays.LocalMidnight(day, zone) && part.End == CalendarDays.LocalMidnight(day.AddDays(1), zone);

    /// <summary>[S-21870] A birthday on <paramref name="day"/> as a row.</summary>
    public static EventRow Of(Birthday birthday, DateOnly day, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return new EventRow { Birthday = birthday, Name = ScheduleWords.Birthday(scope.Locale, birthday, day), AllDay = true, Over = day < scope.Today };
    }

    /// <summary>An event's name, or that it has none.</summary>
    public static string NameOf(Locale locale, CalendarEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return string.IsNullOrWhiteSpace(item.Subject) ? Strings.Get(locale, Str.Calendar_NoTitle) : item.Subject.Trim();
    }

    /// <summary>The wordings of a place, the whole first, then without its last part, and so on; no part is ever renamed.</summary>
    public static IReadOnlyList<string> PlacesOf(string? location)
    {
        var parts = (location ?? string.Empty).Split(PlaceParts, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return [.. Enumerable.Range(0, parts.Length).Select(i => string.Join(ScheduleWords.Dot, parts[..^i]))];
    }

    /// <summary>
    /// [S-21871] The lines of <paramref name="first"/> to <paramref name="last"/>, a day at a time: its heading, its events by their start with
    /// today's free time between them, then its entries of whole days and birthdays. What is over today is left out (<see cref="EventListing.Over"/>);
    /// an event or a trip over several days stands once, on the first of its days shown, or under each with its part (<see cref="EventListing.EachDay"/>); a day with nothing has no heading. At most
    /// <paramref name="most"/> items.
    /// </summary>
    public static IReadOnlyList<EventLine> Lines(
        IEnumerable<CalendarEvent> events,
        IEnumerable<Birthday> birthdays,
        DateOnly first,
        DateOnly last,
        EventScope scope,
        EventListing listing,
        int most = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(birthdays);
        ArgumentNullException.ThrowIfNull(scope);
        var all = events.ToList();
        var born = listing.AllDay ? birthdays.ToList() : [];
        var next = NextMeetingRules.Pick(all, scope.Now);
        var clashes = BusyTime.Overlaps(all).ToDictionary(o => CalendarShare.Key(o.Later), o => o.Earlier);
        var byDay = new Dictionary<DateOnly, List<CalendarEvent>>();
        foreach (var item in all)
        {
            var on = CalendarRules.StartDay(item, scope.Zone);
            on = on < first ? first : on;
            var until = CalendarFit.LastDay(item, scope.Zone);
            for (; on <= last && until >= on; on = listing.EachDay ? on.AddDays(1) : DateOnly.MaxValue)
            {
                (byDay.TryGetValue(on, out var list) ? list : byDay[on] = []).Add(item);
            }
        }

        var lines = new List<EventLine>();
        var items = 0;
        for (var day = first; day <= last && items < most; day = day.AddDays(1))
        {
            var on = byDay.GetValueOrDefault(day) ?? [];
            var today = day == scope.Today;
            var timed = BusyTime.Timed(on, day, scope.Zone).Where(e => listing.Over || !today || !BusyTime.Over(e, scope.Now, scope.Zone)).ToList();
            var rest = new List<EventRow>();
            var whole = listing.EachDay ? timed.Select(e => Of(e, scope, on: day)).Where(r => r.AllDay).ToList() : [];
            timed.RemoveAll(e => whole.Any(r => ReferenceEquals(r.Event, e)));
            if (listing.AllDay)
            {
                rest.AddRange(on.Where(e => e.AllDay).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal).Select(e => Of(e, scope, shownFrom: day)));
                rest.AddRange(whole);
                rest.AddRange(born.Where(b => BirthdayRules.OccursOn(b, day)).Select(b => Of(b, day, scope)));
            }

            if (timed.Count + rest.Count == 0)
            {
                continue;
            }

            if (listing.Headings && (!today || listing.TodayHeading))
            {
                lines.Add(Heading(all, day, scope));
            }

            var gaps = listing.Gaps && today ? BusyTime.Gaps(all, day, scope.Now, scope.Zone) : [];
            foreach (var item in timed)
            {
                if (items >= most)
                {
                    break;
                }

                if (lines.Count > 0 && lines[^1] is { Kind: EventLineKind.Event } && gaps.FirstOrDefault(g => g.End == item.Start) is { Length.Ticks: > 0 } gap
                    && lines[^1].Row?.Event is { } before && before.End <= gap.End)
                {
                    lines.Add(new EventLine(EventLineKind.Free, day, ScheduleWords.Free(scope.Locale, gap.Length)));
                }

                lines.Add(new EventLine(EventLineKind.Event, day, Row: Of(item, scope, next, clashes.GetValueOrDefault(CalendarShare.Key(item)), on: listing.EachDay ? day : null)));
                items++;
            }

            foreach (var row in rest.Take(most - items))
            {
                lines.Add(new EventLine(EventLineKind.AllDay, day, Row: row));
                items++;
            }
        }

        return Led(lines);
    }

    /// <summary>[S-21872] <paramref name="lines"/>, in the order of their time, each row with a link knowing the first of them (<see cref="EventRow.Lead"/>). Who leaves lines out of a list or changes its rows asks again.</summary>
    public static IReadOnlyList<EventLine> Led(IReadOnlyList<EventLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.FirstOrDefault(l => l.Row is { Joins: true })?.Row is not { } first)
        {
            return lines;
        }

        var lead = first with { Lead = null };
        var led = false;
        return [.. lines.Select(l =>
        {
            if (l.Row is not { Joins: true } row)
            {
                return l;
            }

            var leads = !led;
            led = true;
            return l with { Row = row with { Lead = leads ? null : lead } };
        })];
    }

    /// <summary>[S-21871] <paramref name="day"/>'s heading: "Tomorrow" and its date, a later day its date alone, and what is on it (of today, what is left).</summary>
    public static EventLine Heading(IEnumerable<CalendarEvent> events, DateOnly day, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var (locale, today) = (scope.Locale, scope.Today);
        var list = events as IReadOnlyCollection<CalendarEvent> ?? [.. events];
        var date = LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort);
        var name = Formatting.DayHeading(locale, day, today);
        var left = BusyTime.Left(list, day, day, scope.Now, scope.Zone);
        var count = BusyTime.Timed(list, day, scope.Zone).Count(BusyTime.Counts);
        var end = day == today
            ? left.Count > 0 ? ScheduleWords.Left(locale, left) : string.Empty
            : count > 0 ? ScheduleWords.Events(locale, count, BusyTime.Booked(list, day, scope.Zone)) : string.Empty;
        return new EventLine(EventLineKind.Heading, day, name, name == date ? string.Empty : date, end);
    }

    /// <summary>A span's last day: its weekday within the week, else its date.</summary>
    private static string DayOf(Locale locale, DateOnly day, DateOnly today)
        => BusyTime.DaysUntil(day, today) is >= 0 and < 7
            ? LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)
            : LocaleFormat.Date(locale, day, DateStyle.MonthDayShort);
}
