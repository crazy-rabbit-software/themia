using Microsoft.UI.Xaml;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3620]..[S-3625] [S-11923] The calendar's place on its view's links ([S-3300]): the selected day it
/// shares with the other calendar widgets there, the range it was paged to, and what of its days and events is
/// under a pointer ([S-24530]). Who follows what is Core (<see cref="CalendarShare"/>); this publishes,
/// listens and redraws. Without a board (a host with no view) the selection is the widget's own.
/// </summary>
internal sealed partial class CalendarView
{
    private readonly WidgetLinks _links = new();

    /// <summary>[S-24531] What is drawn of days and events now, each by what it is and belongs to.</summary>
    private readonly LinkLights _lights;

    /// <summary>[S-3620] The selected day, this widget's or another's on the view; also the keys' cursor day ([S-3624]).</summary>
    private DateOnly? _selected;

    /// <summary>[S-3622] A day the agenda's list goes to once it is laid.</summary>
    private DateOnly? _agendaJump;

    /// <summary>Whether the selected day is in the period on screen.</summary>
    private bool SelectedInView => _selected is { } day && InView(day);

    /// <summary>The topics followed, once; <see cref="WidgetLinks"/> watches them again on every join.</summary>
    private LinkLights FollowLinks()
    {
        // [S-3305] A view shown again: what was selected there is followed at once.
        _links.Follow(LinkTopics.SelectedDate, OnSelectedElsewhere);
        return new LinkLights(_links, LinkTopics.HoveredDate, LinkTopics.HoveredEvent, LinkTopics.HoveredPerson);
    }

    private void JoinLinks(LinkBoard? board) => _links.Join(board);

    /// <summary>Leave the board (Detach): this widget's hovers go with it, the selection stays ([S-3304]).</summary>
    private void LeaveLinks() => _links.Leave();

    /// <summary>
    /// [S-3620] Select a day (null: let the selection go), here and on the view: every calendar there
    /// follows it ([S-3621]).
    /// </summary>
    private void Select(DateOnly? day)
    {
        _selected = day;
        _links.Set(LinkTopics.SelectedDate, day is { } d ? new DateLink(d) : null);

        if (day is { } shown)
        {
            Follow(shown);
        }
        else
        {
            Render();
        }
    }

    /// <summary>[S-3620] A click on a day cell: select it, or let it go when it is the selection.</summary>
    private void ToggleDay(DateOnly day) => Select(CalendarShare.Toggle(_selected, day));

    private void OnSelectedElsewhere(DateLink? value)
    {
        // Joining tells the value held there: the same day as this widget's changes nothing.
        if (_detached || value?.Date == _selected)
        {
            return;
        }

        _selected = value?.Date;

        if (value is { } link)
        {
            Follow(link.Date);
        }
        else
        {
            Render();
        }
    }

    /// <summary>
    /// [S-3621] Bring the selected day into view: the month, week, day and year anchor on it (paging
    /// only when it is in another period), the agenda's list goes to it ([S-3622]).
    /// </summary>
    private void Follow(DateOnly day)
    {
        if (Layout == CalendarStyle.Agenda)
        {
            _agendaJump = day;
            Render();
            return;
        }

        var before = Range();
        _anchor = CalendarShare.AnchorFor(Layout, _anchor, day);

        // A selection in the period holding today keeps following today across midnight.
        _followToday = InView(Today);
        Render();

        if (Range() != before)
        {
            _ = RefreshAsync(force: false);
        }
    }

    /// <summary>[S-3625] Paged: say which days are on screen now. No other calendar moves for it.</summary>
    private void PublishRange()
    {
        if (!_links.Joined || Layout == CalendarStyle.Agenda)
        {
            return;
        }

        var (first, last) = Range();
        _links.Set(LinkTopics.VisibleRange, new RangeLink(first, last));
    }

    /// <summary>
    /// [S-11923] A day's cell: it publishes its day and has the hover fill while the pointer is on it. <paramref name="rest"/> puts back a face
    /// of its own (a selected day's fill).
    /// </summary>
    private void LinkDay(FrameworkElement element, DateOnly day, Action? rest = null) => _lights.Row(element, [Day(day)], rest: rest);

    /// <summary>[S-22927] A day whose room is not filled under the pointer (a square, a column of the week): it publishes its day alone.</summary>
    private void MarkDay(FrameworkElement element, DateOnly day) => _lights.Mark(element, [Day(day)]);

    /// <summary>What a day's face is drawn of beside its room (its number, its square, its booked time): it stands and steps back as the day.</summary>
    private T EchoDay<T>(T element, DateOnly day)
        where T : UIElement
    {
        _lights.Echo(element, [Day(day)]);
        return element;
    }

    /// <summary>[S-3623] An event drawn, on <paramref name="day"/> where it stands under one: itself, and of its days and its organiser.</summary>
    private void LinkEvent(FrameworkElement element, CalendarEvent item, DateOnly? day = null)
        => _lights.Mark(element, CalendarShare.Ties(item, TimeZoneInfo.Local, day));

    /// <summary>[S-15791] What is no event (a birthday, "+2"): it belongs to its day, and is nothing while an event is pointed at.</summary>
    private void LinkOther(FrameworkElement element, params IEnumerable<DateOnly> days)
        => _lights.Mark(element, days.Select(d => LinkTie.Of(LinkTopics.HoveredDate, new DateLink(d))));

    private static LinkTie? Day(DateOnly day) => LinkTie.It(LinkTopics.HoveredDate, new DateLink(day));
}
