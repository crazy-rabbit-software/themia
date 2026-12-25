using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meeting;

/// <summary>[S-16960] Which event the card shows, which ones its page offers, and what its tooltip says. Pure.</summary>
public static class MeetingItems
{
    /// <summary>A meeting's fingerprint: its account, its provider's id and its start (an id may be long).</summary>
    public static string Id(CalendarEvent meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return KitItems.Fingerprint($"{meeting.AccountId}|{meeting.Id}|{meeting.Start.UtcTicks}");
    }

    /// <summary>Whether <paramref name="item"/> is still to come or under way: a whole day until its last day is over.</summary>
    private static bool Ahead(CalendarEvent item, DateTimeOffset now, TimeZoneInfo zone) => !item.Declined && !BusyTime.Over(item, now, zone);

    /// <summary>
    /// [S-16960] The event shown at <paramref name="now"/>: the one picked while it is not over, else the next one
    /// (<see cref="NextMeetingRules.Pick"/>); null with nothing coming. [S-23352] An event of whole days is next only where no event with a time
    /// comes before its first day is over, one that has begun only where nothing else is coming.
    /// </summary>
    public static CalendarEvent? Pick(IEnumerable<CalendarEvent> events, MeetingConfig config, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        var all = events.Where(e => Ahead(e, now, zone)).ToList();
        if (config.Pick == MeetingPick.Chosen && all.FirstOrDefault(e => Id(e) == config.Chosen) is { } chosen)
        {
            return chosen;
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var timed = NextMeetingRules.Pick(all, now);
        var whole = all.Where(e => e.AllDay).OrderBy(e => e.FirstDay <= today).ThenBy(e => e.FirstDay).ThenBy(e => e.EndDay).ThenBy(e => e.Subject, StringComparer.Ordinal).FirstOrDefault();
        return timed is null || (whole is not null && whole.FirstDay > today && whole.FirstDay < CalendarRules.StartDay(timed, zone)) ? whole ?? timed : timed;
    }

    /// <summary>[S-16960] The events the page offers to pick: those not over, soonest first.</summary>
    public static IReadOnlyList<CalendarEvent> Upcoming(IEnumerable<CalendarEvent> events, DateTimeOffset now, TimeZoneInfo zone)
        => [.. (events ?? []).Where(e => Ahead(e, now, zone)).OrderBy(e => CalendarRules.StartDay(e, zone)).ThenBy(e => !e.AllDay).ThenBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal)];

    /// <summary>When it is, behind its name in the page's list: "11:00 AM", "Tomorrow, 9:15 AM", of a whole day its day.</summary>
    public static string When(Locale locale, CalendarEvent item, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.AllDay
            ? Formatting.DayHeading(locale, item.FirstDay, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime))
            : NextMeetingRules.Start(locale, item, now, zone);
    }

    /// <summary>What a meeting's tooltip says: its subject, when, where and who organised it.</summary>
    public static string Tooltip(CalendarEvent meeting, MeetingConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var row = EventRows.Of(meeting, scope);
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        var when = meeting.AllDay ? MeetingWords.Of(meeting, config, scope).Times[0] : day == scope.Today ? row.Range : Formatting.DayHeading(scope.Locale, day, scope.Today) + ScheduleWords.Dot + row.Range;
        var place = config.Says(MeetingDetail.Place) && row.Places.Count > 0 ? row.Places[0] : string.Empty;
        return string.Join(Environment.NewLine, new[] { row.Name, when, string.Join(ScheduleWords.Dot, new[] { place, config.Says(MeetingDetail.Organizer) ? row.Organizer : string.Empty }.Where(t => t.Length > 0)) }.Where(t => t.Length > 0));
    }
}
