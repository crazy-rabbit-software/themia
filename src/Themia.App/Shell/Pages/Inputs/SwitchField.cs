using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2302] [S-20121] The switch: Windows' toggle at the row's end, the whole row the target.</summary>
internal static class SwitchField
{
    /// <summary>[S-2302] A switch: On or Off before it, the whole row the switch.</summary>
    public static ToggleButton Row(PageRow row)
    {
        var end = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space3 };
        var state = Fluent.Text(FamilyType.Body, row.Disabled ? "TextFillColorDisabledBrush" : "TextFillColorPrimaryBrush");
        state.Text = row.On ? Str.Toggle_On.Text() : Str.Toggle_Off.Text();
        state.VerticalAlignment = VerticalAlignment.Center;
        state.MinWidth = P.SwitchWords;
        state.TextAlignment = TextAlignment.Right;
        end.Children.Add(state);
        end.Children.Add(SwitchArt(row.On, !row.Disabled));

        var toggle = Plain(new ToggleButton { Content = Lay(row, end, row.Caption), IsChecked = row.On, IsEnabled = !row.Disabled, Tag = row.Key + "#head" });
        AutomationProperties.SetName(toggle, row.Text);
        toggle.Click += (_, _) => Do(() => row.Toggle?.Invoke(!row.On));
        return toggle;
    }

    /// <summary>[S-3741] Windows' toggle switch, drawn: a 40 × 20 track with a 12 knob, the accent filled while on.</summary>
    private static Grid SwitchArt(bool on, bool enabled)
    {
        Brush track, stroke, knob;
        if (on)
        {
            track = enabled ? Family.Brush(ColourRole.Accent) : ShellBrush.Of(ShellRole.AccentDisabled);
            stroke = track;
            knob = enabled ? Family.Brush(ColourRole.TextOnAccent) : ShellBrush.Of(ShellRole.TextOnAccentDisabled);
        }
        else
        {
            track = ShellBrush.Of(enabled ? ShellRole.SwitchTrack : ShellRole.SwitchTrackDisabled);
            stroke = enabled ? Family.Brush(ColourRole.ControlStrongStroke) : ShellBrush.Of(ShellRole.SwitchRimDisabled);
            knob = Family.Brush(enabled ? ColourRole.TextSecondary : ColourRole.TextDisabled);
        }

        return new Grid
        {
            Width = P.SwitchWidth,
            Height = P.SwitchHeight,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Children =
            {
                new Border
                {
                    CornerRadius = Family.Round(P.SwitchWidth, P.SwitchHeight),
                    Background = track,
                    BorderBrush = stroke,
                    BorderThickness = new Thickness(Fluent.Hairline),
                },
                new Ellipse
                {
                    Width = P.Knob,
                    Height = P.Knob,
                    Fill = knob,
                    HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(P.KnobInset, 0, P.KnobInset, 0),
                },
            },
        };
    }
}
