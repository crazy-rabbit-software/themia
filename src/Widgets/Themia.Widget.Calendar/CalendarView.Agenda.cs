using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-571] / [S-2709] [S-11540] The agenda: what is coming up, grouped by day, in pages of the config's
/// rows (one column, its lines), paged with the head's back and forward and the keys rather than scrolled. The rows are the kit's (<see cref="KitList"/>,
/// the schedule look on pages with day groups, [S-7035], [S-7036]); what an item says is
/// <see cref="AgendaSpec"/>'s.
/// </summary>
internal sealed partial class CalendarView
{
    /// <summary>
    /// The calendar's event rows: the kit's paged list, the agenda style's, and under a narrow week the
    /// chosen day's ([S-2285]): one row path.
    /// </summary>
    private readonly KitList _agenda;

    /// <summary>The agenda's items on screen by id, for the rows' hooks and Enter.</summary>
    private readonly Dictionary<string, DayItem> _agendaItems = new(StringComparer.Ordinal);

    /// <summary>
    /// The room over the rows: the inset the kit's list lifts itself by (it stands on a card's top edge, here on the head's
    /// foot), and the strip in the week strip ([S-2283]). A height, not a margin, so the rows stand on the family's spaces.
    /// </summary>
    private readonly Border _rowsTop = new() { Height = 0 };

    /// <summary>[S-20835] The room before the rows: the month's, where they stand beside it.</summary>
    private readonly ColumnDefinition _rowsBefore = new() { Width = new GridLength(0) };

    /// <summary>The rows under <see cref="_rowsTop"/>; with no background, so a click over the strip reaches it.</summary>
    private Grid RowsHost()
    {
        var host = new Grid();
        host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        host.ColumnDefinitions.Add(_rowsBefore);
        host.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        SetRow(_agenda, 1);
        SetColumn(_agenda, 1);
        host.Children.Add(_rowsTop);
        host.Children.Add(_agenda);
        return host;
    }

    private KitList NewAgenda(Themia.Sdk.WinUI.IWidgetHost host) => new(host, AgendaSpec.Spec, AgendaActions, RunAgenda)
    {
        Decorate = DecorateAgendaRow,
        DecorateHeading = (group, heading) =>
        {
            if (group.Day is { } day)
            {
                LinkRowDay(heading, day);
            }
        },
        Redrawing = ForgetRowDays,
        Visibility = Visibility.Collapsed,
        TakesStatus = false, // [S-20230] the head holds the state
    };

    private void DrawAgenda(double width, double height)
    {
        var today = Today;
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        var (first, last) = CalendarRules.ViewRange(CalendarStyle.Agenda, _anchor, today, _config.Period);
        var groups = CalendarRules.Agenda(Events, Birthdays, first, last, TimeZoneInfo.Local, agenda.EffectiveAgendaCount, _clock());
        var rows = groups.SelectMany(g => g.Items.Select(i => (g.Day, Item: i))).ToList();

        // [S-16458] Nothing in its whole range is the message in place of the list (WR-46); the first load says it loads.
        if (rows.Count == 0)
        {
            (_agendaPage, _agendaPages) = (0, 1);
            _agendaJump = null;
            ShowNothing(Ready ? CalendarStr.Calendar_NoUpcoming.Text() : Screen.Sentence);
            return;
        }

        _agendaItems.Clear();

        var showColors = ShowColors;
        var now = _clock();
        var items = new List<KitItem>(rows.Count);

        foreach (var (day, item) in rows)
        {
            var kit = AgendaSpec.In(AgendaSpec.Item(item, day, now, _selected, showColors ? MarkOf : null), width);
            _agendaItems[kit.Id] = item;
            items.Add(kit);
        }

        var area = RowsArea(width, height);
        // [S-11540] The config's rows and lines at every size: the height was made for them.
        (area, var plan) = PlanRows(area, new KitChoices(KitShow.None) { Rows = Themia.Widget.Calendar.CalendarSizing.AgendaShown(agenda) }, items.Count + groups.Count);

        _rowsBefore.Width = new GridLength(0);
        _rowsTop.Height = FamilySpace.ContentTop;
        _agenda.Visibility = Visibility.Visible;
        _agenda.Page = _agendaPage;
        _agenda.Show(items, plan, area, now);

        // [S-3622] A day selected on the view turns the agenda to the page that holds it.
        if (_agendaJump is { } jump)
        {
            _agendaJump = null;
            if (CalendarShare.AgendaPageOf([.. rows.Select(r => r.Day)], _agenda.PageStarts, jump) is { } page && page != _agenda.Page)
            {
                _agenda.Page = page;
                _agenda.Show(items, plan, area, now);
            }
        }

        _agendaPage = _agenda.Page;
        _agendaPages = _agenda.PageCount;
    }

    /// <summary>The box the kit's list draws its rows in, <paramref name="height"/> tall from the head's foot: the list counts the inset it is lifted by itself.</summary>
    private WidgetArea RowsArea(double width, double height)
        => _area with { Width = width, Height = Math.Max(0, height - FamilySpace.Inset), Scale = XamlRoot?.RasterizationScale ?? 1 };

    /// <summary>The rows' plan in <paramref name="area"/>, [S-20834] without the sliver of a last one: the area less it.</summary>
    private (WidgetArea Area, KitPlan Plan) PlanRows(WidgetArea area, KitChoices choices, int lines)
    {
        // [S-20933] A wide list in columns, a name never a card's width from its time.
        var columns = area.IsMeasured ? CalendarShown.Columns(_config, area.Width) : 1;
        KitPlan Plan(WidgetArea room) => KitPlanner.Plan(room, AgendaSpec.Spec, choices) with { Columns = columns, ColumnWidth = Math.Max(0, area.Width) / columns };
        var plan = Plan(area);
        var room = KitPlanner.ListHeight(area);
        var whole = area.IsMeasured ? CalendarSizing.Unslivered(room, plan.RowHeight, (int)Math.Ceiling(lines / (double)columns)) : room;
        if (whole >= room)
        {
            return (area, plan);
        }

        area = area with { Height = area.Height - (room - whole) };
        return (area, Plan(area));
    }

    // ---- the search ([S-20232]) ----------------------------------------------------------------------

    /// <summary>The page of what was found on screen, and how many the last draw had.</summary>
    private int _foundPage;
    private int _foundPages = 1;

    /// <summary>[S-20232] Whether the head's search has words in it: what it found stands in the face's place.</summary>
    private bool Finding => !string.IsNullOrWhiteSpace(Head.Query);

    private void OnSearch(string query)
    {
        _foundPage = 0;
        Render();
    }

    /// <summary>[S-20232] Enter or Down in the search: the first event on the page takes the cursor.</summary>
    private void PickFound()
    {
        if (Finding && _agendaItems.Count > 0)
        {
            _agenda.Focus(_agenda.PageStarts[_agenda.Page]);
        }
    }

    /// <summary>
    /// [S-20232] What the search found among the events loaded for the days on screen, in every style as the agenda draws its
    /// events, by day, the nearest first; nothing found says so in the quiet message.
    /// </summary>
    private void DrawFound(double width, double height)
    {
        var (first, last) = Range();
        var found = CalendarFind.Of(Head.Query, Events, Birthdays, first, last, Today, TimeZoneInfo.Local);
        if (found.Count == 0)
        {
            (_foundPage, _foundPages) = (0, 1);
            ShowNothing(Str.Kit_HeadNoMatch.Text());
            return;
        }

        var now = _clock();
        Func<CalendarEvent, string>? mark = ShowColors ? MarkOf : null;
        var items = new List<KitItem>(found.Count);
        _agendaItems.Clear();
        foreach (var (day, item) in found)
        {
            var row = AgendaSpec.In(AgendaSpec.Item(item, day, now, _selected, mark), width);
            _agendaItems[row.Id] = item;
            items.Add(row);
        }

        var area = RowsArea(width, height);
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        (area, var plan) = PlanRows(area, new KitChoices(KitShow.None) { Rows = CalendarSizing.AgendaShown(agenda) }, found.Count + found.Select(f => f.Day).Distinct().Count());
        _rowsBefore.Width = new GridLength(0);
        _rowsTop.Height = FamilySpace.ContentTop;
        _agenda.Visibility = Visibility.Visible;
        _agenda.Page = _foundPage;
        _agenda.Show(items, plan, area, now);
        _foundPage = _agenda.Page;
        _foundPages = _agenda.PageCount;
    }

    /// <summary>[S-566] An event's calendar colour as the user chose it, resolved at draw time so a settings change repaints at once.</summary>
    private string MarkOf(CalendarEvent item)
        => CalendarRules.ResolveColor(CalendarRules.ColorKey(item.AccountId, item.CalendarId), item.SourceIndex, _config.CalendarColors);

    /// <summary>
    /// What only the calendar knows of a row: its tooltip and its links across widgets ([S-3623]); the kit's list opens
    /// it ([S-3652]). [S-11965] A row is its event alone: never its organiser or the day it is listed under (its day's
    /// heading is that day).
    /// </summary>
    private void DecorateAgendaRow(KitItem item, FrameworkElement row)
    {
        if (_agendaItems.TryGetValue(item.Id, out var day) && day.Event is { } ev)
        {
            Describe(row, ev);
        }
    }

    /// <summary>[S-3652] A row's actions: Open, for an event with a page to open.</summary>
    private IReadOnlyList<KitAction> AgendaActions(KitItem item)
        => _agendaItems.TryGetValue(item.Id, out var day) ? AgendaSpec.Actions(day, day.Event is { } ev && Openable(ev)) : [];

    private void RunAgenda(KitItem item, KitAction action)
    {
        if (action.Id == AgendaSpec.OpenId && _agendaItems.TryGetValue(item.Id, out var day) && day.Event is { } ev)
        {
            Open(ev);
        }
    }

    /// <summary>[S-18670] A list with nothing to show: the quiet message saying <paramref name="sentence"/> in its rows' place, under the head.</summary>
    private MessageView ShowNothing(string sentence)
    {
        HideAgenda();
        var none = new MessageView { Margin = default };
        none.Show(StatusKind.Empty, Themia.App.Shell.Glyphs.Calendar, sentence);
        _content.Children.Add(none);
        return none;
    }

    /// <summary>Take the agenda's rows down (another style, or a state with no list).</summary>
    private void HideAgenda()
    {
        _agenda.Clear();
        _agenda.Visibility = Visibility.Collapsed;
        _agendaItems.Clear();
    }
}
