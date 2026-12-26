using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using F = Themia.Sdk.Kit.ShellMetrics.Flyout;

namespace Themia.App.Shell;

/// <summary>
/// [S-2325] [S-2326] A page's flyout hung from its entry on the edit bar, Karpo's (karpo-app, docs/widgets.md
/// §575, §584; <c>FlyoutHost</c>, <c>Beak</c>): 580 wide, the page in it scrolling past 70 % of the work
/// area; a beak 8 tall and 16 across at its top pointing at the entry, the beak and the panel one shape
/// with one rim and one shadow; radius 8; Windows' ground (never the widgets' look). No title: the
/// entry names the page.
/// </summary>
internal sealed partial class PageFlyout : Grid
{
    /// <summary>The ground: the outline filled.</summary>
    private readonly Microsoft.UI.Xaml.Shapes.Path _ground = new()
    {
        Fill = ShellBrush.Of(ShellRole.CardBase),
        IsHitTestVisible = true,
    };

    /// <summary>The one rim round the panel and its beak.</summary>
    private readonly Microsoft.UI.Xaml.Shapes.Path _rim = new()
    {
        Stroke = ShellBrush.Of(ShellRole.FlyoutStroke),
        StrokeThickness = FamilyShape.Hairline,
        IsHitTestVisible = false,
    };

    private FlyoutSpot _spot;

    private readonly ScrollViewer _scroll = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollMode = ScrollMode.Enabled,
        IsTabStop = false,
    };

    /// <summary>[S-24353] What stands over the page while it scrolls (the Appearance's preview); empty for every other page.</summary>
    private readonly Border _pin = new() { Margin = new Thickness(F.Gutter, F.BeakHeight + F.Gutter, F.Gutter, 0), VerticalAlignment = VerticalAlignment.Top };

    /// <summary>[S-24353] The room the pinned part takes over the page.</summary>
    private double _pinRoom;

    private void Pin(FrameworkElement? part)
    {
        if (ReferenceEquals(_pin.Child, part))
        {
            return;
        }

        if (part?.Parent is Border before)
        {
            before.Child = null;
        }

        _pin.Child = part;

        // Measured once here, so the flyout hangs at its height at once; from then on its own size changes say it.
        _pin.Measure(new Size(F.Width, double.PositiveInfinity));
        UnderPin(part is null ? 0 : _pin.DesiredSize.Height - F.BeakHeight);
    }

    /// <summary>[S-24353] The page scrolls under the pinned part, never behind it.</summary>
    private void UnderPin(double room)
    {
        if (Math.Abs(room - _pinRoom) < 0.5)
        {
            return;
        }

        _pinRoom = room;
        _scroll.Margin = new Thickness(0, F.BeakHeight + room, 0, 0);
        PageResized?.Invoke();
    }

    public PageFlyout(PageView page)
    {
#if DEBUG
        Gallery.LiveCensus.ShellBuilt(this);
#endif
        Page = page ?? throw new ArgumentNullException(nameof(page));
        Width = F.Width;

        // [S-2350] The page as tall as its rows, never stretched to the flyout's room: the scroll viewer arranges its
        // content at least as tall as its viewport, so a card closed again shrank the rows but not the page, no size
        // change was heard and the flyout kept the opened card's height (owner, 2026-11-20).
        page.VerticalAlignment = VerticalAlignment.Top;
        page.SizeChanged += (_, _) => PageResized?.Invoke();
        _scroll.Content = page;
        _scroll.Margin = new Thickness(0, F.BeakHeight, 0, 0);
        _scroll.CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius);
        Children.Add(_ground);
        Children.Add(_rim);
        Children.Add(_scroll);
        Children.Add(_pin);
        _pin.SizeChanged += (_, e) => UnderPin(_pin.Child is null ? 0 : e.NewSize.Height + F.Gutter);
        page.PinTo = Pin;
        Shadow = new ThemeShadow();
        Translation = new Vector3(0, 0, ShellMetrics.Shadow.Elevation);

        // A press on the flyout is the flyout's: never the surface's (a rubber band, a deselect).
        PointerPressed += (_, e) => e.Handled = true;

        // [S-2346] A press held on the page, the controls' own included: the surface does not draw the page again
        // under it, so the row pressed is the row released and its click lands.
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => Pressed?.Invoke()), handledEventsToo: true);
        AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => LetGo?.Invoke()), handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, new PointerEventHandler((_, _) => LetGo?.Invoke()), handledEventsToo: true);
        AddHandler(PointerCanceledEvent, new PointerEventHandler((_, _) => LetGo?.Invoke()), handledEventsToo: true);
        AddHandler(PointerMovedEvent, new PointerEventHandler((_, e) =>
        {
            var buttons = e.GetCurrentPoint(this).Properties;
            if (!buttons.IsLeftButtonPressed && !buttons.IsRightButtonPressed && !buttons.IsMiddleButtonPressed)
            {
                LetGo?.Invoke();
            }
        }), handledEventsToo: true);
        page.BringIntoView += Reveal;
        page.Celebrated += Celebrate;

        // [S-2347] The user's own scrolling takes over from a glide.
        _scroll.AddHandler(PointerWheelChangedEvent, new PointerEventHandler((_, _) => UserScrolls()), handledEventsToo: true);
        _scroll.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => UserScrolls()), handledEventsToo: true);
        Unloaded += (_, _) =>
        {
            StopGlide();
            _pending = null;
            _scroll.LayoutUpdated -= OnSettled;
            EndConfetti();
        };
    }

    /// <summary>[S-23623] The confetti falling over the panel; null while none does.</summary>
    private ConfettiOverlay? _confetti;

    /// <summary>[S-23623] Whether confetti is falling now.</summary>
    internal bool Celebrating => _confetti is not null;

    /// <summary>
    /// [S-23623] One burst of confetti over the panel, once the page it is for is laid out and hung at its height; none
    /// while Windows' animation effects are off. It goes as it ends or with the flyout.
    /// </summary>
    private void Celebrate()
    {
        if (Glides && !DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, StartConfetti))
        {
            Core.Diagnostics.Log.Debug("pages", "no confetti: the dispatcher is shutting down");
        }
    }

    private void StartConfetti()
    {
        try
        {
            if (!IsLoaded)
            {
                return;
            }

            UpdateLayout();
            ShowConfetti().Play(EndConfetti);
        }
        catch (Exception ex)
        {
            // A dispatcher callback, and only a flourish: the page is whole without it.
            EndConfetti();
            Core.Diagnostics.Log.Error("pages", "the confetti could not be thrown", ex);
        }
    }

    /// <summary>[S-23623] A burst's pieces over the panel (never the beak), in the place of the one before; still until played or posed.</summary>
    internal ConfettiOverlay ShowConfetti()
    {
        EndConfetti();
        _confetti = new ConfettiOverlay(_spot.Width, _spot.Height) { Margin = new Thickness(0, F.BeakHeight, 0, 0) };
        Children.Add(_confetti);
        return _confetti;
    }

    private void EndConfetti()
    {
        if (_confetti is { } confetti)
        {
            _confetti = null;
            confetti.Stop();
            Children.Remove(confetti);
        }
    }

    /// <summary>[S-2347] The opened item waiting for the page and the flyout to settle at their new sizes.</summary>
    private FrameworkElement? _pending;

    private HeldTimer? _glide;

    private (double From, double To, System.Diagnostics.Stopwatch Since)? _gliding;

    /// <summary>[S-2347] The item last revealed and where the page stood before: worked out again where the flyout is hung at another height.</summary>
    private (FrameworkElement Element, double From)? _revealed;

    /// <summary>[S-2347] Where the waiting reveal scrolls from: the page's offset before the first reveal of the item.</summary>
    private double? _revealFrom;

    /// <summary>[S-2347] The user scrolls: a glide stops, and nothing is revealed again for them.</summary>
    private void UserScrolls()
    {
        StopGlide();
        _revealed = null;
    }

    /// <summary>
    /// [S-2347] Scroll <paramref name="element"/> (an opened card, a picker, a deep link's row) into sight as Karpo does:
    /// once the page has grown and the flyout has been hung again at its new height (an opened card makes the flyout
    /// taller before it makes it scroll), only as far as it takes, gliding.
    /// </summary>
    private void Reveal(FrameworkElement element)
    {
        StopGlide();
        _pending = element;
        _revealFrom = null;
        _scroll.LayoutUpdated -= OnSettled;
        _scroll.LayoutUpdated += OnSettled;
    }

    /// <summary>
    /// [S-2347] A layout pass done: once the viewport is the flyout's room and the page's extent its height (both after a
    /// change of size, the flyout's own following the page's), the scroll that shows the waiting item, from where it is.
    /// </summary>
    private void OnSettled(object? sender, object e)
    {
        if (_pending is not { } element)
        {
            _scroll.LayoutUpdated -= OnSettled;
            return;
        }

        try
        {
            if (element.XamlRoot is null || !IsUnder(element))
            {
                _pending = null;
                _scroll.LayoutUpdated -= OnSettled;
                return;
            }

            var room = Height - F.BeakHeight - _pinRoom;
            if (_scroll.ViewportHeight <= 0 || (!double.IsNaN(room) && Math.Abs(_scroll.ViewportHeight - room) > 0.5) || Math.Abs(_scroll.ExtentHeight - Page.ActualHeight) > 0.5)
            {
                return;
            }

            _pending = null;
            _scroll.LayoutUpdated -= OnSettled;
            var top = element.TransformToVisual(Page).TransformPoint(new Point(0, 0)).Y;
            var from = _revealFrom ?? _scroll.VerticalOffset;
            _revealFrom = null;
            _revealed = (element, from);
            var to = PageReveal.ScrollIntoView(from, _scroll.ViewportHeight, top, element.ActualHeight, _scroll.ExtentHeight, F.Gutter);
            from = _scroll.VerticalOffset;
            if (!PageReveal.Moves(from, to))
            {
                return;
            }

            if (!Glides)
            {
                _ = _scroll.ChangeView(null, to, null, disableAnimation: true);
                return;
            }

            _gliding = (from, to, System.Diagnostics.Stopwatch.StartNew());
            _glide ??= new HeldTimer(DispatcherQueue, GlideOn, repeats: true);
            _glide.Start(TimeSpan.FromMilliseconds(PageReveal.FrameMs));
        }
        catch (Exception ex)
        {
            _pending = null;
            _scroll.LayoutUpdated -= OnSettled;
            Core.Diagnostics.Log.Error("pages", "an opened item could not be scrolled into sight", ex);
        }
    }

    /// <summary>[S-2347] [S-23621] Whether the page moves: glides, its rainbow, its confetti (Windows' animation effects on); a render's stands still.</summary>
    public bool Glides => Held ?? Motion.SystemMotion.AnimationsEnabled;

    /// <summary>Renders: whether it moves, whatever the switches say.</summary>
    internal bool? Held { get; init; }

    /// <summary>[S-2347] The next step of the glide.</summary>
    private void GlideOn()
    {
        if (_gliding is not { } glide)
        {
            StopGlide();
            return;
        }

        var elapsed = glide.Since.Elapsed.TotalMilliseconds;
        _ = _scroll.ChangeView(null, PageReveal.Glide(glide.From, glide.To, elapsed), null, disableAnimation: true);
        if (PageReveal.Done(elapsed))
        {
            StopGlide();
        }
    }

    private void StopGlide()
    {
        _gliding = null;
        _glide?.Stop();
    }

    private bool IsUnder(DependencyObject element)
    {
        for (var node = element; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, Page))
            {
                return true;
            }
        }

        return false;
    }

    public PageView Page { get; }

    /// <summary>[S-13713] Where the panel stands on its layer (the beak not counted): what a drop onto the page lands on.</summary>
    public DipRect Panel => new(_spot.X, _spot.Y, _spot.Width, _spot.Height);

    /// <summary>[S-2346] A press landed on the flyout, a control's included.</summary>
    public event Action? Pressed;

    /// <summary>[S-2346] The press on the flyout let go: released, lost, cancelled, or the pointer seen with no button down.</summary>
    public event Action? LetGo;

    /// <summary>
    /// [S-2350] The page's rows grew or shrank (a card opened or closed, a picker unfolded, a sub-page): the flyout is
    /// to be hung again at the page's height (<see cref="ContentHeight"/>), both ways.
    /// </summary>
    public event Action? PageResized;

    /// <summary>How tall the page wants to be at the flyout's width, before the room cuts it.</summary>
    public double ContentHeight => ContentHeightAt(F.Width);

    /// <summary>[S-13707] How tall the page wants to be at <paramref name="width"/> (a page as wide as the bar), before the room cuts it.</summary>
    public double ContentHeightAt(double width)
    {
        Page.Measure(new Size(width, double.PositiveInfinity));
        return Page.DesiredSize.Height + _pinRoom;
    }

    /// <summary>[S-2325] Stand at <paramref name="spot"/> (its top the panel's; the beak above it).</summary>
    public void Place(FlyoutSpot spot)
    {
        // [S-2347] Hung at another height after an item was revealed: the reveal worked out again from where the page stood.
        if (_revealed is { } shown && Math.Abs(Height - (spot.Height + F.BeakHeight)) > 0.5 && _pending is null)
        {
            StopGlide();
            _pending = shown.Element;
            _revealFrom = shown.From;
            _scroll.LayoutUpdated -= OnSettled;
            _scroll.LayoutUpdated += OnSettled;
        }

        Width = spot.Width;
        Height = spot.Height + F.BeakHeight;
        Canvas.SetLeft(this, spot.X);
        Canvas.SetTop(this, spot.Y - F.BeakHeight);
        _spot = spot;
        _ground.Data = Outline(spot.Width, spot.Height, spot.Tip);
        _rim.Data = Outline(spot.Width, spot.Height, spot.Tip);
    }

    /// <summary>[S-2327] Scroll by a page or to an end (Page Up / Down, Home, End).</summary>
    public bool Scroll(Windows.System.VirtualKey key)
    {
        UserScrolls();
        var to = key switch
        {
            Windows.System.VirtualKey.PageDown => _scroll.VerticalOffset + _scroll.ViewportHeight,
            Windows.System.VirtualKey.PageUp => _scroll.VerticalOffset - _scroll.ViewportHeight,
            Windows.System.VirtualKey.Home => 0,
            Windows.System.VirtualKey.End => _scroll.ScrollableHeight,
            _ => double.NaN,
        };

        return !double.IsNaN(to) && _scroll.ChangeView(null, Math.Clamp(to, 0, _scroll.ScrollableHeight), null, disableAnimation: true);
    }

    /// <summary>
    /// [S-2326] The panel and its beak as one outline: the rounded rectangle <paramref name="width"/> ×
    /// <paramref name="height"/> under the beak's 8, the beak's tip <paramref name="tip"/> along its top,
    /// its sides at 45°; drawn half a hairline in so the rim falls on whole pixels. [S-16558] The widget gallery's window
    /// hangs from its button by the same outline.
    /// </summary>
    internal static PathGeometry Outline(double width, double height, double tip)
    {
        var h = FamilyShape.Hairline / 2;
        var r = ShellMetrics.OverlayRadius;
        var top = F.BeakHeight + h;
        var bottom = F.BeakHeight + height - h;
        var (left, right) = (h, width - h);
        var half = F.BeakWidth / 2;

        var figure = new PathFigure { StartPoint = new Point(left + r, top), IsClosed = true, IsFilled = true };
        void Line(double x, double y) => figure.Segments.Add(new LineSegment { Point = new Point(x, y) });
        void Arc(double x, double y) => figure.Segments.Add(new ArcSegment { Point = new Point(x, y), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise });

        Line(tip - half, top);
        Line(tip, h);
        Line(tip + half, top);
        Line(right - r, top);
        Arc(right, top + r);
        Line(right, bottom - r);
        Arc(right - r, bottom);
        Line(left + r, bottom);
        Arc(left, bottom - r);
        Line(left, top + r);
        Arc(left + r, top);

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
