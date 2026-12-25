using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;
using Themia.Widget.Calendar.Boards;

namespace Themia.App.Widgets;

/// <summary>
/// [S-571] [S-21898] The agenda: what is coming up, grouped by day, in one scrolled list which the head's back and forward turn by its days. The
/// list is the item base's (<see cref="ItemList"/>), its items are events' rows, what stands in it <see cref="AgendaLines"/>'.
/// </summary>
internal sealed partial class CalendarView
{
    /// <summary>[S-22900] An event's two lines.</summary>
    private static readonly ItemShape EventShape = new(Lead: false, Subtitle: true, End: false, Bar: false, Note: false) { Flow = ItemFlow.One, Tall = EventEntryLayout.Tall };

    /// <summary>[S-21898] The agenda and what a search found.</summary>
    private readonly ItemList _list;

    /// <summary>The list as last drawn; null while it is not.</summary>
    private AgendaLines? _listed;

    /// <summary>The event each of the list's rows shows now: the list draws other items in the same rows.</summary>
    private readonly Dictionary<FrameworkElement, CalendarEvent> _listRows = [];

    /// <summary>The rows that hear the pointer, each once.</summary>
    private readonly HashSet<FrameworkElement> _heard = [];

    private ItemList NewList(IWidgetHost host)
    {
        var list = new ItemList(host)
        {
            Margin = default,
            Visibility = Visibility.Collapsed,
            TakesStatus = false, // [S-20230] the head holds the state
            CanOpen = () => _surface is not { EditMode: true } && !_widgetHost.IsPreview,
            Opened = item => RunListed(item, AgendaSpec.OpenId),
            Acted = item => RunListed(item, AgendaSpec.JoinId),
            Menu = item => AgendaMenu.Of(ActionsOf(item), id => RunListed(item, id)),
            Decorate = DecorateListed,
            Redrawing = ForgetListed,
        };
        list.Scrolled += () => ShowNavigation(Ready);
        return list;
    }

    private void DrawAgenda()
    {
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        var facts = Facts();
        var height = _area.Height + FamilySpace.ContentTop;
        var lines = AgendaLines.Of(facts, facts.Today.AddDays(agenda.EffectiveAgendaDays - 1), agenda.EffectiveAgendaCount, titled: Head.Visibility == Visibility.Visible);

        // [S-16458] Nothing in its whole range is the message in place of the list (WR-46); the first load says it loads.
        if (lines.Items.Count == 0)
        {
            var room = MarkBoard(_area.Width, height);
            ShowNothing(Ready ? CalendarStr.Calendar_NoUpcoming.Text() : Screen.Sentence, new Thickness(0, room.Top, room.End, 0));
            return;
        }

        ShowList(lines);

        // [S-3622] A day selected on the view: the list goes there once it is laid.
        if (_agendaJump is not null)
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Jump);
        }
    }

    /// <summary>[S-23343] The day and the next event the day's list was last taken to; null while it is not on screen.</summary>
    private (DateOnly Day, string Next)? _dayShown;

    /// <summary>[S-23340] The day's list, under its title bar or alone.</summary>
    private void DrawDay()
    {
        var facts = Facts();
        var timeline = DayTimeline.Of(facts, _anchor);
        if (timeline.Lines.Items.Count == 0)
        {
            var room = MarkBoard(_area.Width, _area.Height + FamilySpace.ContentTop);
            ShowNothing(!Ready ? Screen.Sentence : _anchor == facts.Today ? CalendarStr.Calendar_Board_Nothing.Text() : CalendarStr.WidgetsA_Calendar_NoEvents.Text(), new Thickness(0, room.Top, room.End, 0));
            return;
        }

        ShowList(timeline.Lines);
        var shown = (_anchor, timeline.Next < 0 ? string.Empty : timeline.Lines.Items[timeline.Next].Id);
        if (shown != _dayShown)
        {
            _dayShown = shown;
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, StandDay);
        }
    }

    /// <summary>
    /// [S-23343] Another day, or what was next is over: the list stands at its start, or where what comes next would be out of sight there, at that. The user's own
    /// scroll stays in between.
    /// </summary>
    private void StandDay()
    {
        if (!_detached && _dayShown is { } shown && _listed is { } lines)
        {
            var next = lines.Items.ToList().FindIndex(i => i.Id == shown.Next);
            _list.GoTo(next < 0 || _list.InFirstView(next) ? 0 : next);
        }
    }

    private void Jump()
    {
        if (!_detached && _agendaJump is { } day && _listed is { } lines)
        {
            _agendaJump = null;
            _list.GoTo(lines.First(day));
        }
    }

    private void ShowList(AgendaLines lines)
    {
        _listed = lines;

        // [S-20930] The mark of a failed sync has its own room beside a list without a head.
        var marked = Marked;
        _list.Margin = new Thickness(0, 0, marked ? CalendarForms.MarkRoom : 0, 0);
        if (marked)
        {
            MarkAt(_area.Width - KitStatus.Side - 1, FamilySpace.S1, _area.Width);
        }

        _list.Arrangement = ItemStyle.List;
        _list.Visibility = Visibility.Visible;
        _list.Size(marked ? _area with { Width = _area.Width - CalendarForms.MarkRoom } : _area);
        _list.Show(lines.Items, new ItemDraw([], EventShape));
    }

    /// <summary>[S-21898] Back or forward in the list: to its days' first items, at its ends as far as it goes.</summary>
    private void Turn(int direction)
    {
        if (_listed is { } lines)
        {
            var to = lines.Step(_list.Top, direction);
            _list.GoTo(to >= 0 ? to : direction > 0 ? lines.Items.Count - 1 : 0);
        }
    }

    // ---- the search ([S-20232]) ----------------------------------------------------------------------

    /// <summary>[S-20232] Whether the head's search has words in it: what it found stands in the face's place.</summary>
    private bool Finding => !string.IsNullOrWhiteSpace(Head.Query);

    private void OnSearch(string query)
    {
        Render();
        _list.GoTo(0);
    }

    /// <summary>[S-20232] Enter or Down in the search: the first event takes the cursor.</summary>
    private void PickFound()
    {
        if (Finding && _list.WantsKeys)
        {
            _list.Point(0);
        }
    }

    /// <summary>
    /// [S-20232] What the search found among the events loaded for the days on screen, in every style as the agenda draws its
    /// events, by day, the nearest first; nothing found says so in the quiet message.
    /// </summary>
    private void DrawFound()
    {
        _dayShown = null;
        var (first, last) = Range();
        var found = CalendarFind.Of(Head.Query, Events, Birthdays, first, last, Today, TimeZoneInfo.Local);
        if (found.Count == 0)
        {
            ShowNothing(Str.Kit_HeadNoMatch.Text());
            return;
        }

        ShowList(AgendaLines.Found(Facts(), found));
    }

    /// <summary>[S-566] An event's calendar colour as the user chose it, resolved at draw time so a settings change repaints at once.</summary>
    private string MarkOf(CalendarEvent item)
        => CalendarRules.ResolveColor(CalendarRules.ColorKey(item.AccountId, item.CalendarId), item.SourceIndex, _config.CalendarColors);

    // ---- its items --------------------------------------------------------------------------------------

    /// <summary>
    /// What only the calendar knows of a row: its tooltip and its links across widgets ([S-3623]). [S-11965] A row is its event alone, never the day it
    /// is listed under.
    /// </summary>
    private void DecorateListed(Item item, FrameworkElement row)
    {
        if (item.Event?.Event is not { } ev)
        {
            LinkOther(row);
            return;
        }

        ToolTipService.SetToolTip(row, Describe(ev));
        _listRows[row] = ev;
        DrawnEvent(row, ev);
        if (_heard.Add(row))
        {
            row.PointerEntered += (_, _) => PointAt(_listRows.GetValueOrDefault(row));
            row.PointerExited += (_, _) => PointAt(null);
        }
    }

    /// <summary>The list draws its items again: what its rows showed is forgotten.</summary>
    private void ForgetListed()
    {
        _eventElements.RemoveAll(drawn => _listRows.ContainsKey(drawn.Element));
        _otherMarks.RemoveAll(mark => mark is ItemView);
        _listRows.Clear();
        _heard.RemoveWhere(row => row.Parent is null); // taken down
    }

    private IReadOnlyList<KitAction> ActionsOf(Item item)
        => item.Event is { Event: { } ev } row ? AgendaSpec.Actions(Openable(ev), row.Joins) : [];

    /// <summary>[S-3652] [S-21874] Open an item's event, or join its meeting, where it has that.</summary>
    private void RunListed(Item item, string? id)
    {
        if (_detached || item.Event is not { Event: { } ev } row || !ActionsOf(item).Any(a => a.Id == id))
        {
            return;
        }

        if (id == AgendaSpec.JoinId)
        {
            Join(row);
        }
        else
        {
            Open(ev);
        }
    }

    /// <summary>[S-18670] A list with nothing to show: the quiet message saying <paramref name="sentence"/> in its rows' place, under the head, in every size; <paramref name="room"/>: what it keeps free for the mark of a failed sync.</summary>
    private void ShowNothing(string sentence, Thickness room = default)
    {
        HideList();
        var none = new MessageView { Margin = room };
        none.Show(StatusKind.Empty, sentence, shorter: Ready ? [Str.Message_Nothing.Text()] : null);
        _content.Children.Add(none);
    }

    /// <summary>Take the list down (another kind of face, or a state with no list).</summary>
    private void HideList()
    {
        if (_listed is not null)
        {
            _listed = null;
            _dayShown = null;
            _list.Show([], new ItemDraw([], EventShape));
        }

        _list.Visibility = Visibility.Collapsed;
    }
}
