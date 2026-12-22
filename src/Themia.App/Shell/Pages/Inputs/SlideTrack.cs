using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-20122] What a track runs over: its ends, its grain and where it stands (null: the selected widgets differ).</summary>
internal readonly record struct SlideRange(double Min, double Max, double Step, double? Value);

/// <summary>
/// [S-20122] [S-20123] The one track of the settings' sliders, Windows' slider. Nothing is written while it is held: a drag only
/// says what it stands at, so the page, which is drawn again on every write, is never drawn again under the pointer; the
/// release writes once, a key and a notch of the wheel write the step they make, and the drawing that follows is posted
/// ([S-2346]) and gives the keyboard back to the track of the same row.
/// </summary>
internal static class SlideTrack
{
    /// <summary>
    /// A track over <paramref name="range"/>: <paramref name="say"/> gets the words (<paramref name="format"/>) of where it stands
    /// as it moves, <paramref name="keep"/> the value it is left at, once and only where it changed.
    /// </summary>
    public static Slider Of(PageRow row, SlideRange range, Func<double, string> format, Action<string> say, Action<double> keep)
    {
        var track = new Slider
        {
            Minimum = range.Min,
            Maximum = range.Max,
            StepFrequency = range.Step,
            SmallChange = range.Step,
            LargeChange = range.Step,
            SnapsTo = SliderSnapsTo.StepValues,
            Value = range.Value ?? range.Min,
            Width = P.SlideTrack,
            VerticalAlignment = VerticalAlignment.Center,
            IsThumbToolTipEnabled = false,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#slide",
        };
        AutomationProperties.SetName(track, row.Text);
        AutomationProperties.SetItemStatus(track, row.Value ?? string.Empty);

        var kept = range.Value;
        void Keep()
        {
            if (kept is { } held && Math.Abs(held - track.Value) < range.Step / 1000)
            {
                return;
            }

            kept = track.Value;
            Do(() => keep(track.Value));
        }

        track.ValueChanged += (_, e) =>
        {
            var words = format(e.NewValue);
            say(words);
            AutomationProperties.SetItemStatus(track, words);
        };

        if (range.Value is null)
        {
            Unset(track);
        }

        // The slider handles its own presses and keys; what it came to is read after it.
        track.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, _) => Keep()), handledEventsToo: true);
        track.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler((_, _) => Keep()), handledEventsToo: true);
        track.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, e) =>
        {
            if (e.Key is VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down or VirtualKey.Home or VirtualKey.End or VirtualKey.PageUp or VirtualKey.PageDown)
            {
                Keep();
            }
        }), handledEventsToo: true);

        // [S-2370] The wheel steps it while it has the keyboard; the page scrolls under the pointer elsewhere.
        track.PointerWheelChanged += (_, e) =>
        {
            var delta = e.GetCurrentPoint(track).Properties.MouseWheelDelta;
            if (track.FocusState == FocusState.Unfocused || delta == 0)
            {
                return;
            }

            track.Value += delta > 0 ? range.Step : -range.Step;
            Keep();
            e.Handled = true;
        };
        return track;
    }

    /// <summary>
    /// [S-20465] A track whose widgets differ stands nowhere: neither thumb nor filled part, until it is pressed, stepped or
    /// has the keyboard (which has to see what it moves).
    /// </summary>
    private static void Unset(Slider track)
    {
        void Show(double opacity)
        {
            foreach (var part in new[] { "HorizontalThumb", "HorizontalDecreaseRect" })
            {
                if (Part(track, part) is { } drawn)
                {
                    drawn.Opacity = opacity;
                }
            }
        }

        track.Loaded += (_, _) => Show(track.FocusState == FocusState.Keyboard ? 1 : 0);
        track.ValueChanged += (_, _) => Show(1);
        track.GotFocus += (_, _) => Show(1);
        track.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => Show(1)), handledEventsToo: true);
    }

    private static FrameworkElement? Part(DependencyObject root, string name)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if ((child is FrameworkElement here && here.Name == name ? here : Part(child, name)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>A track and what stands at its end (its words, its box).</summary>
    public static StackPanel End(Slider track, FrameworkElement value)
    {
        value.VerticalAlignment = VerticalAlignment.Center;
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = P.Label, Children = { track, value } };
    }

    /// <summary>The room for the widest of <paramref name="texts"/>, from the words' column to the most it takes.</summary>
    public static double WordsWidth(IEnumerable<string> texts)
    {
        var widest = 0.0;
        foreach (var text in texts)
        {
            var probe = Fluent.Text(FamilyType.Body);
            probe.Text = text;
            probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            widest = Math.Max(widest, Math.Ceiling(probe.DesiredSize.Width));
        }

        return Math.Clamp(widest, P.SlideWords, P.SlideWordsMost);
    }
}
