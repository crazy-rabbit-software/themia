using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Widget.Character;

/// <summary>
/// [S-10200]..[S-10208] The character widget's view: its character's design drawn in a box scaled to the card as one, and the
/// one rig every character shares (<see cref="CharacterDesign"/>): it breathes or hovers, blinks, its eyes follow the pointer
/// anywhere over the display, it smiles under the pointer, jumps with hearts when clicked or stroked, dozes off when nothing moves
/// and starts when the pointer comes back (<see cref="CharacterBrain"/>). The loops are the compositor's (storyboards on
/// transforms and opacity); the mood changes on events and one timer (<see cref="CharacterBrain.NextChange"/>), never a poll.
/// Windows' animation effects off: it keeps its moods and faces, without motion.
/// </summary>
internal sealed partial class CharacterView : Grid, IWidgetView
{
    private const string Scope = "character";

    /// <summary>A press let go within this many DIPs of where it went down is a click.</summary>
    private const double ClickSlop = 4;

    private readonly Viewbox _box = new() { Stretch = Stretch.Uniform };
    private readonly Canvas _frame = new();
    private readonly Canvas _stage = new();
    private readonly Canvas _ground = new();
    private readonly Canvas _body = new();
    private readonly Canvas _breath = new();
    private readonly Canvas _light = new();
    private readonly Canvas _eyeOpen = new();
    private readonly Canvas _eyeBlink = new();
    private readonly Canvas _eyeLook = new();
    private readonly Path _shut = new();
    private readonly Path _mouth = new();
    private readonly Canvas _cheeks = new();
    private readonly Path _hearts = new();
    private readonly Path _zed = new();
    private readonly Path _bang = new();

    private readonly CompositeTransform _jump = new();
    private readonly CompositeTransform _breathe = new();
    private readonly ScaleTransform _opening = new();
    private readonly ScaleTransform _blinking = new();
    private readonly TranslateTransform _looking = new();
    private readonly TranslateTransform _rising = new();
    private readonly TranslateTransform _dozing = new();

    private Storyboard? _breatheLoop;
    private Storyboard? _blinkLoop;
    private Storyboard? _pulseLoop;
    private Storyboard? _zedLoop;

    private CharacterDesign _design = CharacterDesigns.Mochi;
    private CharacterBrain _brain = new(DateTimeOffset.UtcNow);
    private CharacterMood? _shown;
    private DispatcherQueueTimer? _timer;
    private UIElement? _watched;

    /// <summary>
    /// [S-1881] The handler on the display's root, held: <c>RemoveHandler</c> finds a handler by the delegate object it was
    /// added with, so a new delegate there removes nothing and the root kept every detached view alive.
    /// </summary>
    private readonly PointerEventHandler _moved;
    private Point? _pressedAt;
    private bool _animated;

    /// <summary>[S-10205] A preview card (the gallery, a render) stands still: no loop, so a render settles; its face still plays.</summary>
    private readonly bool _still;

    public CharacterView(bool still)
    {
        _still = still;
        _moved = OnMoved;
        _stage.Width = CharacterDesigns.Box;
        _stage.Height = CharacterDesigns.Box;
        _frame.Children.Add(_stage);
        _box.Child = _frame;
        Children.Add(_box);

        _body.RenderTransform = _jump;
        _breath.RenderTransform = _breathe;
        _eyeOpen.RenderTransform = _opening;
        _eyeBlink.RenderTransform = _blinking;
        _eyeLook.RenderTransform = _looking;
        _hearts.RenderTransform = _rising;
        _zed.RenderTransform = _dozing;
        _eyeOpen.Children.Add(_eyeBlink);
        _eyeBlink.Children.Add(_eyeLook);

        AddHandler(PointerPressedEvent, new PointerEventHandler(OnPressed), handledEventsToo: true);
        AddHandler(PointerReleasedEvent, new PointerEventHandler(OnReleased), handledEventsToo: true);
        Loaded += (_, _) => Watch();
        Unloaded += (_, _) => Unwatch();
        Build();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        ApplyConfig(config);
        Watch();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        var design = CharacterDesigns.Of(config is CharacterConfig own ? own.Style : CharacterStyle.Mochi);
        if (!ReferenceEquals(design, _design))
        {
            _design = design;
            Build();
        }
    }

    public void Detach()
    {
        Unwatch();
        _timer?.Stop();
        StopLoops();
    }

    // ---- the drawing -------------------------------------------------------------------------------------------------------

    /// <summary>[S-10206] The design drawn: its ground, its body and light, the rig's face and emotes over it; its loops started.</summary>
    private void Build()
    {
        StopLoops();
        _stage.Children.Clear();
        _ground.Children.Clear();
        _body.Children.Clear();
        _breath.Children.Clear();
        _light.Children.Clear();
        _eyeLook.Children.Clear();
        _cheeks.Children.Clear();

        var d = _design;
        _frame.Width = d.Frame.Width;
        _frame.Height = d.Frame.Height;
        Canvas.SetLeft(_stage, -d.Frame.X);
        Canvas.SetTop(_stage, -d.Frame.Y);
        foreach (var shape in d.Ground)
        {
            _ground.Children.Add(Shape(shape));
        }

        foreach (var shape in d.Body)
        {
            _breath.Children.Add(Shape(shape));
        }

        foreach (var shape in d.Light)
        {
            _light.Children.Add(Shape(shape));
        }

        // The cheeks under the eyes, the eyes (each an ink oval with its glint), their shut lines, the mouth.
        if (d.Blush is { } blush)
        {
            foreach (var cheek in new[] { d.LeftCheek, d.RightCheek }.OfType<ArtPoint>())
            {
                _cheeks.Children.Add(Shape(new ArtShape(CharacterFace.Round(cheek.X, cheek.Y, d.EyeWidth * 0.62, d.EyeWidth * 0.36), blush)));
            }
        }

        foreach (var eye in new[] { d.LeftEye, d.RightEye })
        {
            _eyeLook.Children.Add(Shape(new ArtShape(CharacterFace.Round(eye.X, eye.Y, d.EyeWidth / 2, d.EyeHeight / 2), d.EyeInk)));
            if (d.Shine is { } shine)
            {
                var r = d.EyeWidth * 0.17;
                _eyeLook.Children.Add(Shape(new ArtShape(CharacterFace.Round(eye.X + (d.EyeWidth * 0.18), eye.Y - (d.EyeHeight * 0.2), r, r), shine)));
            }
        }

        _opening.CenterY = _blinking.CenterY = (d.LeftEye.Y + d.RightEye.Y) / 2;
        _shut.Stroke = _mouth.Stroke = Brush(d.EyeInk);
        _mouth.Stroke = Brush(d.MouthInk);
        _shut.StrokeThickness = _mouth.StrokeThickness = CharacterFace.Ink(d.EyeWidth);
        _shut.StrokeStartLineCap = _shut.StrokeEndLineCap = _mouth.StrokeStartLineCap = _mouth.StrokeEndLineCap = PenLineCap.Round;
        _mouth.StrokeLineJoin = PenLineJoin.Round;

        _breath.Children.Add(_light);
        _breath.Children.Add(_cheeks);
        _breath.Children.Add(_eyeOpen);
        _breath.Children.Add(_shut);
        _breath.Children.Add(_mouth);
        _body.Children.Add(_breath);

        // The emotes over its head: hearts, a Z, an exclamation.
        var top = d.Body.Count > 0 ? Math.Max(8, d.LeftEye.Y - (d.EyeHeight * 3)) : 20;
        _hearts.Data = Geometry(CharacterFace.Heart(70, top, 10) + " " + CharacterFace.Heart(82, top + 8, 7));
        _hearts.Fill = Brush(d.Emote);
        _hearts.Opacity = 0;
        var zx = 74;
        _zed.Data = Geometry($"M {zx},{CharacterFace.N(top)} L {zx + 9},{CharacterFace.N(top)} L {zx},{CharacterFace.N(top + 9)} L {zx + 9},{CharacterFace.N(top + 9)}");
        _zed.Stroke = Brush(d.Mark);
        _zed.StrokeThickness = CharacterFace.Ink(d.EyeWidth);
        _zed.StrokeLineJoin = PenLineJoin.Round;
        _zed.StrokeStartLineCap = _zed.StrokeEndLineCap = PenLineCap.Round;
        _zed.Opacity = 0;
        _bang.Data = Geometry($"M 76,{CharacterFace.N(top - 6)} L 76,{CharacterFace.N(top + 5)} " + CharacterFace.Round(76, top + 10, 1.3, 1.3));
        _bang.Stroke = _zed.Stroke;
        _bang.Fill = _zed.Stroke;
        _bang.StrokeThickness = CharacterFace.Ink(d.EyeWidth) * CharacterFace.BangWeight;
        _bang.StrokeStartLineCap = _bang.StrokeEndLineCap = PenLineCap.Round;
        _bang.Opacity = 0;

        _jump.CenterX = _breathe.CenterX = CharacterDesigns.Box / 2;
        _jump.CenterY = _breathe.CenterY = CharacterDesigns.Box * 0.95;

        _stage.Children.Add(_ground);
        _stage.Children.Add(_body);
        _stage.Children.Add(_hearts);
        _stage.Children.Add(_zed);
        _stage.Children.Add(_bang);

        _animated = !_still && SystemMotion.AnimationsEnabled;
        StartLoops();
        var mood = _shown ?? _brain.Mood;
        _shown = null;
        Show(mood);
    }

    private static Path Shape(ArtShape shape) => new()
    {
        Data = Geometry(shape.Path),
        Fill = shape.Fill is { } fill ? Brush(fill) : null,
        Stroke = shape.Stroke is { } stroke ? Brush(stroke) : null,
        StrokeThickness = shape.StrokeWidth,
        StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        Opacity = shape.Alpha,
    };

    private static SolidColorBrush Brush(RgbColor colour) => new(HexBrush.Colour(colour));

    /// <summary>[S-10206] Path data (<see cref="ArtPath"/>) as a geometry.</summary>
    private static PathGeometry Geometry(string data)
    {
        var geometry = new PathGeometry();
        PathFigure? figure = null;
        foreach (var step in ArtPath.Parse(data))
        {
            var v = step.Values;
            switch (step.Command)
            {
                case 'M':
                    figure = new PathFigure { StartPoint = new Point(v[0], v[1]), IsFilled = true };
                    geometry.Figures.Add(figure);
                    break;
                case 'L':
                    figure?.Segments.Add(new LineSegment { Point = new Point(v[0], v[1]) });
                    break;
                case 'Q':
                    figure?.Segments.Add(new QuadraticBezierSegment { Point1 = new Point(v[0], v[1]), Point2 = new Point(v[2], v[3]) });
                    break;
                case 'C':
                    figure?.Segments.Add(new BezierSegment { Point1 = new Point(v[0], v[1]), Point2 = new Point(v[2], v[3]), Point3 = new Point(v[4], v[5]) });
                    break;
                case 'A':
                    figure?.Segments.Add(new ArcSegment
                    {
                        Size = new Size(v[0], v[1]),
                        RotationAngle = v[2],
                        IsLargeArc = v[3] != 0,
                        SweepDirection = v[4] != 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                        Point = new Point(v[5], v[6]),
                    });
                    break;
                case 'Z':
                    if (figure is not null)
                    {
                        figure.IsClosed = true;
                    }

                    break;
            }
        }

        return geometry;
    }

    // ---- the moods ---------------------------------------------------------------------------------------------------------

    /// <summary>[S-10202] [S-10204] A mood's face (eyes, mouth, cheeks), its emote and its one-off motion.</summary>
    private void Show(CharacterMood mood)
    {
        if (_shown == mood)
        {
            return;
        }

        var was = _shown;
        _shown = mood;
        var d = _design;
        var open = CharacterFace.EyesOpen(mood);
        _eyeOpen.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        _shut.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        _opening.ScaleY = CharacterFace.EyeOpening(mood);
        _shut.Data = Geometry(CharacterFace.ShutEye(d.LeftEye.X, d.LeftEye.Y, d.EyeWidth * 1.15, mood) + " " + CharacterFace.ShutEye(d.RightEye.X, d.RightEye.Y, d.EyeWidth * 1.15, mood));
        _mouth.Data = Geometry(CharacterFace.Mouth(d.Mouth.X, d.Mouth.Y, d.MouthWidth, mood, out var filled));
        _mouth.Fill = filled ? Brush(d.MouthInk) : null;
        _cheeks.Opacity = CharacterFace.Blush(mood);
        _bang.Opacity = mood == CharacterMood.Startled ? 1 : 0;
        if (mood is CharacterMood.Happy or CharacterMood.Asleep or CharacterMood.Excited)
        {
            _looking.X = _looking.Y = 0;
        }

        if (_breatheLoop is not null)
        {
            _breatheLoop.SpeedRatio = mood is CharacterMood.Sleepy or CharacterMood.Asleep ? 0.55 : mood is CharacterMood.Excited or CharacterMood.Startled ? 1.6 : 1;
        }

        Zed(mood == CharacterMood.Asleep);
        if (mood == CharacterMood.Excited && was != CharacterMood.Excited)
        {
            Play(Hop(-9, 0.42, squash: true));
            Play(Hearts());
        }
        else if (mood == CharacterMood.Startled)
        {
            Play(Hop(-5, 0.3, squash: false));
        }
    }

    // ---- the pointer -------------------------------------------------------------------------------------------------------

    /// <summary>[S-10204] Every pointer move over the display's surface (handled ones too): the eyes follow it, the mood hears of it.</summary>
    private void Watch()
    {
        if (_watched is not null || XamlRoot?.Content is not UIElement root)
        {
            return;
        }

        _watched = root;
        root.AddHandler(PointerMovedEvent, _moved, handledEventsToo: true);
        root.PointerExited += OnLeft;
    }

    private void Unwatch()
    {
        if (_watched is { } root)
        {
            root.RemoveHandler(PointerMovedEvent, _moved);
            root.PointerExited -= OnLeft;
            _watched = null;
        }
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        try
        {
            if (ActualWidth <= 0 || ActualHeight <= 0)
            {
                return;
            }

            var at = e.GetCurrentPoint(this).Position;
            var toView = _stage.TransformToVisual(this);
            var corner = toView.TransformPoint(new Point(0, 0));
            var far = toView.TransformPoint(new Point(CharacterDesigns.Box, CharacterDesigns.Box));
            var size = Math.Max(1, far.X - corner.X);
            var unit = size / CharacterDesigns.Box;
            var d = _design;
            var eyes = new Point(corner.X + ((d.LeftEye.X + d.RightEye.X) / 2 * unit), corner.Y + ((d.LeftEye.Y + d.RightEye.Y) / 2 * unit));
            var middle = new Point((corner.X + far.X) / 2, (corner.Y + far.Y) / 2);

            var mood = _brain.Moved(at.X - middle.X, at.Y - middle.Y, size * 0.7, DateTimeOffset.UtcNow);
            Show(mood);
            if (mood is not (CharacterMood.Happy or CharacterMood.Asleep or CharacterMood.Excited))
            {
                var gaze = CharacterFace.Gaze(at.X - eyes.X, at.Y - eyes.Y, size * 1.5);
                _looking.X = gaze.X * d.Look;
                _looking.Y = gaze.Y * d.Look;
            }

            Schedule();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the character could not follow the pointer", ex);
        }
    }

    private void OnLeft(object sender, PointerRoutedEventArgs e)
    {
        Show(_brain.Left(DateTimeOffset.UtcNow));
        Schedule();
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e) => _pressedAt = e.GetCurrentPoint(this).Position;

    /// <summary>[S-10203] A click on it (a press let go where it went down; the card's drag is no click): joy.</summary>
    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        var at = e.GetCurrentPoint(this).Position;
        if (_pressedAt is { } down && Math.Abs(at.X - down.X) <= ClickSlop && Math.Abs(at.Y - down.Y) <= ClickSlop)
        {
            Show(_brain.Clicked(DateTimeOffset.UtcNow));
            Schedule();
        }

        _pressedAt = null;
    }

    /// <summary>The one timer, set for the brain's next change by itself (a passing mood ending, sleep), or stopped.</summary>
    private void Schedule()
    {
        var now = DateTimeOffset.UtcNow;
        if (_brain.NextChange(now) is not { } next)
        {
            _timer?.Stop();
            return;
        }

        if (_timer is null)
        {
            _timer = DispatcherQueue.CreateTimer();
            _timer.IsRepeating = false;
            _timer.Tick += (_, _) =>
            {
                Show(_brain.Tick(DateTimeOffset.UtcNow));
                Schedule();
            };
        }

        _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(50, (next - now).TotalMilliseconds + 20));
        _timer.Start();
    }

    // ---- the motion --------------------------------------------------------------------------------------------------------

    /// <summary>[S-10205] The loops: breath or hover, blinks, a light's glow. None with Windows' animation effects off.</summary>
    private void StartLoops()
    {
        if (!_animated)
        {
            return;
        }

        _breatheLoop = _design.Floats
            ? Loop(_breathe, "TranslateY", 0, -3.5, 1.4, reverse: true)
            : Loop(_breathe, "ScaleY", 1, 1.035, 1.3, reverse: true, also: (_breathe, "ScaleX", 0.985));
        _breatheLoop.Begin();

        _blinkLoop = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        var blink = new DoubleAnimationUsingKeyFrames();
        blink.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.6)), Value = 1 });
        blink.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.68)), Value = 0.08 });
        blink.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.78)), Value = 1 });
        Storyboard.SetTarget(blink, _blinking);
        Storyboard.SetTargetProperty(blink, "ScaleY");
        _blinkLoop.Children.Add(blink);
        _blinkLoop.Begin();

        if (_design.Light.Count > 0)
        {
            _pulseLoop = Loop(_light, "Opacity", 1, 0.35, 1.1, reverse: true);
            _pulseLoop.Begin();
        }
    }

    private void StopLoops()
    {
        foreach (var loop in new[] { _breatheLoop, _blinkLoop, _pulseLoop, _zedLoop })
        {
            loop?.Stop();
        }

        _breatheLoop = _blinkLoop = _pulseLoop = _zedLoop = null;
    }

    private static Storyboard Loop(DependencyObject target, string property, double from, double to, double seconds, bool reverse, (DependencyObject Target, string Property, double To)? also = null)
    {
        var loop = new Storyboard { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = reverse };
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        var main = new DoubleAnimation { From = from, To = to, Duration = TimeSpan.FromSeconds(seconds), EasingFunction = ease };
        Storyboard.SetTarget(main, target);
        Storyboard.SetTargetProperty(main, property);
        loop.Children.Add(main);
        if (also is { } second)
        {
            var other = new DoubleAnimation { To = second.To, Duration = TimeSpan.FromSeconds(seconds), EasingFunction = ease };
            Storyboard.SetTarget(other, second.Target);
            Storyboard.SetTargetProperty(other, second.Property);
            loop.Children.Add(other);
        }

        return loop;
    }

    /// <summary>A hop of <paramref name="height"/> (up is negative) in <paramref name="seconds"/>, landing with a squash.</summary>
    private Storyboard Hop(double height, double seconds, bool squash)
    {
        var hop = new Storyboard();
        var up = new DoubleAnimationUsingKeyFrames();
        up.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds * 0.45)), Value = height, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        up.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds)), Value = 0, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } });
        Storyboard.SetTarget(up, _jump);
        Storyboard.SetTargetProperty(up, "TranslateY");
        hop.Children.Add(up);
        if (squash)
        {
            var flat = new DoubleAnimationUsingKeyFrames();
            flat.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds * 0.1)), Value = 0.88 });
            flat.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds * 0.3)), Value = 1.06 });
            flat.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds)), Value = 0.9 });
            flat.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds * 1.25)), Value = 1 });
            Storyboard.SetTarget(flat, _jump);
            Storyboard.SetTargetProperty(flat, "ScaleY");
            hop.Children.Add(flat);
        }

        return hop;
    }

    /// <summary>Hearts rising over its head and fading.</summary>
    private Storyboard Hearts()
    {
        var hearts = new Storyboard();
        var rise = new DoubleAnimation { From = 4, To = -14, Duration = TimeSpan.FromSeconds(1.2), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(rise, _rising);
        Storyboard.SetTargetProperty(rise, "Y");
        var fade = new DoubleAnimationUsingKeyFrames();
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 1 });
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.7)), Value = 1 });
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.2)), Value = 0 });
        Storyboard.SetTarget(fade, _hearts);
        Storyboard.SetTargetProperty(fade, "Opacity");
        hearts.Children.Add(rise);
        hearts.Children.Add(fade);
        return hearts;
    }

    /// <summary>A Z rising and fading over and over while it sleeps; shown still without motion.</summary>
    private void Zed(bool on)
    {
        _zedLoop?.Stop();
        _zedLoop = null;
        _zed.Opacity = on ? 1 : 0;
        if (!on || !_animated)
        {
            return;
        }

        _zedLoop = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        var rise = new DoubleAnimation { From = 4, To = -10, Duration = TimeSpan.FromSeconds(2.2) };
        Storyboard.SetTarget(rise, _dozing);
        Storyboard.SetTargetProperty(rise, "Y");
        var fade = new DoubleAnimationUsingKeyFrames();
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 0 });
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.5)), Value = 1 });
        fade.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.2)), Value = 0 });
        Storyboard.SetTarget(fade, _zed);
        Storyboard.SetTargetProperty(fade, "Opacity");
        _zedLoop.Children.Add(rise);
        _zedLoop.Children.Add(fade);
        _zedLoop.Begin();
    }

    private void Play(Storyboard story)
    {
        if (_animated)
        {
            story.Begin();
        }
    }

    /// <summary>[S-10209] A mood shown as it stands, the eyes ahead (the sample, a render's state): no hop, nothing rising.</summary>
    private void ShowStill(CharacterMood mood)
    {
        _animated = false;
        StopLoops();
        _brain = new CharacterBrain(DateTimeOffset.UtcNow);
        _shown = null;
        _looking.X = _looking.Y = 0;
        Show(mood);
        if (mood == CharacterMood.Excited)
        {
            _hearts.Opacity = 1;
        }
    }
}
