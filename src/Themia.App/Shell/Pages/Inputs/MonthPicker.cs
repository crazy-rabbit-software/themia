using System.Globalization;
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
/// [S-20124] [S-23312] The date picker, one for every day picked: a month's six weeks from the user's first weekday over the whole room it is given, today in
/// the accent's text, the day that holds on the accent. Its title goes up to the year's months, then to the decade's years, as Windows' calendar does; a
/// year picked goes down to its months, a month to its days. Its own (WinUI's CalendarView writes in the process's culture, and Native AOT carries none):
/// every word is <see cref="LocaleFormat"/>'s. The arrow keys, Page Up / Down, Home and End move, Enter or Space picks; what it was turned to is kept
/// between drawings.
/// </summary>
internal static class MonthPicker
{
    private const int Week = 7;
    private const int Weeks = 6;

    /// <summary>The weekdays' line: a caption, 4 over and under it.</summary>
    private const double Names = FamilyType.CaptionLine + (2 * Fluent.Space1);

    /// <summary>The longest weekday that stands over a cell as narrow as they get, in letters.</summary>
    private const int LongestName = 5;

    /// <summary>The least it is wide: seven cells.</summary>
    public const double Least = Week * P.MomentDay;

    /// <summary>Where the page keeps the month turned to of the row keyed <paramref name="key"/>.</summary>
    public static string ShownKey(string key) => key + "#month";

    /// <summary>Where the page keeps what that row's picker shows: days, months or years.</summary>
    public static string LevelKey(string key) => key + "#level";

    public static StackPanel Of(IInputPage page, PageRow row, double dayTall)
    {
        var moment = row.Moment!;
        var locale = Strings.Current;
        var start = RegionFormat.Current.WeekStart;
        var mirrored = TextDirection.IsRightToLeft(locale);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var shown = page.Typed.TryGetValue(ShownKey(row.Key), out var turned) && TypedTime.Date(turned) is { } month ? month : moment.Date ?? today;
        var level = page.Typed.TryGetValue(LevelKey(row.Key), out var at) && Enum.TryParse<CalendarLevel>(at, out var kept) ? kept : CalendarLevel.Days;
        IReadOnlyList<DateOnly> days = [];
        IReadOnlyList<DateOnly?> larger = [];
        List<Button> cells = [];
        List<Button> tiles = [];

        var words = Fluent.Text(FamilyType.BodyStrong);
        var up = new FontIcon { Glyph = Glyphs.ChevronDown, FontSize = ShellMetrics.Chevron, VerticalAlignment = VerticalAlignment.Center };
        var title = MomentField.Cell(row.Key + "#title", height: P.Control);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Padding = new Thickness(Fluent.Space3, 0, Fluent.Space3, 0);
        words.VerticalAlignment = VerticalAlignment.Center;
        title.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2, Children = { words, up } };

        var grid = Lines(Week, Weeks, dayTall);
        grid.RowDefinitions.Insert(0, new RowDefinition { Height = new GridLength(Names) });
        string[] Weekdays(NameWidth wide) => [.. Enumerable.Range(0, Week).Select(i => LocaleFormat.WeekdayName(locale, (DayOfWeek)(((int)CalendarDays.FirstDay(start) + i) % Week), wide))];

        // A language whose short names are the whole words ("Wednesday" in Arabic) says one letter over the narrow cells beside a dial.
        var names = Weekdays(NameWidth.Short);
        if (dayTall < P.MomentDayTallAlone && names.Any(n => n.Length > LongestName))
        {
            names = Weekdays(NameWidth.Narrow);
        }

        for (var i = 0; i < Week; i++)
        {
            var name = CaptionText(names[i]);
            name.TextWrapping = TextWrapping.NoWrap;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(name, i);
            grid.Children.Add(name);
        }

        // As tall as the days with their names: going up or down moves nothing under it.
        const int Down = MomentCalendar.Cells / MomentCalendar.Across;
        var above = Lines(MomentCalendar.Across, Down, (Names + (Weeks * dayTall)) / Down);

        void Fill(List<Button> made, Grid into, int count, int across, int firstRow, string tag, Action<int> pick, Func<int, MomentKey, DateOnly?> move)
        {
            for (var i = 0; i < count; i++)
            {
                var index = i;
                var cell = MomentField.Cell(row.Key + tag + i);
                cell.IsEnabled = !row.Disabled;
                cell.Click += (_, _) => pick(index);
                cell.KeyDown += (_, e) =>
                {
                    if (KeyOf(e.Key) is { } key && move(index, key) is { } to)
                    {
                        Turn(to);
                        Focus(FocusState.Keyboard);
                        e.Handled = true;
                    }
                };
                Grid.SetColumn(cell, i % across);
                Grid.SetRow(cell, firstRow + (i / across));
                made.Add(cell);
                into.Children.Add(cell);
            }
        }

        void Pick(DateOnly day)
        {
            MomentField.Forget(page, row);
            page.Refused.Remove(row.Key);
            Do(() => moment.Set(day, moment.Parts == MomentParts.Both ? moment.Time ?? TimeOnly.MinValue : null));
        }

        // The keyboard on what the calendar was turned to.
        void Focus(FocusState state)
        {
            var index = level == CalendarLevel.Days ? days.ToList().IndexOf(shown) : larger.ToList().FindIndex(d => d is { } of && Same(of, shown));
            if (index >= 0)
            {
                (level == CalendarLevel.Days ? cells : tiles)[index].Focus(state);
            }
        }

        bool Same(DateOnly a, DateOnly b) => a.Year == b.Year && (level == CalendarLevel.Years || a.Month == b.Month);

        void Turn(DateOnly to)
        {
            shown = to;
            page.Typed[ShownKey(row.Key)] = TypedTime.DateText(to);
            Say();
        }

        void Show(CalendarLevel to)
        {
            level = to;
            page.Typed[LevelKey(row.Key)] = to.ToString();
            Say();
        }

        Button Arrow(string glyph, int by)
        {
            var arrow = MomentField.Cell(row.Key + "#month" + by, P.Control, P.Control);
            arrow.HorizontalContentAlignment = HorizontalAlignment.Center;
            arrow.VerticalContentAlignment = VerticalAlignment.Center;
            arrow.Content = UiLanguage.Mirrored(new FontIcon { Glyph = glyph, FontSize = ShellMetrics.Chevron });
            arrow.IsEnabled = !row.Disabled;
            arrow.HorizontalAlignment = by < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            return arrow;
        }

        var back = Arrow(Glyphs.ChevronLeft, -1);
        var next = Arrow(Glyphs.ChevronRight, 1);

        void Leaf(MomentKey key)
        {
            var from = new DateOnly(shown.Year, shown.Month, 1);
            if ((level == CalendarLevel.Days ? MomentEntry.Move(from, key, start) : MomentCalendar.Move(level, from, key)) is { } to)
            {
                Turn(to);
            }
        }

        string Year(int year) => LocaleFormat.Digits(locale, year.ToString(CultureInfo.InvariantCulture));

        void Say()
        {
            var decade = MomentCalendar.Decade(shown.Year);
            words.Text = level switch
            {
                CalendarLevel.Days => LocaleFormat.MonthName(locale, shown.Month) + " " + Year(shown.Year),
                CalendarLevel.Months => Year(shown.Year),
                _ => Year(Math.Max(1, decade)) + " – " + Year(decade + 9),
            };
            var top = level == CalendarLevel.Years;
            up.Visibility = top ? Visibility.Collapsed : Visibility.Visible;
            title.IsHitTestVisible = !top;
            title.IsTabStop = !top;
            title.IsEnabled = !row.Disabled;
            var (goes, before, after) = level switch
            {
                CalendarLevel.Days => (Str.SettingsPages_Moment_PickMonth, Str.SettingsPages_Moment_PreviousMonth, Str.SettingsPages_Moment_NextMonth),
                CalendarLevel.Months => (Str.SettingsPages_Moment_PickYear, Str.SettingsPages_Moment_PreviousYear, Str.SettingsPages_Moment_NextYear),
                _ => (Str.SettingsPages_Moment_PickYear, Str.SettingsPages_Moment_PreviousYears, Str.SettingsPages_Moment_NextYears),
            };
            Name(title, words.Text + ", " + goes.Text(), goes.Text());
            Name(back, before.Text(), before.Text());
            Name(next, after.Text(), after.Text());

            grid.Visibility = level == CalendarLevel.Days ? Visibility.Visible : Visibility.Collapsed;
            above.Visibility = level == CalendarLevel.Days ? Visibility.Collapsed : Visibility.Visible;
            if (level == CalendarLevel.Days)
            {
                SayDays();
            }
            else
            {
                SayLarger(decade);
            }
        }

        void SayDays()
        {
            days = CalendarRules.MonthCells(shown, start);

            // One stop of the Tab key, as a calendar has: the day that holds, else today, else the first of the month.
            var stop = new[] { moment.Date, today, new DateOnly(shown.Year, shown.Month, 1) }.First(d => d is { } day && day.Month == shown.Month && day.Year == shown.Year);
            for (var i = 0; i < cells.Count; i++)
            {
                var day = days[i];
                MomentField.Say(cells[i], Year(day.Day), day == moment.Date, day.Month != shown.Month, day == today);
                cells[i].IsTabStop = day == stop;
                AutomationProperties.SetName(cells[i], LocaleFormat.Date(locale, day, DateStyle.Long));
            }
        }

        void SayLarger(int decade)
        {
            larger = MomentCalendar.Of(level, shown);
            for (var i = 0; i < tiles.Count; i++)
            {
                tiles[i].Visibility = larger[i] is null ? Visibility.Collapsed : Visibility.Visible;
                if (larger[i] is not { } to)
                {
                    continue;
                }

                var years = level == CalendarLevel.Years;
                MomentField.Say(tiles[i], years ? Year(to.Year) : LocaleFormat.MonthName(locale, to.Month, NameWidth.Short),
                    moment.Date is { } held && Same(to, held), years && MomentCalendar.Decade(to.Year) != decade, Same(to, today));
                tiles[i].IsTabStop = Same(to, shown);
                AutomationProperties.SetName(tiles[i], (years ? string.Empty : LocaleFormat.MonthName(locale, to.Month) + " ") + Year(to.Year));
            }
        }

        // The cells stand for good and are said again as the calendar turns: nothing leaves the panel under a key or a press.
        Fill(cells, grid, Weeks * Week, Week, 1, "#day", i => Pick(days[i]),
            (i, key) => MomentEntry.Move(days[i], key, start, mirrored));
        Fill(tiles, above, MomentCalendar.Cells, MomentCalendar.Across, 0, "#pick", i =>
            {
                if (larger[i] is { } to)
                {
                    var state = tiles[i].FocusState is FocusState.Keyboard ? FocusState.Keyboard : FocusState.Programmatic;
                    Turn(to);
                    Show(MomentCalendar.Down(level));
                    Focus(state);
                }
            },
            (i, key) => larger[i] is { } from ? MomentCalendar.Move(level, from, key, mirrored) : null);
        back.Click += (_, _) => Leaf(MomentKey.PageUp);
        next.Click += (_, _) => Leaf(MomentKey.PageDown);
        title.Click += (_, _) => Show(MomentCalendar.Up(level));
        Say();
        return new StackPanel { Children = { new Grid { Children = { back, title, next } }, grid, above } };
    }

    private static void Name(Button button, string name, string tip)
    {
        ToolTipService.SetToolTip(button, tip);
        AutomationProperties.SetName(button, name);
    }

    /// <summary>A grid of equal columns that share its width, <paramref name="rows"/> rows of <paramref name="tall"/>.</summary>
    private static Grid Lines(int across, int rows, double tall)
    {
        var grid = new Grid();
        for (var i = 0; i < across; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var i = 0; i < rows; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(tall) });
        }

        return grid;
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
