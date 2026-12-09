using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-571] / [S-2709] [S-11540] The agenda: what is coming up, grouped by day, in pages of the config's
/// rows (one column, its lines), paged with the card menu's back and forward and the keys rather than scrolled. The rows are the kit's (<see cref="KitList"/>,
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
    /// The room over the rows: none in the agenda, the strip and its gap in a narrow week ([S-2283]).
    /// A height, not a margin, so the rows stand on the family's spaces.
    /// </summary>
    private readonly Border _rowsTop = new() { Height = 0 };

    /// <summary>The rows under <see cref="_rowsTop"/>; with no background, so a click over the strip reaches it.</summary>
    private Grid RowsHost()
    {
        var host = new Grid();
        host.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        host.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_agenda, 1);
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
    };

    private void DrawAgenda(double width, double height)
    {
        var today = Today;
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        var (first, last) = CalendarRules.ViewRange(CalendarStyle.Agenda, _anchor, today, _config.Period);
        var groups = CalendarRules.Agenda(Events, Birthdays, first, last, TimeZoneInfo.Local, agenda.EffectiveAgendaCount, _clock());
        var rows = groups.SelectMany(g => g.Items.Select(i => (g.Day, Item: i))).ToList();

        _agendaItems.Clear();

        var showColors = ShowColors;
        var now = _clock();
        var items = new List<KitItem>(Math.Max(1, rows.Count));

        // [S-16458] Nothing coming keeps the agenda's face (WR-10): today's heading and its row saying so, never a sentence
        // in place of the list.
        if (rows.Count == 0)
        {
            items.Add(AgendaSpec.None(today));
        }

        foreach (var (day, item) in rows)
        {
            var kit = AgendaSpec.Item(item, day, now, _selected, showColors ? MarkOf : null);
            _agendaItems[kit.Id] = item;
            items.Add(kit);
        }

        var area = new Themia.Core.Widgets.WidgetArea(width, height);
        // [S-11540] The config's rows and lines at every size: the height was made for them.
        var plan = KitPlanner.Plan(area, AgendaSpec.Spec, new KitChoices(KitShow.None) { Rows = Themia.Widget.Calendar.CalendarSizing.AgendaShown(agenda) });

        // [S-17796] (WR-20) The status's glyph has its room in the first day's heading row, on the card's top edge: centred
        // down that row at its end (the heading's words end before it, the kit's status room), never past the row's foot
        // (it stood 4 under the view's top, 16..32 on the card: cut by a 30 card's foot, across into the second row).
        _status.StandAt(((plan.HeadingHeight - KitStatus.Side) / 2) - FamilySpace.ContentTop);
        _rowsTop.Height = 0;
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

    /// <summary>Take the agenda's rows down (another style, or a state with no list).</summary>
    private void HideAgenda()
    {
        _agenda.Clear();
        _agenda.Visibility = Visibility.Collapsed;
        _agendaItems.Clear();
    }
}
