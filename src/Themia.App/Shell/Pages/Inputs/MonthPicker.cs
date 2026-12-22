using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20124] A month's days to pick one from: the month between its two arrows, the weekdays, six weeks from the user's first
/// weekday, today in the accent's text, the day that holds on the accent. Its own (WinUI's CalendarView writes in the
/// process's culture, and Native AOT carries none): every word is <see cref="LocaleFormat"/>'s. The arrow keys, Page Up /
/// Down, Home and End move through the days, Enter or Space picks; the month turned to is kept between drawings.
/// </summary>
internal static class MonthPicker
{
    private const int Week = 7;

    /// <summary>Its width: seven cells.</summary>
    public const double Width = Week * P.MomentDay;

    /// <summary>Where the page keeps the month turned to of the row keyed <paramref name="key"/>.</summary>
    public static string ShownKey(string key) => key + "#month";

    public static StackPanel Of(IInputPage page, PageRow row)
    {
        var moment = row.Moment!;
        var locale = Strings.Current;
        var start = RegionFormat.Current.WeekStart;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var shown = page.Typed.TryGetValue(ShownKey(row.Key), out var turned) && TypedTime.Date(turned) is { } month ? month : moment.Date ?? today;
        IReadOnlyList<DateOnly> days = [];

        var title = Fluent.Text(FamilyType.BodyStrong);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.VerticalAlignment = VerticalAlignment.Center;
        var grid = new Grid();
        for (var i = 0; i < Week; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(P.MomentDay) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var name = CaptionText(LocaleFormat.WeekdayName(locale, (DayOfWeek)(((int)CalendarDays.FirstDay(start) + i) % Week), NameWidth.Short));
            name.TextWrapping = TextWrapping.NoWrap;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, Fluent.Space1, 0, Fluent.Space1);
            Grid.SetColumn(name, i);
            grid.Children.Add(name);
        }

        // The cells stand for good and are said again as the month turns: nothing leaves the panel under a key or a press.
        var cells = new List<Button>(6 * Week);
        for (var i = 0; i < 6 * Week; i++)
        {
            var at = i;
            var cell = MomentField.Cell(P.MomentDay, row.Key + "#day" + i);
            cell.IsEnabled = !row.Disabled;
            cell.Click += (_, _) => Pick(days[at]);
            cell.KeyDown += (_, e) =>
            {
                if (KeyOf(e.Key) is { } key && MomentEntry.Move(days[at], key, start, TextDirection.IsRightToLeft(locale)) is { } to)
                {
                    Turn(to);
                    Focus(to);
                    e.Handled = true;
                }
            };
            Grid.SetColumn(cell, i % Week);
            Grid.SetRow(cell, 1 + (i / Week));
            cells.Add(cell);
            grid.Children.Add(cell);
        }

        void Pick(DateOnly day)
        {
            page.Typed.Remove(ShownKey(row.Key));
            page.Refused.Remove(row.Key);
            Do(() => moment.Set(day, moment.Parts == MomentParts.Both ? moment.Time ?? TimeOnly.MinValue : null));
        }

        void Focus(DateOnly day)
        {
            var at = days.ToList().IndexOf(day);
            if (at >= 0)
            {
                cells[at].Focus(FocusState.Keyboard);
            }
        }

        void Turn(DateOnly to)
        {
            shown = to;
            page.Typed[ShownKey(row.Key)] = TypedTime.DateText(to);
            Say();
        }

        void Say()
        {
            title.Text = LocaleFormat.MonthName(locale, shown.Month) + " " + LocaleFormat.Digits(locale, shown.Year.ToString(System.Globalization.CultureInfo.InvariantCulture));
            days = CalendarRules.MonthCells(shown, start);

            // One stop of the Tab key, as a calendar has: the day that holds, else today, else the first of the month.
            var stop = new[] { moment.Date, today, new DateOnly(shown.Year, shown.Month, 1) }.First(d => d is { } day && day.Month == shown.Month && day.Year == shown.Year);
            for (var i = 0; i < cells.Count; i++)
            {
                var day = days[i];
                MomentField.Say(cells[i], LocaleFormat.Digits(locale, day.Day.ToString(System.Globalization.CultureInfo.InvariantCulture)), day == moment.Date, day.Month != shown.Month, day == today);
                cells[i].IsTabStop = day == stop;
                AutomationProperties.SetName(cells[i], LocaleFormat.Date(locale, day, DateStyle.Long));
            }
        }

        Button Arrow(string glyph, Str says, int by)
        {
            var arrow = MomentField.Cell(P.Control, row.Key + "#month" + by);
            arrow.Content = UiLanguage.Mirrored(new FontIcon { Glyph = glyph, FontSize = ShellMetrics.Chevron });
            arrow.IsEnabled = !row.Disabled;
            ToolTipService.SetToolTip(arrow, says.Text());
            AutomationProperties.SetName(arrow, says.Text());
            arrow.Click += (_, _) =>
            {
                if (MomentEntry.Move(new DateOnly(shown.Year, shown.Month, 1), by < 0 ? MomentKey.PageUp : MomentKey.PageDown, start) is { } to)
                {
                    Turn(to);
                }
            };
            return arrow;
        }

        var back = Arrow(Glyphs.ChevronLeft, Str.SettingsPages_Moment_PreviousMonth, -1);
        back.HorizontalAlignment = HorizontalAlignment.Left;
        var next = Arrow(Glyphs.ChevronRight, Str.SettingsPages_Moment_NextMonth, 1);
        next.HorizontalAlignment = HorizontalAlignment.Right;
        Say();
        return new StackPanel { Width = Width, Children = { new Grid { Children = { back, title, next } }, grid } };
    }

    private static MomentKey? KeyOf(VirtualKey key) => key switch
    {
        VirtualKey.Left => MomentKey.Left,
        VirtualKey.Right => MomentKey.Right,
        VirtualKey.Up => MomentKey.Up,
        VirtualKey.Down => MomentKey.Down,
        VirtualKey.PageUp => MomentKey.PageUp,
        VirtualKey.PageDown => MomentKey.PageDown,
        VirtualKey.Home => MomentKey.Home,
        VirtualKey.End => MomentKey.End,
        _ => null,
    };
}
