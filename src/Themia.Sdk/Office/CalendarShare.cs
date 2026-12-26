using Themia.Core.Links;
using Themia.Core.Model;

namespace Themia.Core.Office;

/// <summary>
/// [S-3620]..[S-3625] What the calendar widgets on one view share through its links ([S-3300]): the
/// selected day, the range a widget was paged to, and the event under the pointer. The rules of who
/// follows what live here; the views only publish and draw.
/// </summary>
public static class CalendarShare
{
    /// <summary>[S-3623] An event's key across widgets: the same event in two widgets is the same key.</summary>
    public static EventLink Key(CalendarEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new EventLink(item.AccountId, item.CalendarId, item.Id);
    }

    /// <summary>The longest entry whose every day is told: a longer one is told by its first days.</summary>
    private const int MostDays = 62;

    /// <summary>
    /// [S-24530] What an event drawn on <paramref name="on"/> (null: on its own days) is on the links: itself, and it belongs to its days (the one it is
    /// drawn on first: that is the day the pointer on it tells) and to its organiser.
    /// </summary>
    public static IReadOnlyList<LinkTie> Ties(CalendarEvent item, TimeZoneInfo zone, DateOnly? on = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(zone);
        var first = item.AllDay ? item.FirstDay : CalendarRules.StartDay(item, zone);
        var last = item.AllDay ? item.EndDay.AddDays(-1)
            : item.End > item.Start ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.End.AddTicks(-1), zone).DateTime) : first;
        var days = Enumerable.Range(0, Math.Clamp(last.DayNumber - first.DayNumber + 1, 1, MostDays)).Select(first.AddDays);
        if (on is { } day)
        {
            days = days.Prepend(day).Distinct();
        }

        return LinkTie.All(
        [
            LinkTie.It(LinkTopics.HoveredEvent, Key(item)),
            .. days.Select(d => LinkTie.Of(LinkTopics.HoveredDate, new DateLink(d))),
            LinkTie.Of(LinkTopics.HoveredPerson, Person(item)),
        ]);
    }

    /// <summary>[S-3620] A click on a day: that day becomes the selection, or, when it is the selection, none.</summary>
    public static DateOnly? Toggle(DateOnly? selected, DateOnly day) => selected == day ? null : day;

    /// <summary>
    /// [S-11943] The person an event is on the view's links: its organiser, by the address where the provider
    /// gave one (so the same person as a mail's sender or a contact), else by the name it shows; none without one.
    /// </summary>
    public static PersonLink? Person(CalendarEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return LinkKeys.PersonLink(item.OrganizerAddress, item.Organizer);
    }

    /// <summary>
    /// [S-3621] The day a widget shows once <paramref name="selected"/> is the selection: the month,
    /// week, day and year bring it into view (their anchor becomes it, so a month pages only when the
    /// day is in another month); the agenda keeps its own range and scrolls to it instead ([S-3622]).
    /// </summary>
    public static DateOnly AnchorFor(CalendarStyle layout, DateOnly anchor, DateOnly selected)
        => layout == CalendarStyle.Agenda ? anchor : selected;

    /// <summary>
    /// [S-3624] Where an arrow moves the keyboard's day: from the selection when the widget shows it,
    /// else from the day it is anchored on, by <paramref name="days"/>.
    /// </summary>
    public static DateOnly Step(DateOnly? selected, bool selectedInView, DateOnly anchor, int days)
        => (selected is { } day && selectedInView ? day : anchor).AddDays(days);
}
