using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20124] A day, a time of day or both: a box at the row's end that says it in the user's formats and takes it typed
/// (Enter or leaving keeps it, Escape puts back what held), and the button in it that opens the selector in the row's card:
/// the <see cref="MonthPicker"/> and the <see cref="ClockPicker"/>, never a popup. Alt+Down or F4 in the box opens it too.
/// </summary>
internal static class MomentField
{
    /// <summary>The row: its name, why what was typed is not kept under it, the box with its button at the end.</summary>
    public static FrameworkElement Row(IInputPage page, PageRow row, bool open, Action toggle)
    {
        var moment = row.Moment!;
        var typable = MomentEntry.Typable(moment.Parts, moment.Date, moment.Time);
        var shown = row.Value ?? string.Empty;
        var box = new TextBox
        {
            Text = shown,
            PlaceholderText = MomentEntry.Typable(moment.Parts, DateOnly.FromDateTime(DateTime.Today), new TimeOnly(18, 0)),
            Width = P.ControlWide,
            MinHeight = P.Control,
            Padding = new Thickness(Fluent.Space3, Fluent.Space1, P.Spin + (2 * P.SpinInset), Fluent.Space1),
            VerticalContentAlignment = VerticalAlignment.Center,
            IsSpellCheckEnabled = false,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#box",
        };
        AutomationProperties.SetName(box, row.Text);

        // While it is typed into it holds what reads back in every language, else what the user's formats write.
        box.GotFocus += (_, _) =>
        {
            if (box.Text == shown)
            {
                box.Text = typable;
                box.SelectAll();
            }
        };

        void Restore()
        {
            page.Refused.Remove(row.Key);
            box.Text = shown;
        }

        bool Keep()
        {
            var typed = box.Text.Trim();
            if (typed == typable || typed == shown || (typed.Length == 0 && !moment.AllowEmpty))
            {
                Restore();
                return true;
            }

            var read = typed.Length == 0 ? (null, null) : MomentEntry.Read(moment.Parts, typed, moment.Date, moment.Time);
            if (read is not { } picked)
            {
                page.Refused[row.Key] = MomentEntry.Refusal(moment.Parts);
                page.Redraw();
                return false;
            }

            page.Refused.Remove(row.Key);
            page.Typed.Remove(MonthPicker.ShownKey(row.Key));
            Do(() => moment.Set(picked.Item1, picked.Item2));
            return true;
        }

        box.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case VirtualKey.Enter:
                    Keep();
                    e.Handled = true;
                    break;
                case VirtualKey.Escape when box.Text != typable:
                    page.Refused.Remove(row.Key);
                    box.Text = typable;
                    e.Handled = true;
                    break;
                case VirtualKey.F4:
                case VirtualKey.Down when e.KeyStatus.IsMenuKeyDown:
                    toggle();
                    e.Handled = true;
                    break;
            }
        };
        box.LostFocus += (_, _) => Keep();

        var button = Plain(new Button
        {
            Content = new FontIcon { Glyph = moment.Parts == MomentParts.Time ? Glyphs.Clock : Glyphs.Calendar, FontSize = Fluent.IconSize },
            Width = P.Spin,
            Height = P.Spin,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, P.SpinInset, 0),
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#head",
        });
        button.HorizontalAlignment = HorizontalAlignment.Right;
        button.VerticalAlignment = VerticalAlignment.Center;
        var says = (moment.Parts == MomentParts.Time ? Str.SettingsPages_Moment_PickTime : Str.SettingsPages_Moment_PickDate).Text();
        ToolTipService.SetToolTip(button, says);
        AutomationProperties.SetName(button, row.Text + ", " + says);
        AutomationProperties.SetItemStatus(button, open ? "expanded" : "collapsed");
        button.Click += (_, _) => toggle();

        var why = page.Refused.GetValueOrDefault(row.Key);
        var line = Lay(row, new Grid { Width = P.ControlWide, Children = { box, button } }, why ?? row.Caption, critical: why is not null);

        // The whole row opens it, as any card's head that opens; a press in the box types.
        line.Background = Fluent.Clear();
        line.Tapped += (_, e) =>
        {
            if (!row.Disabled && e.OriginalSource is DependencyObject source && !PartField.IsIn<Control>(source, line))
            {
                toggle();
            }
        };
        return line;
    }

    /// <summary>
    /// [S-20124] What the row opens: the month's days, the hours and minutes, or both, the time beside the days where the level
    /// has room for it, else under them.
    /// </summary>
    public static FrameworkElement Open(IInputPage page, PageRow row, int level)
    {
        var moment = row.Moment!;
        var days = moment.Parts == MomentParts.Time ? null : MonthPicker.Of(page, row);
        var clock = moment.Parts == MomentParts.Date ? null : ClockPicker.Of(row);
        if (days is null || clock is null)
        {
            var only = Within((FrameworkElement?)days ?? clock!, level);
            only.HorizontalAlignment = HorizontalAlignment.Left;
            return only;
        }

        days.HorizontalAlignment = HorizontalAlignment.Left;
        clock.HorizontalAlignment = HorizontalAlignment.Left;
        var beside = MonthPicker.Width + Fluent.Space6 + ClockPicker.Width <= P.WordsRoom(level);
        var both = new StackPanel
        {
            Orientation = beside ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = beside ? Fluent.Space6 : I.Pad,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { days, clock },
        };
        return Within(both, level);
    }

    /// <summary>A cell of a selector: a day, an hour, minutes; the one that holds on the accent, as Windows' calendar.</summary>
    internal static Button Cell(double width, string tag)
    {
        var cell = Plain(new Button
        {
            Width = width,
            Height = P.Control,
            Tag = tag,
        });
        cell.HorizontalAlignment = HorizontalAlignment.Center;
        return cell;
    }

    /// <summary>What a cell says and how: held on the accent, <paramref name="quiet"/> (another month's day) in the secondary text, <paramref name="marked"/> (today) in the accent's.</summary>
    internal static void Say(Button cell, string text, bool held, bool quiet = false, bool marked = false)
    {
        var words = Fluent.Text(marked && !held ? FamilyType.BodyStrong : FamilyType.Body);
        words.Text = text;
        words.HorizontalAlignment = HorizontalAlignment.Center;
        words.VerticalAlignment = VerticalAlignment.Center;
        words.Foreground = !cell.IsEnabled ? ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray)
            : held ? Family.Brush(ColourRole.TextOnAccent)
            : marked ? ShellBrush.Of(ShellRole.AccentText)
            : ThemeBrush.Of(quiet ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush", Colors.White);
        cell.Content = words;
        Brush rest = held ? Family.Brush(ColourRole.Accent) : Fluent.Clear();
        cell.Resources["ButtonBackground"] = rest;
        cell.Background = rest;
        if (held)
        {
            cell.Resources["ButtonBackgroundPointerOver"] = rest;
            cell.Resources["ButtonBackgroundPressed"] = rest;
        }
        else
        {
            cell.Resources["ButtonBackgroundPointerOver"] = ThemeBrush.Of("SubtleFillColorSecondaryBrush", Colors.Gray);
            cell.Resources["ButtonBackgroundPressed"] = ThemeBrush.Of("SubtleFillColorTertiaryBrush", Colors.DimGray);
        }

        AutomationProperties.SetItemStatus(cell, held ? "selected" : string.Empty);
    }
}
