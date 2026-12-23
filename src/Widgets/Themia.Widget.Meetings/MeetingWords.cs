using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-21910] What a Meeting's card says of one meeting, in the words every calendar widget uses (<see cref="ScheduleWords"/>): how long until it or
/// how long it still runs, its time and place, who with and what comes after it, and the days round it. Nothing is made up: a fact the event does
/// not hold is not said. Pure: the moment and the zone are arguments.
/// </summary>
public static class MeetingWords
{
    /// <summary>
    /// <paramref name="meeting"/> at the scope's moment, among <paramref name="events"/>; <paramref name="join"/> and <paramref name="track"/> are the
    /// sizes of the parts this rule does not know, <paramref name="then"/> whether meetings follow it.
    /// </summary>
    public static MeetingSaid Of(
        CalendarEvent meeting,
        IReadOnlyList<CalendarEvent> events,
        MeetingConfig config,
        EventScope scope,
        (double Width, double Height) join,
        double track,
        bool then,
        bool stale)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var (locale, now, zone) = (scope.Locale, scope.Now, scope.Zone);
        var running = NextMeetingRules.Phase(meeting, now) == MeetingPhase.Running;
        var places = Themia.Sdk.Parts.PartRules.Shows(config, MeetingDetail.Place) ? EventRows.PlacesOf(meeting.Location) : [];
        var facts = new List<FactRow>(2);
        if (Themia.Sdk.Parts.PartRules.Shows(config, MeetingDetail.Organizer) && meeting.Organizer?.Trim() is { Length: > 0 } organizer)
        {
            facts.Add(new FactRow(MeetingsStr.Meeting_With.Text(locale), FactValue.Plain(organizer)));
        }

        if (After(meeting, events, scope) is { Count: > 0 } after)
        {
            facts.Add(new FactRow(MeetingsStr.Meeting_After.Text(locale), after));
        }

        var length = (meeting.End - meeting.Start).TotalSeconds;
        var when = ScheduleWords.When(locale, meeting, now, zone);
        return new MeetingSaid(Leading(when), Name(meeting, locale))
        {
            Short = running ? Left(locale, meeting, now) : Until(locale, meeting, when, scope),
            Start = running ? Leading(when) : ScheduleWords.Clock(locale, meeting.Start, zone),
            Spans = running ? Running(locale, meeting, now, zone) : Coming(locale, meeting, scope),
            Places = places,
            Where = places.Count > 0 ? new FactRow(MeetingsStr.Meetings_Part_Note.Text(locale), [.. places.Select(FactValue.Plain)]) : null,
            Facts = facts,
            Days = Days(meeting, events, scope),
            Join = Joins(meeting, now) ? join : default,
            Track = track,
            Run = running && length > 0 ? Math.Clamp((now - meeting.Start).TotalSeconds / length, 0, 1) : null,
            Then = then,
            Stale = stale,
        };
    }

    /// <summary>What it is called, "No title" for one without.</summary>
    public static string Name(CalendarEvent meeting, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return string.IsNullOrWhiteSpace(meeting.Subject) ? Strings.Get(locale, Str.Calendar_NoTitle) : meeting.Subject.Trim();
    }

    /// <summary>[S-16963] Whether it has a Join: a link, and it is not over.</summary>
    public static bool Joins(CalendarEvent meeting, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return meeting.JoinUrl is not null && meeting.End > now;
    }

    /// <summary>Whether Join is what the user needs now: from five minutes before the start until the end.</summary>
    public static bool Near(CalendarEvent meeting, DateTimeOffset now) => Joins(meeting, now) && meeting.Start - now <= NextMeetingRules.LeadIn;

    /// <summary>[S-21911] The meetings after it as the lines of a list, the later days under their headings; what is not after it is not in it.</summary>
    public static IReadOnlyList<EventLine> Then(CalendarEvent meeting, IReadOnlyList<CalendarEvent> events, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(scope);
        var after = NextMeetingRules.After(events, meeting, scope.Now, scope.Zone).Select(CalendarShare.Key).ToHashSet();
        var first = CalendarRules.StartDay(meeting, scope.Zone);
        var kept = new List<EventLine>();
        foreach (var line in EventRows.Lines(events, [], first, scope.Today.AddDays(NextMeetingRules.DaysAhead), scope, new EventListing(AllDay: false)))
        {
            if (line.Row?.Event is { } item)
            {
                if (after.Contains(CalendarShare.Key(item)))
                {
                    kept.Add(line);
                }
            }
            else if (line.Kind == EventLineKind.Heading && line.Day != first)
            {
                // A day's heading nothing stood under goes with the next one's coming.
                if (kept.Count > 0 && kept[^1].Kind == EventLineKind.Heading)
                {
                    kept.RemoveAt(kept.Count - 1);
                }

                kept.Add(line);
            }
        }

        if (kept.Count > 0 && kept[^1].Kind == EventLineKind.Heading)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    /// <summary>"3 more today", beside the heading of the meetings after it; empty where the ones today are none, or the meeting is another day's.</summary>
    public static string MoreToday(IReadOnlyList<EventLine> then, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(then);
        ArgumentNullException.ThrowIfNull(scope);
        var count = then.Count(l => l.IsItem && l.Day == scope.Today);
        return count > 0 ? MeetingsStr.Meeting_MoreToday.Format(scope.Locale, ("count", LocaleFormat.Integer(scope.Locale, count))) : string.Empty;
    }

    /// <summary>[S-21912] How many of <paramref name="lines"/> stand whole in <paramref name="height"/>, a day's heading never the last.</summary>
    public static int Whole(IReadOnlyList<EventLine> lines, double height, double row)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var count = 0;
        for (var y = 0.0; count < lines.Count; count++)
        {
            y += lines[count].IsItem ? row : CardForms.Row;
            if (y > height)
            {
                break;
            }
        }

        while (count > 0 && !lines[count - 1].IsItem)
        {
            count--;
        }

        return count;
    }

    /// <summary>[S-21913] What a card says with no meeting to show: that nothing comes and how far it looked, or in the smallest that the user is free.</summary>
    public static MeetingSaid Nothing(Locale locale) => new(MeetingsStr.Meeting_None.Text(locale), MeetingsStr.Meeting_NoneReach.Format(locale, ("count", LocaleFormat.Integer(locale, NextMeetingRules.DaysAhead))))
    {
        Short = [FactValue.Plain(MeetingsStr.Meeting_Free.Text(locale)), FactValue.Plain(LocaleFormat.Integer(locale, 0))],
        Quiet = true,
    };

    /// <summary>[S-21913] The card while the first answer is out.</summary>
    public static MeetingSaid Waiting(string sentence) => new(sentence, string.Empty) { Short = [FactValue.Plain(sentence), FactValue.Plain("…")], Quiet = true };

    private static string Leading(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    /// <summary>"in 18m", then the timers' "18′"; a later day by its name, then its weekday, never a bare number that reads as minutes.</summary>
    private static IReadOnlyList<FactValue> Until(Locale locale, CalendarEvent meeting, string when, EventScope scope)
    {
        var until = ScheduleWords.Until(meeting.Start, scope.Now);
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        if (day != scope.Today && until >= TimeSpan.FromHours(1))
        {
            return [FactValue.Plain(when), FactValue.Plain(LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short))];
        }

        var length = ScheduleWords.Length(locale, until);
        return until < TimeSpan.FromHours(1)
            ? [FactValue.Of(when, length), FactValue.Figure(ShortSpan.One(locale, until))]
            : [FactValue.Of(when, length), FactValue.Figure(ShortSpan.One(locale, until))];
    }

    private static IReadOnlyList<FactValue> Left(Locale locale, CalendarEvent meeting, DateTimeOffset now)
    {
        var length = ScheduleWords.Length(locale, ScheduleWords.Until(meeting.End, now));
        return [FactValue.Of(MeetingsStr.Meeting_Left.Format(locale, ("time", length)), length), FactValue.Plain(Strings.Get(locale, Str.Schedule_Now))];
    }

    /// <summary>"25m left · ends 11:45", then "ends 11:45".</summary>
    private static IReadOnlyList<string> Running(Locale locale, CalendarEvent meeting, DateTimeOffset now, TimeZoneInfo zone)
    {
        var left = MeetingsStr.Meeting_Left.Format(locale, ("time", ScheduleWords.Length(locale, ScheduleWords.Until(meeting.End, now))));
        var ends = MeetingsStr.Meeting_Ends.Format(locale, ("time", ScheduleWords.Clock(locale, meeting.End, zone)));
        return [left + ScheduleWords.Dot + ends, left];
    }

    /// <summary>"11:00–11:45", then "11:00"; from the day after tomorrow on the day before it, which "in 3 days" does not name.</summary>
    private static IReadOnlyList<string> Coming(Locale locale, CalendarEvent meeting, EventScope scope)
    {
        var range = ScheduleWords.Range(locale, meeting, scope.Zone);
        var start = ScheduleWords.Clock(locale, meeting.Start, scope.Zone);
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        string[] ways = range == start ? [range] : [range, start];
        return BusyTime.DaysUntil(day, scope.Today) > 1 ? [Strings.Format(locale, Str.Meeting_DayTime, ("day", Formatting.DayHeading(locale, day, scope.Today)), ("time", range)), .. ways] : ways;
    }

    /// <summary>[S-21914] What comes after it on its day: free time of half an hour or more said first, then the next one by its name or its start; with none left today that.</summary>
    private static IReadOnlyList<FactValue> After(CalendarEvent meeting, IReadOnlyList<CalendarEvent> events, EventScope scope)
    {
        var (locale, zone) = (scope.Locale, scope.Zone);
        var day = CalendarRules.StartDay(meeting, zone);
        if (NextMeetingRules.After(events, meeting, scope.Now, zone).FirstOrDefault(e => CalendarRules.StartDay(e, zone) == day) is not { } next)
        {
            return day == scope.Today ? [FactValue.Plain(MeetingsStr.Meeting_AfterNone.Text(locale))] : [];
        }

        var thenName = MeetingsStr.Meeting_ThenWhat.Format(locale, ("what", Name(next, locale)));
        var thenTime = MeetingsStr.Meeting_ThenWhat.Format(locale, ("what", ScheduleWords.Clock(locale, next.Start, zone)));

        // What still runs when it ends takes the free time with it.
        var busy = BusyTime.Spans(events, meeting.Start, next.Start);
        var free = busy.Count > 0 ? next.Start - busy[^1].End : TimeSpan.Zero;
        if (free < BusyTime.LeastGap)
        {
            return [FactValue.Plain(thenName), FactValue.Plain(thenTime)];
        }

        var gap = ScheduleWords.Free(locale, free);
        return [FactValue.Plain($"{gap}, {thenName}"), FactValue.Plain($"{gap}, {thenTime}"), FactValue.Plain(gap)];
    }

    /// <summary>[S-21915] "Today: 3 more, done at 16:30" and "Tomorrow: 3 events, from 09:00"; a day with none is not said.</summary>
    private static IReadOnlyList<FactRow> Days(CalendarEvent meeting, IReadOnlyList<CalendarEvent> events, EventScope scope)
    {
        var (locale, zone, today) = (scope.Locale, scope.Zone, scope.Today);
        var rows = new List<FactRow>(2);
        var more = NextMeetingRules.After(events, meeting, scope.Now, zone).Count(e => CalendarRules.StartDay(e, zone) == today);
        if (more > 0 && BusyTime.DoneAt(events, today, zone) is { } done)
        {
            var count = MeetingsStr.Meeting_More.Format(locale, ("count", LocaleFormat.Integer(locale, more)));
            rows.Add(new FactRow(Formatting.DayHeading(locale, today, today), FactValue.Plain($"{count}, {ScheduleWords.DoneAt(locale, done, zone)}"), FactValue.Plain(count)));
        }

        var tomorrow = today.AddDays(1);
        if (BusyTime.First(events, tomorrow, zone) is { } first)
        {
            var count = ScheduleWords.Events(locale, BusyTime.Timed(events, tomorrow, zone).Count(BusyTime.Counts), TimeSpan.Zero);
            var from = MeetingsStr.Meeting_From.Format(locale, ("time", ScheduleWords.Clock(locale, first.Start, zone)));
            rows.Add(new FactRow(Formatting.DayHeading(locale, tomorrow, today), FactValue.Plain($"{count}, {from}"), FactValue.Plain(count)));
        }

        return rows;
    }
}
