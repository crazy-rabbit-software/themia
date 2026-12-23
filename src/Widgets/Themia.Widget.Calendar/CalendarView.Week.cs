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
    /// <summary>The hour labels' column beside a week or day timeline: "07:00", or "07" when narrow.</summary>
    private const double HourLabelWidth = CalendarSizing.HourLabels;

    private const double HourLabelNarrowWidth = 24;

    /// <summary>A day timeline narrower than this writes its hours as "07".</summary>
    private const double HourLabelsLongFrom = 160;

    private void DrawWeek(double width, double height)
    {
        var (start, last) = Range();
        var days = last.DayNumber - start.DayNumber + 1;
        var today = Today;
        var zone = TimeZoneInfo.Local;
        var showColors = ShowColors;

        if (_shape.Face == CalendarFaceKind.Strip)
        {
            DrawWeekMarks(width, height, start, days);
            return;
        }

        HideAgenda();

        // [S-11546] Titles in the columns: the heads, the band's one line, the hours under it.
        // [S-17793] The hours' labels hold the card's inset and their column at the left; the days share the rest to the
        // card's right edge (WR-3: the grid stood 12 short of it), the hours run to its foot, the last cut (WR-4).
        // [S-20824] In a narrow card the labels are "07".
        var gutter = _area.IsMeasured ? CalendarForms.WeekGutter(width) : CalendarSizing.WeekGutter;
        var columnWidth = Math.Max(0, (width - gutter) / days);
        var labels = CalendarFit.Weekdays(columnWidth);
        var bars = CalendarFit.Bars(Events, Birthdays, start, days, zone, singleTimed: false);
        var barLine = CalendarFit.ChipLine;
        var bandLines = Math.Min(CalendarFit.LaneCount(bars), 1);

        // The heads and the band end on a grid line of the card's grid (LineRules.Under), so the hours under them stand on
        // its rows.
        var heads = CalendarSizing.WeekHead + (bandLines * barLine);
        var over = _area.IsMeasured ? Math.Max(heads, LineRules.Under(_area.Grid(XamlRoot?.RasterizationScale ?? 1), 0, heads)) : heads;
        var bodyHeight = Math.Max(0, height - over);

        // The heads, one row per band line (a bar sits in its lane's row: no margin of its own), the body.
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = over > heads + LayoutMath.Tolerance ? new GridLength(over - (bandLines * barLine)) : GridLength.Auto });
        for (var lane = 0; lane < bandLines; lane++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(barLine) });
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var body = 1 + bandLines;

        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gutter) });

        for (var c = 0; c < days; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        const int first = 1;

        // Each day's timed events of one day only; the rest are bars.
        var timedByDay = new List<CalendarEvent>[days];
        for (var c = 0; c < days; c++)
        {
            var day = start.AddDays(c);
            timedByDay[c] = [.. CalendarRules.DayItems(Events, [], day, zone)
                .Select(i => i.Event!)
                .Where(e => !e.AllDay && !CalendarFit.IsMultiDay(e, zone))];

            var header = WeekHeader(day, day == today, labels == WeekdayLabel.None ? WeekdayLabel.Narrow : labels);

            // [S-17793] The head's 4 stands over its words, so on a day of no band its number ends on the first hour's top
            // (WR-1: nothing between it and the rows).
            header.Padding = new Thickness(0, FamilySpace.S1, 0, 0);

            // [S-3620] The selected day's head is underlined; a click on a head selects its day.
            if (_selected == day)
            {
                header.BorderThickness = new Thickness(0, 0, 0, FamilyShape.Stroke);
                header.BorderBrush = Accent();
            }

            ChoosesDay(header, day, CalendarRules.DayItems(Events, Birthdays, day, zone));
            LinkDay(header, day); // [S-11923]

            SetColumn(header, first + c);
            grid.Children.Add(header);
        }

        // [S-14314] The band is its day columns' head: a bar in the last column ends on the column's own padding, as the
        // events in the hours under it do, so the dump reads its words against that edge as a head's.
        if (bandLines > 0)
        {
            var band = new Border { IsHitTestVisible = false };
            HeadMark.Mark(band);
            SetRow(band, 1);
            SetRowSpan(band, bandLines);
            SetColumn(band, first);
            SetColumnSpan(band, days);
            grid.Children.Add(band);
        }

        // [S-2703] The band: one bar per all-day or multi-day event and birthday, across its days.
        foreach (var bar in bars.Where(b => b.Lane < bandLines))
        {
            var chip = MonthChip(bar, showColors, times: false, zone);

            // [S-17793] The bar on its line's foot, the line's 4 over it: the hours start right under it (WR-1).
            chip.VerticalAlignment = VerticalAlignment.Bottom;
            SetRow(chip, 1 + bar.Lane);
            SetColumn(chip, first + bar.First);
            SetColumnSpan(chip, bar.Last - bar.First + 1);
            grid.Children.Add(chip);
        }

        // [S-20827] The mark of a failed sync in the corner over the hours' labels.
        if (Marked)
        {
            MarkAt(FamilySpace.Inset, FamilySpace.S1, width);
        }

        DrawWeekTimeline(grid, body, start, timedByDay, bars, bandLines, bodyHeight, columnWidth, gutter, showColors);

        _content.Children.Add(grid);
    }

    /// <summary>
    /// [S-2281] [S-11545] [S-19200] The week strip: each column's head over its marks ([S-2282]), the chosen day's
    /// head on the selection fill ([S-2284]), and under the strip the chosen day's events as the agenda's
    /// rows ([S-2285]), the config's rows of them.
    /// </summary>
    private void DrawWeekMarks(double width, double height, DateOnly start, int days)
    {
        var (strip, inset) = CalendarSizing.StripIn(_area.IsMeasured ? height : double.PositiveInfinity, _area.Grid(XamlRoot?.RasterizationScale ?? 1));

        // [S-20827] The mark of a failed sync over the last day's head, in the room there; a lower strip gives it its end, and
        // where seven days no longer stand beside it is the week's row under it.
        var (card, over) = (width, 0.0);
        if (Marked && inset < FamilySpace.Inset)
        {
            if (width - CalendarForms.MarkRoom >= CalendarForms.LeastWeek)
            {
                width -= CalendarForms.MarkRoom;
            }
            else if (height - CalendarForms.MarkRoom + LayoutMath.Tolerance >= CalendarSizing.LeastStrip)
            {
                over = CalendarForms.MarkRoom;
                (strip, inset) = CalendarSizing.StripIn(height - over, _area.Grid(XamlRoot?.RasterizationScale ?? 1));
                (strip, inset) = (strip + over, inset + over);
            }
            else
            {
                HideAgenda();
                DrawSmall(CalendarForm.WeekRow, width, height);
                return;
            }
        }

        if (Marked)
        {
            MarkAt(card - KitStatus.Side - 2, over > 0 ? 1 : inset < FamilySpace.Inset ? FamilySpace.S1 : -1, card);
        }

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
        var band = strip;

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
                var marks = WeekMarks(byDay[c], showColors, counted: band - over + LayoutMath.Tolerance >= CalendarSizing.CountedStrip);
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
        if (_area.IsMeasured && (under + LayoutMath.Tolerance < ItemSize.Optimal(FamilyShape.Row1, cells) || width < CalendarForms.TimedRowWidth))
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
            _ = DrawCells(room, EventCells.Coming(Strings.Current, [(chosen, items)], chosen, _clock()), Ready ? none : null, width, under);
            return;
        }

        // [S-20824] A week too narrow for its days' hours has the chosen day's under its strip where it is tall.
        if (_config is CalendarWeekConfig && under + LayoutMath.Tolerance >= CalendarForms.StripHours * ItemSize.Optimal(CalendarSizing.Hour, cells) && width >= CalendarForms.LeastHoursWidth && items.Count > 0)
        {
            HideAgenda();
            var hours = DayHours(chosen, width, under);
            SetRow(hours, 1);
            _content.Children.Add(hours);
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
    private void ShowDayRows(DateOnly day, IReadOnlyList<DayItem> items, double top, WidgetArea area, int rowsWanted, bool showColors, double before = 0)
    {
        var now = _clock();

        // [S-20836] A card of fewer rows than a new one's leaves out what is over, so the next event is among them.
        var pitch = ItemSize.Optimal(FamilyShape.Row1, area.Grid());
        var held = area.IsMeasured ? (int)Math.Floor((KitPlanner.ListHeight(area) + LayoutMath.Tolerance) / pitch) : rowsWanted;
        if (held < rowsWanted && items.Count > held && items.Any(i => i.Event is not null && !EventCells.Over(i, now)))
        {
            items = [.. items.Where(i => !EventCells.Over(i, now))];
        }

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

    /// <summary>
    /// [S-17686] The day's list: under the head (the day, back and forward), the day's events as rows from the
    /// head's foot, every one the card reaches; a day of nothing says so in the quiet message in their place.
    /// </summary>
    private void DrawDayList(double width, double height)
    {
        var day = _anchor;
        var items = CalendarRules.DayItems(Events, Birthdays, day, TimeZoneInfo.Local);

        // [S-11923] The day's list is its one day: the pointer on it is that day.
        var face = new Border { Background = Family.Brush(ColourRole.Clear) };
        LinkDay(face, day);
        _content.Children.Add(face);

        if (items.Count == 0)
        {
            // [S-14260] [S-18670] The quiet message in the list's place, under the head.
            ShowNothing(NothingOn(day));
            return;
        }

        var rowsWanted = CalendarSizing.NaturalDayRows;
        var area = _area.IsMeasured
            ? RowsArea(width, height)
            : new WidgetArea(width, rowsWanted * FamilyShape.Row1);
        // The rows' list stands the card's inset over its host's top (ListEdge): under the head that room is given
        // back, so the first row starts on the head's foot, on its grid line, and the last ends on the card's foot (WR-1, WR-6).
        ShowDayRows(day, items, FamilySpace.ContentTop, area, rowsWanted, ShowColors);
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

    /// <summary>
    /// [S-2704] / [S-2705] [S-11546] The week with titles: an hour grid of the config's hours, the week's timed events
    /// placed on it in side-by-side lanes where they overlap ([S-573]).
    /// </summary>
    private void DrawWeekTimeline(Grid grid, int body, DateOnly start, List<CalendarEvent>[] timedByDay, IReadOnlyList<LaneItem> bars, int bandLines, double height, double columnWidth, double gutter, bool showColors)
    {
        var zone = TimeZoneInfo.Local;
        var today = Today;
        var days = timedByDay.Length;
        var all = timedByDay.SelectMany(d => d).ToList();
        var earliest = 24;
        var latest = 0;
        for (var c = 0; c < days; c++)
        {
            var (e, l) = CalendarFit.EventHours(timedByDay[c], start.AddDays(c), zone);
            earliest = Math.Min(earliest, e);
            latest = Math.Max(latest, l);
        }

        var focusDay = today >= start && today < start.AddDays(days) ? today : start;
        var focus = CalendarFit.FocusHour(all.Where(e => CalendarRules.StartDay(e, zone) >= focusDay), focusDay, today, _clock(), zone);
        var cells = _area.Grid(XamlRoot?.RasterizationScale ?? 1);

        // [S-17793] The hours are the week's rows, as the day's are ([S-15671]): each an item at an hour's one fixed size from
        // the card's left edge to its right (WR-3), its label in the gutter on the row's inset, its rule across the days,
        // touching from under the band, every one the room reaches, the last cut by the card's foot (WR-4).
        var hours = CalendarSizing.DayHours(height, cells);
        var window = CalendarFit.HoursOf(hours.Shown, hours.Pitch, earliest, latest, focus);

        var rows = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < window.Count; i++)
        {
            rows.Children.Add(HourRow(window.First + i, hours.Height(i), gutter - FamilySpace.Inset, long_: gutter >= CalendarSizing.WeekGutter, rule: true));
        }

        SetRow(rows, body);
        SetColumnSpan(rows, 1 + days);
        grid.Children.Add(rows);

        for (var c = 0; c < days; c++)
        {
            var day = start.AddDays(c);
            var canvas = TimelineCanvas(timedByDay[c], day, window, columnWidth, showColors);
            canvas.VerticalAlignment = VerticalAlignment.Top;
            canvas.Height = hours.Start(window.Count);
            var hidden = CalendarFit.Hidden(bars, c, bandLines) + timedByDay[c].Count(e => CalendarFit.Place(e.Start, e.End, day, zone, window) is null);
            if (hidden > 0)
            {
                ToolTipService.SetToolTip(canvas, DayTooltip(day, CalendarRules.DayItems(Events, Birthdays, day, zone)));
            }

            SetRow(canvas, body);
            SetColumn(canvas, 1 + c);
            grid.Children.Add(canvas);
        }
    }

    /// <summary>
    /// One day's timed events on a timeline of <paramref name="window"/>'s hours, overlapping ones in
    /// side-by-side lanes ([S-573]); the width is the column's, so the blocks are sized on layout.
    /// <paramref name="expectedWidth"/> is that width as the layout will give it, for what a block
    /// has room to say ([S-2717]).
    /// </summary>
    private Canvas TimelineCanvas(IReadOnlyList<CalendarEvent> timed, DateOnly day, HourWindow window, double expectedWidth, bool showColors)
    {
        var zone = TimeZoneInfo.Local;
        var canvas = new Canvas { Background = Family.Brush(ColourRole.Clear) };
        var timelineHeight = window.Count * window.HourHeight;
        var placed = timed
            .Select(e => (Event: e, Place: CalendarFit.Place(e.Start, e.End, day, zone, window)))
            .Where(p => p.Place is not null)
            .ToList();
        var lanes = CalendarRules.Lanes([.. placed.Select(p => (p.Event.Start.UtcTicks, Math.Max(p.Event.End.UtcTicks, p.Event.Start.UtcTicks)))]);
        var blocks = new List<(Border Block, int Column, int Columns)>();

        for (var i = 0; i < placed.Count; i++)
        {
            var (e, place) = placed[i];
            var (top, span) = place!.Value;
            var blockHeight = Math.Max(FamilyType.Caption.LineHeight, (span * timelineHeight) - FamilyShape.Hairline);
            var blockTop = top * timelineHeight;

            // [S-20836] A block the timeline's end cuts to one line keeps 4 under its words, its top that little higher.
            if (timelineHeight - blockTop < FamilyType.Caption.LineHeight + FamilySpace.S1)
            {
                blockHeight = FamilyType.Caption.LineHeight + FamilySpace.S1;
                blockTop = timelineHeight - blockHeight;
            }

            var block = TimedBlock(e, showColors, blockHeight, Math.Max(0, (expectedWidth / Math.Max(1, lanes[i].Columns)) - FamilyShape.Stroke), expectedWidth < MonthLayouts.LeastEventColumn);
            block.Height = blockHeight;
            Canvas.SetTop(block, blockTop);
            canvas.Children.Add(block);
            blocks.Add((block, lanes[i].Column, lanes[i].Columns));
        }

        // [S-2705] Today's timeline marks the time now with an accent rule.
        if (day == Today)
        {
            var now = _clock();
            if (CalendarFit.Place(now, now, day, zone, window) is { } at)
            {
                var rule = new Border { Height = FamilyShape.Stroke, Background = Accent(), IsHitTestVisible = false };
                Canvas.SetTop(rule, (at.Top * timelineHeight) - (FamilyShape.Stroke / 2));
                canvas.Children.Add(rule);
                blocks.Add((rule, 0, 0));
            }
        }

        canvas.SizeChanged += (_, args) =>
        {
            var width = args.NewSize.Width;
            foreach (var (block, column, columns) in blocks)
            {
                if (columns == 0)
                {
                    block.Width = width;
                    continue;
                }

                block.Width = Math.Max(0, (width / columns) - FamilyShape.Stroke);
                Canvas.SetLeft(block, column * (width / columns));
            }
        };

        return canvas;
    }
}
