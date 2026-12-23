using System.Globalization;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>[S-20820] What a calendar draws in a card too small for its face: the week as one row, and the headline.</summary>
internal sealed partial class CalendarView
{
    /// <summary>[S-20826] The headline, the one item alone in the whole card.</summary>
    private readonly ItemFace _headline;

    /// <summary>The event the headline is; null for the date.</summary>
    private CalendarEvent? _headlineEvent;

    private ItemFace NewHeadline(Themia.Sdk.WinUI.IWidgetHost host)
    {
        var face = new ItemFace(host) { Visibility = Visibility.Collapsed };
        face.List.Alone = true;
        face.Tapped += (_, args) =>
        {
            // [S-2040] The event's click opens it, as its chip's and its row's do.
            if (_headlineEvent is { } ev && Openable(ev))
            {
                args.Handled = true;
                Open(ev);
            }
        };
        return face;
    }

    /// <summary>[S-20826] Today's date, or the next event of the day on view or of the agenda.</summary>
    private void DrawHeadline()
    {
        var locale = Strings.Current;
        var zone = TimeZoneInfo.Local;
        var now = _clock();
        var date = CalendarHeadline.Date(locale, Layout == CalendarStyle.Day ? _anchor : Today);
        CalendarHeadlineItem? next = null;
        if (Layout == CalendarStyle.Day)
        {
            next = CalendarHeadline.Next(locale, [(_anchor, CalendarRules.DayItems(Events, [], _anchor, zone))], Today, now);
        }
        else if (Layout == CalendarStyle.Agenda)
        {
            var (first, last) = Range();
            var days = CalendarRules.Agenda(Events, [], first, last, zone, CalendarPeriod.AgendaDefaultCount, now);
            next = CalendarHeadline.Next(locale, days, Today, now);
        }

        var shown = CalendarHeadline.Fitting(next, date, _card.Width);
        _headlineEvent = shown.Event;
        _headline.List.Arrangement = _card.Height + FamilySpace.ContentTop < CalendarHeadline.ThinUnder ? ItemStyle.ColumnList : ItemStyle.List;
        _headline.Show(CalendarHeadline.WithProblems(shown.Item, _problems), new ItemDraw([], CalendarHeadline.Shape) { Held = shown.Widest });
        _headline.Size(_card);
    }

    /// <summary>
    /// [S-20821] The week as one row, its seven days sharing the card's width edge to edge, each its weekday, its number and its
    /// dots as far as the card holds them (<see cref="CalendarForms.WeekRow"/>), one scale for all; a click chooses a day.
    /// </summary>
    private void DrawWeekRow(double width, double height)
    {
        var today = Today;
        var (from, last) = Range();
        var start = Layout == CalendarStyle.Month
            ? MonthPlan.Weeks(_anchor, _config.EffectiveWeekStart).Last(w => w <= (today.Year == _anchor.Year && today.Month == _anchor.Month ? today : _anchor))
            : from;
        var days = Math.Min(CalendarSizing.WeekDays, last.DayNumber - start.DayNumber + 1);
        var showColors = ShowColors;
        var (form, scale) = CalendarForms.WeekRow(width, height);
        var columns = ItemSize.Columns(width, days, _area.Grid(XamlRoot?.RasterizationScale ?? 1));
        var row = Columns(columns);
        for (var c = 0; c < days; c++)
        {
            var day = start.AddDays(c);
            var items = CalendarRules.DayItems(Events, Birthdays, day, TimeZoneInfo.Local);
            var cell = new Border
            {
                Child = WeekRowDay(day, items, form, scale, columns.Min(), day == today, showColors),
                Background = Family.Brush(ColourRole.Clear),
            };
            ItemMark.Mark(cell);
            ChoosesDay(cell, day, items);
            LinkDay(cell, day);
            SetColumn(cell, c);
            row.Children.Add(cell);
        }

        _content.Children.Add(row);
    }

    private StackPanel WeekRowDay(DateOnly day, IReadOnlyList<DayItem> items, WeekRowForm form, double scale, double column, bool isToday, bool showColors)
    {
        var beside = form == WeekRowForm.Beside;
        var stack = new StackPanel
        {
            Orientation = beside ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = beside ? FamilySpace.S1 * scale : 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (form != WeekRowForm.Number)
        {
            var caption = FamilyType.Caption;
            var weekday = Family.Text(caption, ColourRole.TextTertiary, WeekdayText(day.DayOfWeek, column / scale >= CalendarFit.WeekdayNamesFrom && !beside ? WeekdayLabel.Short : beside || column / scale >= CalendarFit.WeekdayInitialsFrom ? WeekdayLabel.Initials : WeekdayLabel.Narrow));
            Family.Step(weekday, caption with { FontSize = caption.FontSize * scale, LineHeight = caption.LineHeight * scale });
            weekday.TextTrimming = TextTrimming.None;
            weekday.HorizontalAlignment = HorizontalAlignment.Center;
            weekday.VerticalAlignment = VerticalAlignment.Center;
            stack.Children.Add(weekday);
        }

        var step = CalendarForms.RowNumber;
        var line = step.LineHeight * scale;
        var number = Family.Text(step, isToday ? ColourRole.TextOnAccent : ColourRole.TextPrimary, LocaleFormat.Digits(Strings.Current, day.Day.ToString(CultureInfo.InvariantCulture)));
        Family.Step(number, step with { FontSize = step.FontSize * scale, LineHeight = line });
        number.FontWeight = items.Count > 0 || isToday ? FontWeights.SemiBold : FontWeights.Normal;
        number.TextTrimming = TextTrimming.None;
        number.HorizontalAlignment = HorizontalAlignment.Center;
        FrameworkElement face = number;
        if (isToday)
        {
            face = TodayPill(number, line, column, FamilySpace.S1 / 2);
            face.Margin = default;
            face.HorizontalAlignment = HorizontalAlignment.Center;
        }

        stack.Children.Add(face);

        if (form == WeekRowForm.Marked)
        {
            // The dots' room is kept on a day without any, so every number stands alike.
            var dots = new Grid { Height = CalendarFit.Dot, Margin = new Thickness(0, MonthLayouts.DotGap, 0, 0) };
            if (items.Count > 0)
            {
                dots.Children.Add(Dots(items, showColors, MonthLayouts.DotSlots(column)));
            }

            stack.Children.Add(dots);
        }

        return stack;
    }
}
