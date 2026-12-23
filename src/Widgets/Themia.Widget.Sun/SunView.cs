using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Themia.Widget.Sun;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11110] The sun's day where the observer is, as a graphic, computed offline from the configured
/// latitude and longitude on the family's Chart tokens: the path across the sky (Arc) or the day as a
/// bar (Day bar, <see cref="SunDayBar"/>, [S-6046]). A large card
/// writes sunrise and sunset into the plot ([S-20778]); one too small for it takes a form of <see cref="SunForms"/>.
/// <para>
/// The path is the sun's <b>real</b> one — altitude against how far it is through its passage across
/// the sky — so it flattens in winter, towers in summer and barely lifts off the horizon inside the
/// polar circles. [S-167] Where the sun has been is the Chart's series: the accent at its stroke over
/// a wash of it; the stretch still to come is the Track role at the stroke, the night stretch under
/// the horizon a Track hairline. [S-168] All the astronomy lives in <see cref="Themia.Core.Astronomy"/>.
/// </para>
/// <para>
/// [S-15812] Both styles are a graph's plot, the card edge to edge (owner, 2026-11-19: "Plot edge to edge"; WR-1, WR-3):
/// the arc's horizon and path from the card's left edge to its right and its top to its foot; the day bar's track across
/// the card's middle from edge to edge, the daylight a wash from the card's top to its foot over its stretch. The sun's
/// marker is drawn where it stands, so at an edge of the card (noon on the top, a sunrise on the left) the card cuts it.
/// </para>
/// <para>
/// [S-19860] The base styles (Thin row, Row, Tile) draw one item on its base instead (<see cref="SunFace"/>, <see cref="ItemFace"/>):
/// what comes next, its time, the event after it and the day's length; the plot is hidden then and the card keeps its top inset.
/// </para>
/// </summary>
internal sealed partial class SunView : Grid, IWidgetView, IWidgetSizeAware, IWidgetTopEdge, IWidgetInset
{
    /// <summary>[S-20056] The plot is the card's box, its ends whole; an item keeps its base's padding.</summary>
    public ContentInset Inset => SunFace.BaseOf(_config.Style) is { } itemBase ? ContentInset.Of(itemBase) : ContentInset.None;

    /// <summary>[S-15812] The plot draws to the card's top edge: the card hands it its whole box; an item on a base does not ([S-19860]).</summary>
    public bool OwnsTopEdge => SunFace.BaseOf(_config.Style) is null;

    /// <summary>[S-19860] The item on its base, for the base styles.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-15812] The plot: the card's whole box (<see cref="PlotMark"/>), clipped there.</summary>
    private readonly Canvas _plot = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        IsHitTestVisible = false,

        // [S-1113] The day is a time axis (and east to west): left to right in every language.
        FlowDirection = FlowDirection.LeftToRight,
    };

    // The arc.
    private readonly Polygon _elapsedFill = new() { Opacity = FamilyShape.Wash };
    private readonly Polyline _dayTrack = new() { StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
    private readonly Polyline _nightTrack = new() { StrokeThickness = FamilyShape.Hairline, StrokeLineJoin = PenLineJoin.Round };
    private readonly Polyline _doneTrack = new() { StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
    private readonly Line _horizon = new() { StrokeThickness = FamilyShape.Hairline };
    private readonly Ellipse _sun = new() { Width = SunLayout.Dot, Height = SunLayout.Dot };

    /// <summary>[S-20778] Sunrise and sunset, written into a plot with room for them.</summary>
    private readonly TextBlock _riseAt = Family.Text(SunForms.StripStep, ColourRole.TextSecondary);
    private readonly TextBlock _setAt = Family.Text(SunForms.StripStep, ColourRole.TextSecondary);

    /// <summary>[S-6046] [S-15812] The day bar, across the card or down it.</summary>
    private readonly SunBar _bar = new();

    // [S-20776] The strip: sunrise, the daylight as a bar with the sun on it, sunset, scaled as one.
    private readonly SunBar _between = new();
    private readonly TextBlock _rise = Family.Text(SunForms.StripStep, ColourRole.TextPrimary);
    private readonly TextBlock _set = Family.Text(SunForms.StripStep, ColourRole.TextPrimary);
    private readonly StackPanel _stripRow = new() { Orientation = Orientation.Horizontal, Spacing = SunForms.StripGap, FlowDirection = FlowDirection.LeftToRight };
    private readonly ReadingFit _strip = new() { Visibility = Visibility.Collapsed };

    /// <summary>[S-20775] The form the card holds.</summary>
    private SunForm _form;

    private SunConfig _config = new();

    private Ticker? _ticker;
    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private DateTimeOffset _now = DateTimeOffset.Now;

    private WidgetArea _area;

    /// <summary>The plot's box: the card's.</summary>
    private (double Width, double Height) _box;

    public SunView(IWidgetHost host)
    {
        _face = new ItemFace(host) { Visibility = Visibility.Collapsed };
        var accent = Family.Brush(ColourRole.Accent);
        var track = Family.Brush(ColourRole.Track);
        _elapsedFill.Fill = accent;
        _doneTrack.Stroke = accent;
        _dayTrack.Stroke = track;
        _nightTrack.Stroke = track;
        _horizon.Stroke = track;

        foreach (var shape in (UIElement[])[_elapsedFill, _dayTrack, _nightTrack, _doneTrack, _horizon, _sun, _bar.Root, _riseAt, _setAt])
        {
            _plot.Children.Add(shape);
        }

        // [S-15812] The plot is the card's whole box: the view owns the card's top edge (IWidgetTopEdge).
        PlotMark.Mark(_plot);
        Children.Add(_plot);
        foreach (var part in (FrameworkElement[])[_rise, _between.Root, _set])
        {
            part.VerticalAlignment = VerticalAlignment.Center;
            _stripRow.Children.Add(part);
        }

        _strip.Parts.Add(_stripRow);
        Children.Add(_strip);
        Children.Add(_face);

        // Nothing shows until the first lay.
        _plot.Visibility = Visibility.Collapsed;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;

        // [S-1110] The texts follow the app's language. A static event: Detach unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    /// <summary>The language changed: the drawing has no words; laid again all the same.</summary>
    private void OnLanguage(Locale locale) => Lay();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as SunConfig ?? new SunConfig();
        Resubscribe();

        Lay();
    }

    /// <summary>[S-663] The card's word on how much room there is.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    private void Resubscribe()
    {
        // Only when the cadence actually changed: remaking the subscription on every config touch
        // made dragging a settings slider stutter for every widget on the desktop.
        _ = _tick.Set(_ticker, _config.TickInterval, Tick);
    }

    private void Tick()
    {
        _now = DateTimeOffset.Now;
        Refresh();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _tick.Dispose();
    }

    /// <summary>[S-15812] The plot fills the card in either style.</summary>
    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        // [S-19860] A base style: the item, never the plot.
        if (SunFace.BaseOf(_config.Style) is not null)
        {
            _plot.Visibility = _strip.Visibility = Visibility.Collapsed;
            _face.Visibility = Visibility.Visible;
            _face.Margin = default;
            _face.In(_config);
            _face.Size(_area);
            Refresh();
            return;
        }

        // [S-20775] The form the card holds; in one too small for a drawing the next event as the thin row draws it, whose
        // list stands on the card's top edge over an inset the card does not give a plot.
        _form = SunForms.Fit(_config.Style, _area.Width, _area.Height, Times() is null ? 0 : TimeWidth());
        _face.Visibility = Show(_form == SunForm.Next);
        _strip.Visibility = Show(_form == SunForm.Strip);
        if (_form == SunForm.Next)
        {
            _plot.Visibility = Visibility.Collapsed;
            _face.Margin = new Thickness(0, FamilySpace.Inset, 0, 0);
            _face.List.Arrangement = Themia.Sdk.Bases.ItemBases.Style(ItemBase.Thin);
            _face.List.Alone = true;
            _face.Size(_area with { Height = Math.Max(1, _area.Height - FamilySpace.Inset) });
            Refresh();
            return;
        }

        if (_form == SunForm.Strip)
        {
            _plot.Visibility = Visibility.Collapsed;
            Refresh();
            return;
        }

        var bar = _form != SunForm.Arc;

        // [S-6005] One style's shapes, never the other's.
        foreach (var shape in (UIElement[])[_elapsedFill, _dayTrack, _nightTrack, _doneTrack, _horizon, _sun])
        {
            shape.Visibility = Show(!bar);
        }

        _bar.Root.Visibility = Show(bar);

        // The card's whole box, which the card hands the view (it owns the top edge).
        _box = (_area.Width, _area.Height);
        _plot.Width = _box.Width;
        _plot.Height = _box.Height;
        _plot.Clip = new RectangleGeometry { Rect = new Rect(0, 0, _box.Width, _box.Height) };
        _plot.Visibility = Visibility.Visible;
        Refresh();
    }

    /// <summary>Redraw at the instant in hand. Called on a tick, a config change and a resize.</summary>
    private void Refresh()
    {
        if (SunFace.BaseOf(_config.Style) is { } itemBase)
        {
            ShowItem(itemBase);
            return;
        }

        switch (_form)
        {
            case SunForm.Next:
                ShowItem(ItemBase.Thin);
                break;
            case SunForm.Strip:
                DrawStrip();
                break;
            default:
                Redraw();
                break;
        }
    }

    /// <summary>[S-19860] The item at the instant in hand; the thin row and the tile its title and time alone.</summary>
    private void ShowItem(ItemBase itemBase)
    {
        var item = SunFace.Item(Strings.Current, _now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local);
        var (shown, shape) = SunFace.On(itemBase, item);
        _face.Show(shown, new ItemDraw([], shape));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, item.Tooltip);
    }

    /// <summary>The day's sunrise and sunset; null where the sun does not do both today.</summary>
    private (DateTimeOffset Rise, DateTimeOffset Set)? Times()
        => SolarPosition.TimesFor(_now, _config.EffectiveLatitude, _config.EffectiveLongitude) is { Sunrise: { } rise, Sunset: { } set } && set > rise ? (rise, set) : null;

    /// <summary>The widest time of day of the language at the strip's step: held, so the strip never changes with the season.</summary>
    private static double TimeWidth()
    {
        var worst = SunFace.Worst(Strings.Current);
        return HeroFit.Ems(worst.Value + worst.Unit) * SunForms.StripStep.FontSize;
    }

    /// <summary>[S-20776] The strip: the times at the scale the card's height gives them, the daylight's bar the rest of the width.</summary>
    private void DrawStrip()
    {
        if (Times() is not { } day)
        {
            Lay();
            return;
        }

        var (width, height) = (_area.Width, _area.Height);
        var need = SunForms.StripNeed(TimeWidth());
        var scale = SunForms.StripScale(TimeWidth(), width, height);
        var (x, y) = (need.InsetAt(width), need.InsetAt(height));
        _strip.Margin = new Thickness(x, y, x, y);
        _rise.Text = SunFace.Clock(Strings.Current, day.Rise, TimeZoneInfo.Local);
        _set.Text = SunFace.Clock(Strings.Current, day.Set, TimeZoneInfo.Local);
        var times = 0.0;
        foreach (var text in new[] { _rise, _set })
        {
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            times += Math.Ceiling(text.DesiredSize.Width) + SunForms.StripGap;
        }

        // The stretch the sun has done is the accent, as the arc's; before sunrise and after sunset it waits at the bar's end.
        var share = Math.Clamp((_now - day.Rise) / (day.Set - day.Rise), 0, 1);
        var up = _now >= day.Rise && _now <= day.Set;
        var length = Math.Max(SunForms.StripBar, Math.Floor(((width - (2 * x)) / scale) - times));
        _between.Draw(length, SunLayout.Dot, (0, up ? share : 0), share, up, 1, down: false, wash: false);
        _strip.Refit();
    }

    /// <summary>
    /// Rebuild the drawing. Cheap by construction: a few shapes and about a hundred points,
    /// recomputed only on a tick, a config change or a resize — never per frame.
    /// </summary>
    private void Redraw()
    {
        var (width, height) = _box;
        if (!_area.IsMeasured || !(width > 0) || !(height > 0))
        {
            return;
        }

        var latitude = _config.EffectiveLatitude;
        var longitude = _config.EffectiveLongitude;

        if (_form != SunForm.Arc)
        {
            // [S-6046] [S-15812] Midnight to midnight, the daylight lit over a wash of it, now a dot. A bar's marks grow with its breadth.
            var plan = SunDayBar.Of(_now, SolarPosition.TimesFor(_now, latitude, longitude), TimeZoneInfo.Local);
            var down = _form == SunForm.Column;
            var line = SunLayout.Natural(SunStyle.DayBar);
            var (length, breadth) = down ? (height, width) : (width, height);
            _bar.Draw(width, height, plan.Daylight, plan.Now, plan.NowLit, SunForms.Marks(length, breadth, line.Width, line.Height), down, wash: true);
            WriteTimes(plan.Daylight);
            return;
        }

        WriteTimes(default);

        // [S-20777] The marks with the card.
        var sky = SunLayout.Natural(SunStyle.Arc);
        var marks = SunForms.Marks(width, height, sky.Width, sky.Height);
        _dayTrack.StrokeThickness = _doneTrack.StrokeThickness = FamilyShape.Stroke * marks;
        _nightTrack.StrokeThickness = _horizon.StrokeThickness = FamilyShape.Hairline * Math.Max(1, marks);
        _sun.Width = _sun.Height = SunLayout.Dot * marks;

        // [S-15812] The path in the whole plot: the day from its left edge to its right, noon on its top, the night's
        // lowest on its foot.
        var ground = SolarPosition.SubsolarPoint(_now);
        var declination = ground.Latitude;
        var position = SkyPath.PositionOf(ground, latitude, longitude);
        var plot = SunPathPlot.For(width, height, latitude, declination);

        _dayTrack.Points = ToPoints(SunPathGeometry.Curve(SkyPath.Samples(declination, latitude, false), plot));
        _nightTrack.Points = ToPoints(SunPathGeometry.Curve(SkyPath.Samples(declination, latitude, true), plot));

        if (position.Up)
        {
            var elapsed = SkyPath.Samples(declination, latitude, false, 32, 0, position.Progress);
            _elapsedFill.Points = ToPoints(SunPathGeometry.Area(elapsed, plot));
            _doneTrack.Points = ToPoints(SunPathGeometry.Curve(elapsed, plot));
        }

        _elapsedFill.Visibility = Show(position.Up);
        _doneTrack.Visibility = Show(position.Up);

        _horizon.X1 = 0;
        _horizon.X2 = width;
        _horizon.Y1 = plot.HorizonY;
        _horizon.Y2 = plot.HorizonY;

        // The sun under the horizon is still drawn, a role lower, so the night reads as the same journey.
        Place(_sun, plot.PointAt(new SkySample(position.Progress, position.AltitudeDegrees)));
        _sun.Fill = Family.Brush(position.Up ? ColourRole.Accent : ColourRole.TextTertiary);
    }

    /// <summary>[S-20778] The day's two times in the plot, scaled with its marks; <paramref name="daylight"/>: the bar's lit stretch.</summary>
    private void WriteTimes((double From, double To) daylight)
    {
        var (width, height) = _box;
        var day = Times();
        var scale = day is null ? 0 : SunForms.TimesScale(_form, width, height, TimeWidth());
        _riseAt.Visibility = _setAt.Visibility = Show(scale > 0);
        if (day is not { } today || scale <= 0)
        {
            return;
        }

        _riseAt.Text = SunFace.Clock(Strings.Current, today.Rise, TimeZoneInfo.Local);
        _setAt.Text = SunFace.Clock(Strings.Current, today.Set, TimeZoneInfo.Local);
        var (rise, line) = Sized(_riseAt);
        var (set, _) = Sized(_setAt);
        const double inset = FamilySpace.Inset;
        switch (_form)
        {
            case SunForm.Arc:
                // The corners over the path: it leaves the horizon at either edge.
                At(_riseAt, inset, inset);
                At(_setAt, width - inset - set, inset);
                break;
            case SunForm.Column:
                At(_riseAt, inset, Math.Max(inset, (daylight.From * height) - line - FamilySpace.S1));
                At(_setAt, inset, Math.Min(height - inset - line, (daylight.To * height) + FamilySpace.S1));
                break;
            default:
                if (SunForms.TimesAt(daylight, width, rise, set, FamilySpace.S2) is not { } at)
                {
                    _riseAt.Visibility = _setAt.Visibility = Visibility.Collapsed;
                    break;
                }

                At(_riseAt, at.Rise, height - inset - line);
                At(_setAt, at.Set, height - inset - line);
                break;
        }

        (double Width, double Height) Sized(TextBlock text)
        {
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            text.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
            return (text.DesiredSize.Width * scale, text.DesiredSize.Height * scale);
        }

        static void At(TextBlock text, double x, double y)
        {
            Canvas.SetLeft(text, x);
            Canvas.SetTop(text, y);
        }
    }

    private static void Place(Ellipse dot, PlotPoint centre)
    {
        Canvas.SetLeft(dot, centre.X - (dot.Width / 2));
        Canvas.SetTop(dot, centre.Y - (dot.Height / 2));
    }

    private static PointCollection ToPoints(IReadOnlyList<PlotPoint> points)
    {
        var collection = new PointCollection();

        foreach (var point in points)
        {
            collection.Add(new Point(point.X, point.Y));
        }

        return collection;
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
