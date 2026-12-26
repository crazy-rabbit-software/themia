using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Windows.System;

namespace Themia.App.Shell;

/// <summary>
/// [S-23310] The round clock dial of the time picker, as Android's (<see cref="ClockDial"/> places and reads it): the hours or the minutes round it, the hand
/// from its middle to the one that holds, on the accent. A press sets the number nearest it, a drag any minute; it says where it is as it moves
/// (<see cref="Moved"/>) and what it was let go at (<see cref="Kept"/>). The arrow keys step it, Page Up and Page Down further. Left to right in
/// every language, as a clock is.
/// </summary>
internal sealed partial class ClockFace : ContentControl
{
    /// <summary>How far the pointer goes before a press is a drag.</summary>
    private const double Drag = 4;

    private readonly double _size;
    private readonly bool _use24;
    private readonly int _step;
    private readonly Canvas _canvas;
    private readonly Line _hand = new() { StrokeThickness = FamilyShape.Stroke };
    private readonly Ellipse _handle = new();
    private readonly Ellipse _between = new() { Width = Drag, Height = Drag };
    private readonly Ellipse _middle = new() { Width = 2 * Drag, Height = 2 * Drag };
    private readonly List<(int Value, Border Place, TextBlock Words)> _numbers = [];

    private TimeOnly? _time;
    private DialPart _part;
    private bool? _pm;
    private Point? _pressed;
    private bool _dragged;

    public ClockFace(double size, bool use24, int step = 1)
    {
        (_size, _use24, _step) = (size, use24, step);
        (Width, Height) = (size, size);
        FlowDirection = FlowDirection.LeftToRight;
        IsTabStop = true;
        UseSystemFocusVisuals = true;
        var round = size / 2;
        CornerRadius = new CornerRadius(round);
        ManipulationMode = ManipulationModes.None;
        _handle.Width = _handle.Height = ClockDial.Handle(size);
        foreach (var part in new Shape[] { _handle, _middle })
        {
            part.Fill = Family.Brush(ColourRole.Accent);
        }

        _hand.Stroke = Family.Brush(ColourRole.Accent);
        _between.Fill = Family.Brush(ColourRole.TextOnAccent);
        _canvas = new Canvas
        {
            Width = size,
            Height = size,
            Children = { new Ellipse { Width = size, Height = size, Fill = Family.Brush(ColourRole.Track) }, _hand, _middle, _handle, _between },
        };
        Content = _canvas;

        PointerPressed += OnPressed;
        PointerMoved += OnMoved;
        PointerReleased += OnReleased;
        PointerCaptureLost += (_, _) => Release();
        KeyDown += OnKey;
    }

    /// <summary>The time under the hand, as it moves.</summary>
    public event Action<TimeOnly>? Moved;

    /// <summary>Let go: the time is kept, and with the pointer the hour goes on to the minutes.</summary>
    public event Action<TimeOnly, bool>? Kept;

    /// <summary>Enter on the hours: on to the minutes.</summary>
    public event Action? Entered;

    /// <summary>Show <paramref name="time"/>'s hour or minutes; none yet: the numbers alone.</summary>
    public void Show(DialPart part, TimeOnly? time)
    {
        var pm = time is { Hour: >= 12 };
        if (_numbers.Count == 0 || part != _part || (part == DialPart.Hour && !_use24 && pm != _pm))
        {
            (_part, _pm) = (part, pm);
            Number(pm);
        }

        (_part, _time) = (part, time);
        int? held = time is { } t ? (part == DialPart.Hour ? t.Hour : t.Minute) : null;
        foreach (var (value, _, words) in _numbers)
        {
            words.Foreground = Family.Brush(value == held ? ColourRole.TextOnAccent
                : part == DialPart.Hour && ClockDial.IsInner(value, _use24) ? ColourRole.TextSecondary : ColourRole.TextPrimary);
        }

        foreach (var shape in new Shape[] { _hand, _handle, _middle, _between })
        {
            shape.Visibility = held is null ? Visibility.Collapsed : Visibility.Visible;
        }

        if (held is not { } now)
        {
            return;
        }

        var (x, y) = ClockDial.At(part, now, _use24, _size);
        (_hand.X1, _hand.Y1, _hand.X2, _hand.Y2) = (_size / 2, _size / 2, x, y);
        Stand(_handle, x, y);
        Stand(_middle, _size / 2, _size / 2);
        Stand(_between, x, y);

        // Between two numbers the handle has a point in its middle, as Android's.
        _between.Visibility = _numbers.Any(n => n.Value == now) ? Visibility.Collapsed : Visibility.Visible;
        AutomationProperties.SetName(this, (part == DialPart.Hour ? Str.SettingsPages_Moment_Hour : Str.SettingsPages_Moment_Minutes).Text() + ", " + LocaleFormat.Time(time!.Value));
    }

    /// <summary>The numbers of the part shown, each in the middle of a box as large as the handle.</summary>
    private void Number(bool pm)
    {
        foreach (var (_, place, _) in _numbers)
        {
            _canvas.Children.Remove(place);
        }

        _numbers.Clear();
        var box = ClockDial.Handle(_size);
        foreach (var value in ClockDial.Numbers(_part, _use24, pm, _step))
        {
            var inner = _part == DialPart.Hour && ClockDial.IsInner(value, _use24);
            var words = Fluent.Text(inner ? FamilyType.Caption : FamilyType.Body);
            words.Text = LocaleFormat.Digits(Strings.Current, _part == DialPart.Minute ? value.ToString("00", CultureInfo.InvariantCulture)
                : _use24 && value != 0 ? value.ToString(CultureInfo.InvariantCulture) : MomentEntry.HourText(value, _use24));
            words.HorizontalAlignment = HorizontalAlignment.Center;
            words.VerticalAlignment = VerticalAlignment.Center;
            var place = new Border { Width = box, Height = box, Child = words };
            var (x, y) = ClockDial.At(_part, value, _use24, _size);
            Stand(place, x, y);
            _numbers.Add((value, place, words));
            _canvas.Children.Add(place);
        }
    }

    private static void Stand(FrameworkElement part, double x, double y)
    {
        Canvas.SetLeft(part, x - (part.Width / 2));
        Canvas.SetTop(part, y - (part.Height / 2));
    }

    private void Set(Point at)
    {
        if (ClockDial.Read(_part, at.X, at.Y, _size, _use24, _time is { Hour: >= 12 }, fives: !_dragged, _step) is { } value)
        {
            Show(_part, _part == DialPart.Hour ? MomentEntry.WithHour(_time, value) : MomentEntry.WithMinute(_time, value));
            Moved?.Invoke(_time!.Value);
        }
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        var at = e.GetCurrentPoint(this).Position;
        if (CapturePointer(e.Pointer))
        {
            (_pressed, _dragged) = (at, false);
            Focus(FocusState.Pointer);
            Set(at);
        }

        e.Handled = true;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed is not { } from)
        {
            return;
        }

        var at = e.GetCurrentPoint(this).Position;
        _dragged |= Math.Abs(at.X - from.X) > Drag || Math.Abs(at.Y - from.Y) > Drag;
        if (_dragged)
        {
            Set(at);
        }

        e.Handled = true;
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed is not null)
        {
            // Said once, here: the capture let go says it again, to nobody.
            Release();
            ReleasePointerCapture(e.Pointer);
            e.Handled = true;
        }
    }

    private void Release()
    {
        if (_pressed is null)
        {
            return;
        }

        _pressed = null;
        if (_time is { } time)
        {
            Kept?.Invoke(time, true);
        }
    }

    private void OnKey(object sender, KeyRoutedEventArgs e)
    {
        var (way, far) = e.Key switch
        {
            VirtualKey.Right or VirtualKey.Up => (1, false),
            VirtualKey.Left or VirtualKey.Down => (-1, false),
            VirtualKey.PageUp => (1, true),
            VirtualKey.PageDown => (-1, true),
            _ => (0, false),
        };
        if (way != 0)
        {
            var time = ClockDial.Step(_time ?? TimeOnly.MinValue, _part, way, far, _step);
            Show(_part, time);
            Moved?.Invoke(time);
            Kept?.Invoke(time, false);
            e.Handled = true;
        }
        else if (e.Key is VirtualKey.Enter or VirtualKey.Space && _part == DialPart.Hour)
        {
            Entered?.Invoke();
            e.Handled = true;
        }
    }
}
