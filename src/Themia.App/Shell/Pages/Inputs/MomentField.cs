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
            // [S-23820] What could not be read stays in the box, why under the name.
            Text = page.Refused.ContainsKey(row.Key) ? page.Typed.GetValueOrDefault(row.Key) ?? shown : shown,
            PlaceholderText = MomentEntry.Typable(moment.Parts, DateOnly.FromDateTime(DateTime.Today), new TimeOnly(18, 0)),
            Width = P.ControlWide,
            MinHeight = P.Control,
            Padding = new Thickness(Fluent.Space3, Fluent.Space1, P.SpinRoom, Fluent.Space1),
            VerticalContentAlignment = VerticalAlignment.Center,
            IsSpellCheckEnabled = false,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#box",
        };
        AutomationProperties.SetName(box, row.Text);
        TypedBox.Watch(box);

        // While it is typed into it holds what reads back in every language, else what the user's formats write.
        box.GotFocus += (_, _) =>
        {
            if (box.Text == shown)
            {
                box.Text = typable;
                TypedBox.Give(box);
                box.SelectAll();
            }
        };

        void Restore()
        {
            box.Text = shown;
            TypedBox.Give(box);
            Unrefuse();
        }

        bool Unrefuse()
        {
            page.Typed.Remove(row.Key);
            return page.Refused.Remove(row.Key);
        }

        bool Keep(bool left)
        {
            TypedBox.Give(box);
            Action draw = left ? page.Owe : () => page.Redraw();
            var refused = page.Refused.ContainsKey(row.Key);
            var typed = box.Text.Trim();
            if (typed == typable || typed == shown || (typed.Length == 0 && !moment.AllowEmpty))
            {
                Restore();
                if (refused)
                {
                    draw();
                }

                return true;
            }

            var read = typed.Length == 0 ? (null, null) : MomentEntry.Read(moment.Parts, typed, moment.Date, moment.Time);
            if (read is not { } picked)
            {
                var said = refused && page.Typed.GetValueOrDefault(row.Key) == box.Text;
                page.Refused[row.Key] = MomentEntry.Refusal(moment.Parts);
                page.Typed[row.Key] = box.Text;
                if (!said)
                {
                    draw();
                }

                return false;
            }

            Unrefuse();
            Forget(page, row);
            Do(() => moment.Set(picked.Item1, picked.Item2));
            if (moment.Span?.Read().Time == moment.Time)
            {
                // [S-24011] Kept as what held (a time between two steps): the row stays, so its box says it again.
                Restore();
            }

            return true;
        }

        box.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case VirtualKey.Enter:
                    Keep(left: false);
                    e.Handled = true;
                    break;
                case VirtualKey.Escape when box.Text != typable:
                    box.Text = typable;
                    TypedBox.Give(box);
                    if (Unrefuse())
                    {
                        page.Redraw();
                    }

                    e.Handled = true;
                    break;
                case VirtualKey.F4:
                case VirtualKey.Down when e.KeyStatus.IsMenuKeyDown:
                    toggle();
                    e.Handled = true;
                    break;
            }
        };
        box.LostFocus += (_, _) => Keep(left: true);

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
    /// [S-20124] What the row opens: the calendar, the clock dial, or both, the dial beside the days where the level has room for
    /// it, else under them; the calendar fills the room it has.
    /// </summary>
    public static FrameworkElement Open(IInputPage page, PageRow row, int level)
    {
        var moment = row.Moment!;
        // What it stands in is a little narrower than the page's own measure (the flyout's and the cards' strokes): it fills that, and only plans with this.
        var room = P.WordsRoom(level) - (4 * FamilyShape.Hairline);
        var left = room - Fluent.Space6 - P.MomentDialLeast;
        var beside = moment.Parts == MomentParts.Both && left >= MonthPicker.Least;
        var days = moment.Parts == MomentParts.Time ? null : MonthPicker.Of(page, row, beside ? P.MomentDayTall : P.MomentDayTallAlone);
        var clock = moment.Parts == MomentParts.Date ? null : ClockPicker.Of(page, row, beside ? P.MomentDialLeast : room);
        var opened = new Grid { ColumnSpacing = Fluent.Space6, RowSpacing = I.Pad };
        if (days is not null)
        {
            opened.Children.Add(days);
        }

        if (clock is not null)
        {
            opened.Children.Add(clock);
        }

        if (beside)
        {
            opened.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opened.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(clock, 1);
        }
        else if (days is not null && clock is not null)
        {
            opened.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            opened.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(clock, 1);
        }

        return Within(opened, level);
    }

    /// <summary>What the row's selector was turned to, forgotten: opened again it starts at what holds.</summary>
    public static void Forget(IInputPage page, PageRow row)
    {
        page.Typed.Remove(MonthPicker.ShownKey(row.Key));
        page.Typed.Remove(MonthPicker.LevelKey(row.Key));
        page.Typed.Remove(ClockPicker.PartKey(row.Key));
        page.Typed.Remove(ClockPicker.SpanKey(row.Key));
    }

    /// <summary>A button of a selector, as large as its place where no size is given: a day, a month, an arrow.</summary>
    internal static Button Cell(string tag, double width = double.NaN, double height = double.NaN)
    {
        var cell = Plain(new Button { Width = width, Height = height, Tag = tag });
        cell.HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        cell.VerticalAlignment = double.IsNaN(height) ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        cell.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        cell.VerticalContentAlignment = VerticalAlignment.Stretch;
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
        Dress(cell, words, held ? Family.Brush(ColourRole.Accent) : null);
        AutomationProperties.SetItemStatus(cell, held ? "selected" : string.Empty);
    }

    /// <summary>
    /// Words on a cell, on <paramref name="ground"/> where it has one. The ground is the content's own, over the button's: a drawn button's resources
    /// cannot be written again (WinUI throws), and a cell is said anew each time the calendar turns.
    /// </summary>
    internal static void Dress(Button cell, TextBlock words, Brush? ground)
        => cell.Content = new Border { Background = ground, CornerRadius = cell.CornerRadius, Child = words };
}
