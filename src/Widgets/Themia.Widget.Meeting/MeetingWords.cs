using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meeting;

/// <summary>[S-22940] What the card says of its meeting.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Until">"in 18m", under way "25m left", "Tomorrow".</param>
/// <param name="Held">The widest <paramref name="Until"/> gets.</param>
/// <param name="Brief">The same for a small card: "18m", "Tue".</param>
/// <param name="Least">The same for the least card: "18′", "2h", "T".</param>
/// <param name="Start">Its start, with the day before it where <paramref name="Until"/> does not name it.</param>
/// <param name="Times">When it is, the longest wording first: "11:00–11:45 AM", "11:00 AM".</param>
/// <param name="Places">Where it is, the longest wording first; none: not said.</param>
/// <param name="Heads">What the title bar says at its end, the longest wording first, each with the widest it gets: "11:00–11:45 AM · in 18m", "in 18m".</param>
/// <param name="Rooms">Where it is without the service Join opens, the longest wording first: what stands beside Join.</param>
/// <param name="Who">Who organised it; empty: nobody named.</param>
/// <param name="Notes">What the organiser wrote about it; empty: nothing.</param>
/// <param name="Joins">Whether it has a Join.</param>
/// <param name="Waiting">What stands in its place while the first answer is out.</param>
public sealed record MeetingSays(string Name, string Until, string Held, string Brief, string Least, string Start, IReadOnlyList<string> Times, IReadOnlyList<string> Places, bool Joins, string Waiting = "")
{
    public IReadOnlyList<(string Text, string Held)> Heads { get; init; } = [];

    public IReadOnlyList<string> Rooms { get; init; } = [];

    public string Who { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}

/// <summary>
/// [S-22940] What the next event says of one meeting, in the words every calendar widget uses (<see cref="ScheduleWords"/>). Nothing is made up: a
/// fact the event does not hold is not said. Pure: the moment and the zone are arguments.
/// </summary>
public static class MeetingWords
{
    public static MeetingSays Of(CalendarEvent meeting, MeetingConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var (locale, now, zone) = (scope.Locale, scope.Now, scope.Zone);
        var day = CalendarRules.StartDay(meeting, zone);
        string Dayed(string time) => Strings.Format(locale, Str.Meeting_DayTime, ("day", Formatting.DayHeading(locale, day, scope.Today)), ("time", time));
        var row = EventRows.Of(meeting, scope);
        var placed = config.Says(MeetingDetail.Place);
        var says = new MeetingSays(Name(meeting, locale), string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, [], placed ? row.Places : [], Joins(meeting, now))
        {
            Rooms = placed ? row.WithoutService.Places : [],
            Who = config.Says(MeetingDetail.Organizer) ? row.Organizer : string.Empty,
            Notes = config.Says(MeetingDetail.Notes) ? meeting.Notes ?? string.Empty : string.Empty,
        };
        var weekday = LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short);
        var letter = LocaleFormat.WeekdayName(locale, (day < scope.Today ? scope.Today : day).DayOfWeek, NameWidth.Narrow);
        if (meeting.AllDay)
        {
            // [S-23352] A whole day has no time: its day, or its days, and that it is all day.
            var last = meeting.EndDay.AddDays(-1);
            var soon = day <= scope.Today ? Formatting.DayHeading(locale, scope.Today, scope.Today) : ScheduleWords.Day(locale, day, scope.Today);
            var brief = day <= scope.Today ? soon : weekday;
            string[] days = last > day ? [soon + ScheduleWords.Dot + CalendarRules.Range(day, last, locale), CalendarRules.Range(day, last, locale), soon] : [Dayed(Strings.Get(locale, Str.Schedule_AllDay)), soon];
            return says with { Until = soon, Held = soon, Brief = brief, Least = letter, Start = days[0], Times = days, Heads = [.. days.Append(brief).Distinct().Select(d => (d, d))] };
        }

        var start = ScheduleWords.Clock(locale, meeting.Start, zone);
        var range = ScheduleWords.Range(locale, meeting, zone);
        IReadOnlyList<string> bare = range == start ? [range] : [range, start];
        IReadOnlyList<string> times = bare;
        if (BusyTime.DaysUntil(day, scope.Today) > 1)
        {
            // "in 3 days" does not name the day.
            (start, times) = (Dayed(start), [.. bare.Select(Dayed), .. bare]);
        }

        says = says with { Start = start, Times = times };

        // Its place is judged by the widest it gets counting down, the minutes of the last hour apart ([S-22444]).
        string Longest(TimeSpan of) => ScheduleWords.Length(locale, HeldTime.LengthUnder(locale, of < TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : TimeSpan.FromDays(1)));
        if (NextMeetingRules.Phase(meeting, now) == MeetingPhase.Running)
        {
            var rest = ScheduleWords.Until(meeting.End, now);
            var left = ScheduleWords.Length(locale, rest);
            string Left(string length) => MeetingStr.Meeting_Left.Format(locale, ("time", length));
            return Counting(says with { Until = Left(left), Held = Left(Longest(rest)), Brief = left, Least = ShortSpan.One(locale, rest) }, Longest(rest));
        }

        var until = ScheduleWords.Until(meeting.Start, now);
        if (day == scope.Today || until < TimeSpan.FromHours(1))
        {
            var length = ScheduleWords.Length(locale, until);
            string In(string time) => Strings.Format(locale, Str.Schedule_In, ("duration", time));
            return Counting(says with { Until = In(length), Held = In(Longest(until)), Brief = length, Least = ShortSpan.One(locale, until) }, Longest(until));
        }

        // A later day by its name, on the least card its weekday or the letter of it: never a bare number that reads as minutes.
        var when = ScheduleWords.When(locale, meeting, now, zone);
        return says with { Until = when, Held = when, Brief = weekday, Least = letter, Heads = [.. bare.Select(Dayed).Append(when).Append(weekday).Select(t => (t, t))] };

        // [S-23351] When it is and how long until then, on one line; narrower the second alone, which is what changes.
        MeetingSays Counting(MeetingSays of, string longest) => of with { Heads = [.. bare.Select(t => (t + ScheduleWords.Dot + of.Until, t + ScheduleWords.Dot + of.Held)), (of.Until, of.Held), (of.Brief, longest)] };
    }

    /// <summary>[S-21913] The card while the first answer is out: its word, quietly.</summary>
    public static MeetingSays Waiting(string sentence) => new(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, [], [], false, sentence);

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
        return meeting.JoinUrl is not null && (meeting.AllDay || meeting.End > now);
    }

    /// <summary>Whether Join is what the user needs now: from five minutes before the start until the end.</summary>
    public static bool Near(CalendarEvent meeting, DateTimeOffset now) => Joins(meeting, now) && !meeting.AllDay && meeting.Start - now <= NextMeetingRules.LeadIn;
}
