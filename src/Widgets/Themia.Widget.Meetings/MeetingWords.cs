using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Time;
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
    /// <summary>What a figure of the card counts through: its widest words are what its place is judged by ([S-22444]).</summary>
    private static readonly TimeSpan Reach = TimeSpan.FromDays(1);

    /// <summary>
    /// <paramref name="meeting"/> at the scope's moment, among <paramref name="events"/>; <paramref name="join"/> and <paramref name="track"/> are the
    /// sizes of the parts this rule does not know, <paramref name="then"/> the lines of the meetings after it.
    /// </summary>
    public static MeetingSaid Of(
        CalendarEvent meeting,
        IReadOnlyList<CalendarEvent> events,
        MeetingConfig config,
        EventScope scope,
        (double Width, double Height) join,
        double track,
        IReadOnlyList<EventLine> then,
        bool stale)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var (locale, now, zone) = (scope.Locale, scope.Now, scope.Zone);
        var running = NextMeetingRules.Phase(meeting, now) == MeetingPhase.Running;
        var places = Themia.Sdk.Parts.PartRules.Shows(config, MeetingDetail.Place) ? EventRows.PlacesOf(meeting.Location) : [];
        ArgumentNullException.ThrowIfNull(then);
        var who = Themia.Sdk.Parts.PartRules.Shows(config, MeetingDetail.Organizer) && meeting.Organizer?.Trim() is { Length: > 0 } organizer
            ? new FactRow(MeetingsStr.Meeting_With.Text(locale), FactValue.Plain(organizer))
            : null;
        var (after, free) = After(meeting, events, scope);

        var length = (meeting.End - meeting.Start).TotalSeconds;
        var when = ScheduleWords.When(locale, meeting, now, zone);
        var counts = !running && Counts(meeting, scope);
        var ways = running ? Left(locale, ScheduleWords.Until(meeting.End, now)) : counts ? Until(locale, ScheduleWords.Until(meeting.Start, now)) : Day(locale, meeting, when, scope);
        var longest = HeldTime.LengthUnder(locale, Reach);
        var held = running ? Left(locale, longest) : counts ? Until(locale, longest) : ways;
        return new MeetingSaid(counts ? new Held(Leading(when), Leading(held[0].Text)) : new Held(Leading(when)), Name(meeting, locale))
        {
            Short = ways,

            // The timers' one figure is minutes at its widest.
            ShortHeld = running || counts ? [held[0].Text, held[1].Text, ShortSpan.One(locale, HeldTime.LengthUnder(locale, TimeSpan.FromHours(1)))] : [.. ways.Select(v => v.Text)],
            Start = running ? Leading(when) : ScheduleWords.Clock(locale, meeting.Start, zone),
            Spans = running ? Running(locale, meeting, now, zone) : Coming(locale, meeting, scope),
            Places = places,
            Where = MeetingsStr.Meetings_Part_Note.Text(locale),
            Who = who,
            After = after,
            Free = free,
            Days = Days(meeting, events, scope),
            Join = Joins(meeting, now) ? join : default,
            Track = track,
            Run = running && length > 0 ? Math.Clamp((now - meeting.Start).TotalSeconds / length, 0, 1) : null,
            Then = [.. then.Select(l => l.IsItem)],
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

    /// <summary>[S-21912] How many of <paramref name="lines"/> (a meeting, or a later day's heading) stand whole in <paramref name="height"/>, a day's heading never the last.</summary>
    public static int Whole(IReadOnlyList<bool> lines, double height, double row)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var count = 0;
        for (var y = 0.0; count < lines.Count; count++)
        {
            y += lines[count] ? row : CardForms.Row;
            if (y > height)
            {
                break;
            }
        }

        while (count > 0 && !lines[count - 1])
        {
            count--;
        }

        return count;
    }

    /// <summary>[S-21913] What a card says with no meeting to show: that nothing comes and how far it looked, or in the smallest that the user is free.</summary>
    public static MeetingSaid Nothing(Locale locale)
        => new(default, MeetingsStr.Meeting_NoneReach.Format(locale, ("count", LocaleFormat.Integer(locale, NextMeetingRules.DaysAhead))))
        {
            Nothing = [MeetingsStr.Meeting_None.Text(locale), MeetingsStr.Meeting_NoneShort.Text(locale), MeetingsStr.Meeting_Free.Text(locale)],
        };

    /// <summary>[S-21913] The card while the first answer is out: its word, quietly.</summary>
    public static MeetingSaid Waiting(string sentence) => new(default, string.Empty) { Nothing = [sentence], Waits = true };

    private static string Leading(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    /// <summary>Whether the card counts down to it: today, or within the hour; a later day is named.</summary>
    private static bool Counts(CalendarEvent meeting, EventScope scope)
        => CalendarRules.StartDay(meeting, scope.Zone) == scope.Today || ScheduleWords.Until(meeting.Start, scope.Now) < TimeSpan.FromHours(1);

    /// <summary>"in 18m", "18m", then the timers' "18′".</summary>
    private static IReadOnlyList<FactValue> Until(Locale locale, TimeSpan until)
    {
        var length = ScheduleWords.Length(locale, until);
        return [FactValue.Of(Strings.Format(locale, Str.Schedule_In, ("duration", length)), length), FactValue.Plain(length), FactValue.Figure(ShortSpan.One(locale, until))];
    }

    /// <summary>A later day by its name, then its weekday, never a bare number that reads as minutes.</summary>
    private static IReadOnlyList<FactValue> Day(Locale locale, CalendarEvent meeting, string when, EventScope scope)
        => [FactValue.Plain(when), FactValue.Plain(LocaleFormat.WeekdayName(locale, CalendarRules.StartDay(meeting, scope.Zone).DayOfWeek, NameWidth.Short))];

    /// <summary>"25m left", "25m", then the timers' "25′", under way: the card says those in the accent.</summary>
    private static IReadOnlyList<FactValue> Left(Locale locale, TimeSpan left)
    {
        var length = ScheduleWords.Length(locale, left);
        return [FactValue.Of(MeetingsStr.Meeting_Left.Format(locale, ("time", length)), length), FactValue.Plain(length), FactValue.Figure(ShortSpan.One(locale, left))];
    }

    /// <summary>"25m left · ends 11:45", then "25m left".</summary>
    private static IReadOnlyList<Held> Running(Locale locale, CalendarEvent meeting, DateTimeOffset now, TimeZoneInfo zone)
    {
        var ends = ScheduleWords.Dot + MeetingsStr.Meeting_Ends.Format(locale, ("time", ScheduleWords.Clock(locale, meeting.End, zone)));
        var (left, held) = (Left(locale, ScheduleWords.Until(meeting.End, now))[0].Text, Left(locale, HeldTime.LengthUnder(locale, Reach))[0].Text);
        return [new Held(left + ends, held + ends), new Held(left, held)];
    }

    /// <summary>"11:00–11:45", then "11:00"; from the day after tomorrow on the day before it, which "in 3 days" does not name.</summary>
    private static IReadOnlyList<Held> Coming(Locale locale, CalendarEvent meeting, EventScope scope)
    {
        var range = ScheduleWords.Range(locale, meeting, scope.Zone);
        var start = ScheduleWords.Clock(locale, meeting.Start, scope.Zone);
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        string[] ways = range == start ? [range] : [range, start];
        ways = BusyTime.DaysUntil(day, scope.Today) > 1 ? [Strings.Format(locale, Str.Meeting_DayTime, ("day", Formatting.DayHeading(locale, day, scope.Today)), ("time", range)), .. ways] : ways;
        return [.. ways.Select(w => new Held(w))];
    }

    /// <summary>
    /// [S-21914] What comes after it on its day: free time of half an hour or more said first, then the next one by its name or its start; with none
    /// left today that. Beside the meetings after it the free time alone, or nothing: they name the next one themselves.
    /// </summary>
    private static (FactRow? After, FactRow? Free) After(CalendarEvent meeting, IReadOnlyList<CalendarEvent> events, EventScope scope)
    {
        var (locale, zone) = (scope.Locale, scope.Zone);
        var day = CalendarRules.StartDay(meeting, zone);
        FactRow Row(params string[] ways) => new(MeetingsStr.Meeting_After.Text(locale), [.. ways.Select(FactValue.Plain)]);
        if (NextMeetingRules.After(events, meeting, scope.Now, zone).FirstOrDefault(e => CalendarRules.StartDay(e, zone) == day) is not { } next)
        {
            var none = day == scope.Today ? Row(MeetingsStr.Meeting_AfterNone.Text(locale)) : null;
            return (none, none);
        }

        var thenName = MeetingsStr.Meeting_ThenWhat.Format(locale, ("what", Name(next, locale)));
        var thenTime = MeetingsStr.Meeting_ThenWhat.Format(locale, ("what", ScheduleWords.Clock(locale, next.Start, zone)));

        // What still runs when it ends takes the free time with it.
        var busy = BusyTime.Spans(events, meeting.Start, next.Start);
        var free = busy.Count > 0 ? next.Start - busy[^1].End : TimeSpan.Zero;
        if (free < BusyTime.LeastGap)
        {
            return (Row(thenName, thenTime), null);
        }

        var gap = ScheduleWords.Free(locale, free);
        return (Row($"{gap}, {thenName}", $"{gap}, {thenTime}", gap), Row(gap));
    }

    /// <summary>[S-21915] "Today: done at 16:30", beside the meetings after it, whose heading counts them; with none left today nothing.</summary>
    private static IReadOnlyList<FactRow> Days(CalendarEvent meeting, IReadOnlyList<CalendarEvent> events, EventScope scope)
    {
        var (locale, zone, today) = (scope.Locale, scope.Zone, scope.Today);
        var more = NextMeetingRules.After(events, meeting, scope.Now, zone).Any(e => CalendarRules.StartDay(e, zone) == today);
        return more && BusyTime.DoneAt(events, today, zone) is { } done
            ? [new FactRow(Formatting.DayHeading(locale, today, today), FactValue.Plain(ScheduleWords.DoneAt(locale, done, zone)))]
            : [];
    }
}
