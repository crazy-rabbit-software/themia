using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20124] A time of day to pick: the hours (24, or 12 under AM and PM, as the user's clock counts), then the minutes in
/// fives; any other minute is typed in the row's box. Each pick stores the time it makes. The arrow keys move through a grid.
/// </summary>
internal static class ClockPicker
{
    private const int Across = 6;

    /// <summary>Its width: six cells.</summary>
    public const double Width = Across * P.MomentTime;

    public static StackPanel Of(PageRow row)
    {
        var moment = row.Moment!;
        var locale = Strings.Current;
        var use24 = RegionFormat.Current.Use24Hour;
        var held = moment.Time;
        var pm = held is { Hour: >= 12 };

        // A time alone needs no day; of both, it waits for the day it falls on.
        var enabled = !row.Disabled && (moment.Parts != MomentParts.Both || moment.Date is not null);
        void Pick(TimeOnly time) => Do(() => moment.Set(moment.Parts == MomentParts.Both ? moment.Date : null, time));

        Button Cell(string text, string tag, string said, bool holds, Func<TimeOnly> time)
        {
            var cell = MomentField.Cell(P.MomentTime, row.Key + tag);
            cell.IsEnabled = enabled;
            MomentField.Say(cell, LocaleFormat.Digits(locale, text), holds);
            AutomationProperties.SetName(cell, said + " " + text);
            cell.Click += (_, _) => Pick(time());
            return cell;
        }

        var stack = new StackPanel { Width = Width };
        void Head(Str words)
        {
            var head = CaptionText(words.Text());
            head.Margin = new Thickness(0, Fluent.Space1, 0, Fluent.Space1);
            stack.Children.Add(head);
        }

        Head(Str.SettingsPages_Moment_Hour);
        if (!use24)
        {
            Button Half(bool afternoon)
            {
                var half = MomentField.Cell(Width / 2, row.Key + "#half" + (afternoon ? 1 : 0));
                half.IsEnabled = enabled;
                MomentField.Say(half, afternoon ? LocaleFormat.Pm(locale) : LocaleFormat.Am(locale), held is not null && pm == afternoon);
                half.Click += (_, _) => Pick(MomentEntry.WithHalf(held, afternoon));
                return half;
            }

            stack.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { Half(false), Half(true) } });
        }

        var hour = Str.SettingsPages_Moment_Hour.Text();
        stack.Children.Add(Cells([.. MomentEntry.Hours(use24, pm).Select(h => Cell(MomentEntry.HourText(h, use24), "#hour" + h, hour, held?.Hour == h, () => MomentEntry.WithHour(held, h)))]));
        Head(Str.SettingsPages_Moment_Minutes);
        var minutes = Str.SettingsPages_Moment_Minutes.Text();
        stack.Children.Add(Cells([.. Enumerable.Range(0, 60 / MomentEntry.MinuteStep).Select(i => i * MomentEntry.MinuteStep).Select(m =>
            Cell(m.ToString("00", System.Globalization.CultureInfo.InvariantCulture), "#minute" + m, minutes, held?.Minute == m, () => MomentEntry.WithMinute(held, m)))]));
        return stack;
    }

    /// <summary>The cells six to a line, the arrow keys moving among them.</summary>
    private static Grid Cells(IReadOnlyList<Button> cells)
    {
        var grid = new Grid { XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled };
        for (var i = 0; i < Across; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(P.MomentTime) });
        }

        for (var i = 0; i < cells.Count; i++)
        {
            if (i % Across == 0)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            Grid.SetColumn(cells[i], i % Across);
            Grid.SetRow(cells[i], i / Across);
            grid.Children.Add(cells[i]);
        }

        return grid;
    }
}
