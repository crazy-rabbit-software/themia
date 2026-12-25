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

/// <summary>[S-16960] Which meeting the card shows, which ones its page offers, and what its tooltip says. Pure.</summary>
public static class MeetingItems
{
    /// <summary>A meeting's fingerprint: its account, its provider's id and its start (an id may be long).</summary>
    public static string Id(CalendarEvent meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        return KitItems.Fingerprint($"{meeting.AccountId}|{meeting.Id}|{meeting.Start.UtcTicks}");
    }

    /// <summary>A meeting: timed, not declined.</summary>
    private static bool IsMeeting(CalendarEvent e) => !e.AllDay && !e.Declined;

    /// <summary>
    /// [S-16960] The meeting a Meeting shows at <paramref name="now"/>: the one picked while it is not over, else the next one
    /// (<see cref="NextMeetingRules.Pick"/>); null with nothing coming.
    /// </summary>
    public static CalendarEvent? Pick(IEnumerable<CalendarEvent> events, MeetingConfig config, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(config);
        var all = events.Where(IsMeeting).ToList();
        if (config.Pick == MeetingPick.Chosen && all.FirstOrDefault(e => Id(e) == config.Chosen && e.End > now) is { } chosen)
        {
            return chosen;
        }

        return NextMeetingRules.Pick(all, now);
    }

    /// <summary>[S-16960] The meetings a Meeting's page offers to pick: those not over, soonest first.</summary>
    public static IReadOnlyList<CalendarEvent> Upcoming(IEnumerable<CalendarEvent> events, DateTimeOffset now)
        => [.. (events ?? []).Where(e => IsMeeting(e) && e.End > now).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal)];

    /// <summary>What a meeting's tooltip says: its subject, when, where and who organised it.</summary>
    public static string Tooltip(CalendarEvent meeting, MeetingConfig config, EventScope scope)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(scope);
        var row = EventRows.Of(meeting, scope);
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        var when = day == scope.Today ? row.Range : Formatting.DayHeading(scope.Locale, day, scope.Today) + ScheduleWords.Dot + row.Range;
        var place = config.Says(MeetingDetail.Place) && row.Places.Count > 0 ? row.Places[0] : string.Empty;
        return string.Join(Environment.NewLine, new[] { row.Name, when, string.Join(ScheduleWords.Dot, new[] { place, row.Organizer }.Where(t => t.Length > 0)) }.Where(t => t.Length > 0));
    }
}
