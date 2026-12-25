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
/// <param name="Least">The same for the least card: "18′", "2h", "Tue".</param>
/// <param name="Start">Its start, with the day before it where <paramref name="Until"/> does not name it.</param>
/// <param name="Times">When it is, the longest wording first: "11:00–11:45 AM", "11:00 AM".</param>
/// <param name="Places">Where it is, the longest wording first; none: not said.</param>
/// <param name="Joins">Whether it has a Join.</param>
/// <param name="Waiting">What stands in its place while the first answer is out.</param>
public sealed record MeetingSays(string Name, string Until, string Held, string Brief, string Least, string Start, IReadOnlyList<string> Times, IReadOnlyList<string> Places, bool Joins, string Waiting = "");

/// <summary>
/// [S-22940] What the Next meeting says of one meeting, in the words every calendar widget uses (<see cref="ScheduleWords"/>). Nothing is made up: a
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
        var start = ScheduleWords.Clock(locale, meeting.Start, zone);
        var range = ScheduleWords.Range(locale, meeting, zone);
        IReadOnlyList<string> times = range == start ? [range] : [range, start];
        if (BusyTime.DaysUntil(day, scope.Today) > 1)
        {
            // "in 3 days" does not name the day.
            string Dayed(string time) => Strings.Format(locale, Str.Meeting_DayTime, ("day", Formatting.DayHeading(locale, day, scope.Today)), ("time", time));
            (start, times) = (Dayed(start), [.. times.Select(Dayed), .. times]);
        }

        var says = new MeetingSays(Name(meeting, locale), string.Empty, string.Empty, string.Empty, string.Empty, start, times,
            config.Says(MeetingDetail.Place) ? EventRows.PlacesOf(meeting.Location) : [], Joins(meeting, now));

        // Its place is judged by the widest it gets counting down, the minutes of the last hour apart ([S-22444]).
        string Longest(TimeSpan of) => ScheduleWords.Length(locale, HeldTime.LengthUnder(locale, of < TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : TimeSpan.FromDays(1)));
        if (NextMeetingRules.Phase(meeting, now) == MeetingPhase.Running)
        {
            var rest = ScheduleWords.Until(meeting.End, now);
            var left = ScheduleWords.Length(locale, rest);
            string Left(string length) => MeetingStr.Meeting_Left.Format(locale, ("time", length));
            return says with { Until = Left(left), Held = Left(Longest(rest)), Brief = left, Least = ShortSpan.One(locale, rest) };
        }

        var until = ScheduleWords.Until(meeting.Start, now);
        if (day == scope.Today || until < TimeSpan.FromHours(1))
        {
            var length = ScheduleWords.Length(locale, until);
            string In(string time) => Strings.Format(locale, Str.Schedule_In, ("duration", time));
            return says with { Until = In(length), Held = In(Longest(until)), Brief = length, Least = ShortSpan.One(locale, until) };
        }

        // A later day by its name, on the least card its weekday: never a bare number that reads as minutes.
        var when = ScheduleWords.When(locale, meeting, now, zone);
        var weekday = LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short);
        return says with { Until = when, Held = when, Brief = weekday, Least = weekday };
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
        return meeting.JoinUrl is not null && meeting.End > now;
    }

    /// <summary>Whether Join is what the user needs now: from five minutes before the start until the end.</summary>
    public static bool Near(CalendarEvent meeting, DateTimeOffset now) => Joins(meeting, now) && meeting.Start - now <= NextMeetingRules.LeadIn;
}
