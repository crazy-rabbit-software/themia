using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2302] [S-20121] The number box: a number without a natural range (a port, shares owned), or one a widget types.</summary>
internal static class NumberField
{
    /// <summary>The row: its name, the box at its end.</summary>
    public static FrameworkElement Row(PageRow row) => Lay(row, Box(row), row.Caption);

    /// <summary>
    /// [S-2302] [S-2309] A number box: 240 × 32, its value as the line writes it, − and + inside; a
    /// typed value read in the box's units and held to the range and the grain on Enter or leaving it,
    /// Escape restoring it; Up and Down step it.
    /// </summary>
    private static FrameworkElement Box(PageRow row)
    {
        var slider = row.Number!;
        var box = EntryBox(row, P.ControlWide);
        box.Padding = new Thickness(Fluent.Space3, Fluent.Space1, P.SpinsRoom, Fluent.Space1);

        void Step(int by)
        {
            TypedBox.Give(box);
            Do(() => slider.Commit((slider.Value ?? slider.Min) + (by * slider.Step)));
        }

        Button Spin(string glyph, int by, Str name)
        {
            var spin = Plain(new Button
            {
                Content = new FontIcon { Glyph = glyph, FontSize = Fluent.Space3 },
                Width = P.Spin,
                Height = P.Spin,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsEnabled = !row.Disabled && (by < 0 ? (slider.Value ?? slider.Min) > slider.Min : (slider.Value ?? slider.Min) < slider.Max),
                IsTabStop = false,
                Tag = row.Key + "#spin" + by,
            });
            spin.HorizontalAlignment = HorizontalAlignment.Right;
            AutomationProperties.SetName(spin, name.Text());
            spin.Click += (_, _) => Step(by);
            return spin;
        }

        var spins = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, P.SpinInset, 0),
            Children = { Spin(Glyphs.Minus, -1, Str.Common_Remove), Spin(Glyphs.Add, 1, Str.Common_Add) },
        };

        return new Grid { Width = P.ControlWide, Children = { box, spins } };
    }

    /// <summary>
    /// [S-2309] The box a number is typed into, <paramref name="width"/> wide: what is typed read in the box's units (a length of
    /// time's its own way, [S-20125]), held to the range and the grain on Enter or leaving it, Escape restoring what held; Up,
    /// Down and the wheel step it.
    /// </summary>
    public static TextBox EntryBox(PageRow row, double width)
    {
        var slider = row.Number!;
        // [S-2376] A number the selected widgets do not agree on says Mixed (the dash stood here mis-encoded).
        var shown = slider.Value is { } v ? slider.Format(v) : Str.Groups_Page_Mixed.Text();
        var box = new TextBox
        {
            Text = shown,
            Width = width,
            MinHeight = P.Control,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#box",
        };
        AutomationProperties.SetName(box, row.Text);
        TypedBox.Watch(box);

        void Keep()
        {
            TypedBox.Give(box);
            if (box.Text == shown)
            {
                return;
            }

            if ((row.Reads is { } reads ? reads(box.Text) : NumberEntry.Value(box.Text, slider.Max != 0 ? slider.Max : slider.Min, slider.Format)) is { } typed)
            {
                Do(() => slider.Commit(typed));
            }
            else
            {
                box.Text = shown;
                TypedBox.Give(box);
            }
        }

        void Step(int by)
        {
            TypedBox.Give(box);
            Do(() => slider.Commit((slider.Value ?? slider.Min) + (by * slider.Step)));
        }

        box.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case VirtualKey.Enter:
                    Keep();
                    e.Handled = true;
                    break;
                case VirtualKey.Escape when box.Text != shown:
                    box.Text = shown;
                    TypedBox.Give(box);
                    e.Handled = true;
                    break;
                case VirtualKey.Up:
                    Step(1);
                    e.Handled = true;
                    break;
                case VirtualKey.Down:
                    Step(-1);
                    e.Handled = true;
                    break;
            }
        };
        box.LostFocus += (_, _) => Keep();

        // [S-2370] The wheel over a number box steps it, as Karpo's (its §502); the page scrolls under the pointer elsewhere.
        box.PointerWheelChanged += (_, e) =>
        {
            var delta = e.GetCurrentPoint(box).Properties.MouseWheelDelta;
            if (row.Disabled || delta == 0)
            {
                return;
            }

            Step(delta > 0 ? 1 : -1);
            e.Handled = true;
        };

        return box;
    }
}
