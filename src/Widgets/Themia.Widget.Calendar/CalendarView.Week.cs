using System.Globalization;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-561] / [S-2704] [S-11545] [S-11546] [S-19200] The week's seven days from the week's first day or from today
/// ([S-3637]) under their weekday and number, as its kind draws them: the week strip (<c>calendarStrip</c>), each day's
/// marks and the chosen day's events as the agenda's rows under them; or the week (<c>calendarWeek</c>), a band of bars for
/// all-day and multi-day events and birthdays ([S-2703]) over an hour grid.
/// </summary>
internal sealed partial class CalendarView
{
    private void DrawWeek(double width, double height)
    {
        var (start, last) = Range();
        DrawWeekMarks(width, height, start, last.DayNumber - start.DayNumber + 1);
    }

    /// <summary>
    /// [S-2281] [S-11545] [S-19200] The week strip: each column's head over its marks ([S-2282]), the chosen day's
    /// head on the selection fill ([S-2284]), and under the strip the chosen day's events as the agenda's
    /// rows ([S-2285]), the config's rows of them.
    /// </summary>
    private void DrawWeekMarks(double width, double height, DateOnly start, int days)
    {
        var (band, inset) = CalendarSizing.StripIn(_area.IsMeasured ? height : double.PositiveInfinity, _area.Grid(XamlRoot?.RasterizationScale ?? 1));

        var zone = TimeZoneInfo.Local;
        var today = Today;
        var showColors = ShowColors;
        var chosen = CalendarFit.ChosenDay(_selected, start, days, today);
        var byDay = new IReadOnlyList<DayItem>[days];
        for (var c = 0; c < days; c++)
        {
            byDay[c] = CalendarRules.DayItems(Events, Birthdays, start.AddDays(c), zone);
        }

        // [S-11545] [S-12815] [S-15780] The strip is a row of day items right under the head: each day its one column (whole cells, WR-4, WR-6) from the card's left edge, touching (WR-2), every day
        // the width reaches, the last cut by its right edge, each its weekday and number at the card's inset over its marks;
        // the band ends on a grid line, the chosen day's rows right under it (WR-1: nothing between the strip and the first row).
        var cells = _area.Grid(XamlRoot?.RasterizationScale ?? 1);

        // [S-11545] [S-14502] [S-14810] The chosen day's rows under the strip at their one size, as many as the card reaches,
        // the last cut by its foot ([S-20045]).
        var under = Math.Max(0, height - band);
        var rowsWanted = CalendarSizing.NaturalStripRows;
        var rowsArea = _area.IsMeasured
            ? _area with { Width = width, Height = Math.Max(0, under - FamilySpace.Inset), Scale = XamlRoot?.RasterizationScale ?? 1 }
            : new WidgetArea(width, rowsWanted * FamilyShape.Row1);

        // [S-17685] The week's seven days share the card's width, edge to edge (WR-18: a week is its seven days at every size).
        var columns = ItemSize.Columns(width, days, cells).ToArray();
        var labels = CalendarFit.Weekdays(columns.Min());

        // The strip, then the empty day's sentence: rows of the content, no margins.
        _content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var grid = new Grid { Height = band, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left };
        for (var c = 0; c < days; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(columns[c]) });

            var day = start.AddDays(c);
            // [S-15795] The day's head is its item's top: the inset over its words is the head's own padding, so its fill (the
            // chosen day's) starts at the card's top edge with its item (WR-1), no longer the inset under it.
            var column = new StackPanel();
            var header = WeekHeader(day, day == today, labels == WeekdayLabel.None ? WeekdayLabel.Narrow : labels, columns.Min());
            header.Padding = new Thickness(0, inset, 0, FamilySpace.S1);
            header.CornerRadius = Family.Radius;
            if (day == chosen)
            {
                ItemFill.Paint(header, ItemRole.Chip, ItemState.Selected);
            }

            ChoosesDay(header, day, byDay[c]);

            // [S-11923] The chosen day's head keeps its selected fill when another day is pointed at.
            LinkDay(header, day, rest: day == chosen ? () => ItemFill.Paint(header, ItemRole.Chip, ItemState.Selected) : null);
            column.Children.Add(header);

            if (byDay[c].Count > 0)
            {
                var marks = WeekMarks(byDay[c], showColors, counted: band + LayoutMath.Tolerance >= CalendarSizing.CountedStrip);
                ChoosesDay(marks, day, byDay[c]);
                PublishDay(marks, day);
                column.Children.Add(marks);
            }

            // [S-12831] Each day is one of the strip's items: its column's whole band.
            var item = new Border { Child = column, Background = Family.Brush(ColourRole.Clear) };
            ItemMark.Mark(item);
            SetColumn(item, c);
            grid.Children.Add(item);
        }

        _content.Children.Add(grid);

        var items = byDay[chosen.DayNumber - start.DayNumber];

        // [S-20833] Under a row of room one line of the chosen day's next events, or, in a narrow card, its events' cells; with no
        // room under it a week of nothing says so in its marks' place.
        if (_area.IsMeasured && !CalendarForms.StripRows(_config, width, _card.Height + FamilySpace.ContentTop))
        {
            HideAgenda();
            var none = NothingOn(chosen);
            var bare = Ready && byDay.All(d => d.Count == 0);
            if (under < LayoutMath.Tolerance || (bare && under < ItemSize.Optimal(FamilyShape.Row1, cells)))
            {
                if (bare)
                {
                    var marksTop = inset + CalendarSizing.WeekHead;
                    var marks = new Grid { Margin = new Thickness(0, marksTop, 0, 0) };
                    SetRowSpan(marks, 2);
                    _content.Children.Add(marks);
                    _ = DrawSentence(marks, none, width, height - marksTop);
                }

                return;
            }

            var room = new Grid { Width = width, Height = under, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left };
            SetRow(room, 1);
            _content.Children.Add(room);
            _ = DrawCells(room, CalendarShown.Words(_config, _card.Width, _card.Height + FamilySpace.ContentTop, [(chosen, items)], chosen, _clock(), Strings.Current), Ready ? none : null, width, under);
            return;
        }

        // The rows' room over them in the rows' host (the view's second row; the list stands the inset over its top).
        var top = band + FamilySpace.ContentTop;
        if (items.Count == 0)
        {
            // [S-2285] [S-18670] A day with nothing says so in the quiet message in its rows' place.
            SetRow(ShowNothing(NothingOn(chosen)), 1);
            return;
        }

        ShowDayRows(chosen, items, top, rowsArea, rowsWanted, showColors);
    }

    /// <summary>
    /// [S-2285] [S-17686] A day's events as the agenda's one-line rows ([S-3650]: one row path, the view's one kit list): the
    /// calendar's colour bar as the lead (a birthday's gift), the title, the start ("All day") as the value; the all-day
    /// ones first, then by start ([S-570]); <paramref name="top"/> under the rows' host's top, as many as
    /// <paramref name="area"/> reaches, the last cut by its foot.
    /// </summary>
    private void ShowDayRows(DateOnly day, IReadOnlyList<DayItem> items, double top, WidgetArea area, int rowsWanted, bool showColors, double before = 0, bool next = false)
    {
        var now = _clock();

        // [S-20836] [S-20839] A list that would end before the next event leaves out what is over.
        var pitch = ItemSize.Optimal(FamilyShape.Row1, area.Grid());
        var held = area.IsMeasured ? (int)Math.Floor((KitPlanner.ListHeight(area) + LayoutMath.Tolerance) / pitch) * CalendarShown.Columns(_config, area.Width) : rowsWanted;
        items = EventCells.Rows(items, held, next, now);

        (area, var plan) = PlanRows(area, new KitChoices(KitShow.None) { Rows = new KitRowsChoice(rowsWanted, 1) }, items.Count);
        Func<CalendarEvent, string>? mark = showColors ? MarkOf : null;
        var rows = new List<KitItem>(items.Count);
        _agendaItems.Clear();
        foreach (var item in items)
        {
            var row = AgendaSpec.In(AgendaSpec.DayRow(item, day, now, mark), area.Width);
            _agendaItems[row.Id] = item;
            rows.Add(row);
        }

        _rowsBefore.Width = new GridLength(before);
        _rowsTop.Height = top;
        _agenda.Visibility = Visibility.Visible;
        _agenda.Page = 0;
        _agenda.Show(rows, plan, area, now);
    }

    /// <summary>[S-2284] A click on a day's head or marks chooses it (the selected day, [S-3620]); its hover lists the day.</summary>
    private void ChoosesDay(FrameworkElement element, DateOnly day, IReadOnlyList<DayItem> items)
    {
        if (items.Count > 0)
        {
            ToolTipService.SetToolTip(element, DayTooltip(day, items));
        }

        // [S-2004] The click is the widget's own: it never reaches the card.
        element.Tapped += (_, args) =>
        {
            args.Handled = true;
            ToggleDay(day);
        };
        WidgetItems.Mark(element); // [S-814]
    }

    /// <summary>
    /// [S-2282] A day's marks: a short round bar per item in its calendar's colour (a birthday's in the
    /// tertiary role), the column's width less the family's gap either side, at most three, then "+n".
    /// </summary>
    private StackPanel WeekMarks(IReadOnlyList<DayItem> items, bool showColors, bool counted = true)
    {
        var stack = new StackPanel { Spacing = FamilySpace.S1, Background = Family.Brush(ColourRole.Clear) };
        var (shown, more) = CalendarFit.Marks(items.Count);
        foreach (var item in items.Take(shown))
        {
            stack.Children.Add(new Border
            {
                Height = FamilyShape.Track,
                CornerRadius = Family.Round(FamilyShape.Track, FamilyShape.Track),
                Margin = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0),
                Background = MarkOf(item, showColors),
            });
        }

        if (more > 0 && counted)
        {
            var rest = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, LocaleFormat.Digits(Strings.Current, $"+{more.ToString(CultureInfo.InvariantCulture)}"));
            rest.TextTrimming = TextTrimming.None;
            rest.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(rest);
        }

        return stack;
    }

    /// <summary>A column's head: the weekday (as much as fits) over the day number, today in the accent disc.</summary>
    private static Border WeekHeader(DateOnly day, bool isToday, WeekdayLabel label, double column = double.PositiveInfinity)
    {
        var header = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

        if (label != WeekdayLabel.None)
        {
            var weekday = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, WeekdayText(day.DayOfWeek, label));
            weekday.TextTrimming = TextTrimming.None;
            weekday.HorizontalAlignment = HorizontalAlignment.Center;
            header.Children.Add(weekday);
        }

        var number = Family.Text(FamilyType.BodyStrong, isToday ? ColourRole.TextOnAccent : ColourRole.TextPrimary, LocaleFormat.Digits(Strings.Current, day.Day.ToString(CultureInfo.InvariantCulture)));
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.TextTrimming = TextTrimming.None;

        // [S-20824] In a narrow column the number is as large as its two figures fit.
        var step = FamilyType.BodyStrong;
        var padding = MonthLayouts.PadOf(column, 2 * MonthLayouts.FigureAdvance * ScaleFloor.Text);
        var size = Math.Min(step.FontSize, (column - (2 * padding)) / (2 * MonthLayouts.FigureAdvance));
        var line = Math.Min(step.LineHeight, column);
        if (size < step.FontSize)
        {
            Family.Step(number, step with { FontSize = size, LineHeight = line });
        }

        FrameworkElement face = number;
        if (isToday)
        {
            face = TodayPill(number, line, size < step.FontSize ? column : double.PositiveInfinity, padding);
            face.HorizontalAlignment = HorizontalAlignment.Center;
        }

        // The line round the smaller number stays the week's, so the marks under every head stand alike.
        var rest = (step.LineHeight - line) / 2;
        face.Margin = new Thickness(face.Margin.Left, rest, face.Margin.Right, rest);
        header.Children.Add(face);
        return new Border { Child = header, Padding = new Thickness(0, 0, 0, FamilySpace.S1), Background = Family.Brush(ColourRole.Clear) };
    }
}
