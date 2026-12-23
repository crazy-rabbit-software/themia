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

    /// <summary>[S-20775] [S-20778] Sunrise and sunset; where one alone is said, the next event's in the first.</summary>
    private readonly TextBlock _riseAt = Family.Text(SunForms.TimeStep, ColourRole.TextSecondary);
    private readonly TextBlock _setAt = Family.Text(SunForms.TimeStep, ColourRole.TextSecondary);

    /// <summary>[S-20775] The glyph of a card too small for a drawing.</summary>
    private readonly FontIcon _glyph = Family.Glyph(Glyphs.Sun, role: ColourRole.TextPrimary);

    /// <summary>[S-6046] [S-15812] The day bar, across the card or down it.</summary>
    private readonly SunBar _bar = new();

    /// <summary>[S-20775] The form the card holds.</summary>
    private SunFit _fitted;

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

        foreach (var shape in (UIElement[])[_elapsedFill, _dayTrack, _nightTrack, _doneTrack, _horizon, _sun, _bar.Root, _riseAt, _setAt, _glyph])
        {
            _plot.Children.Add(shape);
        }

        // [S-15812] The plot is the card's whole box: the view owns the card's top edge (IWidgetTopEdge).
        PlotMark.Mark(_plot);
        Children.Add(_plot);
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
            _plot.Visibility = Visibility.Collapsed;
            _face.Visibility = Visibility.Visible;
            _face.Margin = default;
            _face.In(_config);
            _face.Size(_area);
            Refresh();
            return;
        }

        // [S-20775] The form the card holds.
        _face.Visibility = Visibility.Collapsed;
        var (time, figures) = TimeWidths();
        _fitted = SunForms.Fit(_config.Style, _area.Width, _area.Height, time, figures, Times() is not null);
        var arc = _fitted.Form is SunForm.Arc or SunForm.ArcOver;

        // [S-6005] One style's shapes, never the other's.
        foreach (var shape in (UIElement[])[_elapsedFill, _dayTrack, _nightTrack, _doneTrack, _horizon, _sun])
        {
            shape.Visibility = Show(arc);
        }

        _bar.Root.Visibility = Show(!arc && !_fitted.Next && _fitted.Form != SunForm.Glyph);
        _glyph.Visibility = Show(_fitted.Next || _fitted.Form == SunForm.Glyph);
        _riseAt.Visibility = Show(_fitted.Time > 0);
        _setAt.Visibility = Show(_fitted.Both);
        var role = Family.Brush(_fitted.Form is SunForm.Strip or SunForm.Upright || _fitted.Next ? ColourRole.TextPrimary : ColourRole.TextSecondary);
        _riseAt.Foreground = _setAt.Foreground = role;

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

        Redraw();
        if (_area.IsMeasured)
        {
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, SunFace.Item(Strings.Current, _now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local).Tooltip);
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

    /// <summary>The widest time of day of the language for each DIP of its size, whole and without its AM or PM: held, so no form changes with the season.</summary>
    private static (double Time, double Figures) TimeWidths()
    {
        var worst = SunFace.Worst(Strings.Current);
        return (HeroFit.Ems(worst.Value + worst.Unit), HeroFit.Ems(worst.Value));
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

        if (_fitted.Next || _fitted.Form == SunForm.Glyph)
        {
            DrawNext(width, height);
            return;
        }

        if (_fitted.Form is SunForm.Strip or SunForm.Upright)
        {
            DrawStrip(width, height);
            return;
        }

        if (_fitted.Form is not (SunForm.Arc or SunForm.ArcOver))
        {
            // [S-6046] [S-15812] Midnight to midnight, the daylight lit over a wash of it, now a dot. A bar's marks grow with its breadth.
            var plan = SunDayBar.Of(_now, SolarPosition.TimesFor(_now, latitude, longitude), TimeZoneInfo.Local);
            var down = _fitted.Form == SunForm.Column;
            var line = SunLayout.Natural(SunStyle.DayBar);
            var (length, breadth) = down ? (height, width) : (width, height);
            Canvas.SetLeft(_bar.Root, 0);
            Canvas.SetTop(_bar.Root, 0);
            _bar.Draw(width, height, plan.Daylight, plan.Now, plan.NowLit, SunForms.Marks(length, breadth, line.Width, line.Height), down, WriteTimes(plan.Daylight));
            return;
        }

        WriteTimes(default);
        if (_fitted.Form == SunForm.ArcOver)
        {
            height -= Ink + (2 * SunForms.PlotInset(width));
        }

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

    /// <summary>The capitals' height of a time as it is drawn.</summary>
    private double Ink => _fitted.Time * LineInk.FaceCap;

    /// <summary>[S-20775] The glyph and the next event's time, the pair in the card's middle; the glyph as large as the time leaves it.</summary>
    private void DrawNext(double width, double height)
    {
        var room = Math.Min(width - (2 * FamilySpace.CentredInsetAt(width)), height - (2 * FamilySpace.CentredInsetAt(height)));
        if (_fitted.Form == SunForm.Glyph)
        {
            Stand(Math.Max(SunForms.GlyphLeast, room), width / 2, height / 2);
            return;
        }

        var item = SunFace.Item(Strings.Current, _now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local);
        _riseAt.Text = item.End?.Value ?? string.Empty;
        var wide = Sized(_riseAt);
        if (_fitted.Form == SunForm.NextBeside)
        {
            var gap = Math.Min(FamilySpace.S2, Math.Max(SunForms.GlyphGap, (width - (2 * SunForms.PairInset) - SunForms.GlyphLeast - wide) / 3));
            var glyph = Math.Max(SunForms.GlyphLeast, Math.Min(Math.Min(room, _fitted.Time * 1.5), width - (2 * SunForms.PairInset) - wide - gap));
            var start = (width - glyph - gap - wide) / 2;
            Stand(glyph, start + (glyph / 2), height / 2);
            At(_riseAt, start + glyph + gap, (height - Ink) / 2);
            return;
        }

        var between = Math.Max(SunForms.GlyphGap, Math.Min(FamilySpace.S2, height / 12));
        var over = Math.Max(SunForms.GlyphLeast, Math.Min(room - between - Ink, 3 * _fitted.Time));
        var top = (height - over - between - Ink) / 2;
        Stand(over, width / 2, top + (over / 2));
        At(_riseAt, (width - wide) / 2, top + over + between);

        void Stand(double size, double x, double y)
        {
            (_glyph.FontSize, _glyph.Width, _glyph.Height) = (size, size, size);
            Canvas.SetLeft(_glyph, x - (size / 2));
            Canvas.SetTop(_glyph, y - (size / 2));
        }
    }

    /// <summary>[S-20776] Sunrise, the daylight's bar with the sun on it, sunset: across the card, or down it.</summary>
    private void DrawStrip(double width, double height)
    {
        if (Times() is not { } day)
        {
            Lay();
            return;
        }

        _riseAt.Text = Said(day.Rise);
        _setAt.Text = Said(day.Set);
        var (rise, set) = (Sized(_riseAt), Sized(_setAt));

        // The stretch the sun has done is the accent, as the arc's; before sunrise and after sunset it waits at the bar's end.
        var share = Math.Clamp((_now - day.Rise) / (day.Set - day.Rise), 0, 1);
        var up = _now >= day.Rise && _now <= day.Set;
        var stretch = (0.0, up ? share : 0);
        if (_fitted.Form == SunForm.Strip)
        {
            const double inset = FamilySpace.Inset, gap = SunForms.StripGap;
            At(_riseAt, inset, (height - Ink) / 2);
            At(_setAt, width - inset - set, (height - Ink) / 2);
            Bar(inset + rise + gap, (height - SunLayout.Dot) / 2, Math.Max(1, width - (2 * inset) - rise - set - (2 * gap)), SunLayout.Dot, down: false);
            return;
        }

        var foot = Math.Clamp(height / 20, FamilySpace.S1, FamilySpace.Inset);
        At(_riseAt, (width - rise) / 2, foot);
        At(_setAt, (width - set) / 2, height - foot - Ink);
        var from = foot + Ink + FamilySpace.S2;
        Bar((width - SunLayout.Dot) / 2, from, SunLayout.Dot, Math.Max(1, height - (2 * from)), down: true);

        void Bar(double x, double y, double wide, double tall, bool down)
        {
            Canvas.SetLeft(_bar.Root, x);
            Canvas.SetTop(_bar.Root, y);
            _bar.Draw(wide, tall, stretch, share, up, 1, down, 0);
        }
    }

    /// <summary>[S-20778] The day's two times in the plot; <paramref name="daylight"/>: the bar's lit stretch. The height the daylight's wash has: over times it would run half behind.</summary>
    private double WriteTimes((double From, double To) daylight)
    {
        if (!_fitted.Both || Times() is not { } today)
        {
            _riseAt.Visibility = _setAt.Visibility = Visibility.Collapsed;
            return _box.Height;
        }

        var (width, height) = _box;
        _riseAt.Text = Said(today.Rise);
        _setAt.Text = Said(today.Set);
        var (rise, set) = (Sized(_riseAt), Sized(_setAt));
        const double inset = FamilySpace.Inset;
        switch (_fitted.Form)
        {
            case SunForm.Arc:
                // The corners over the path: it leaves the horizon at either edge.
                At(_riseAt, inset, inset);
                At(_setAt, width - inset - set, inset);
                break;
            case SunForm.ArcOver:
                // Under the path's feet.
                var side = SunForms.PlotInset(width);
                At(_riseAt, side, height - side - Ink);
                At(_setAt, width - side - set, height - side - Ink);
                break;
            case SunForm.Column:
                At(_riseAt, inset, Math.Max(inset, (daylight.From * height) - Ink - FamilySpace.S2));
                At(_setAt, inset, Math.Min(height - inset - Ink, (daylight.To * height) + FamilySpace.S2));
                break;
            default:
                // Under the bar's ends, in the middle of what its dot leaves there; in a tall card near its foot.
                var at = SunForms.TimesAt(daylight, width, rise, set, FamilySpace.S2, SunForms.PlotInset(width));
                var line = SunLayout.Natural(SunStyle.DayBar);
                var dot = (height + (SunLayout.Dot * SunForms.Marks(width, height, line.Width, line.Height))) / 2;
                var y = Math.Max((dot + height - Ink) / 2, height - inset - Ink);
                At(_riseAt, at.Rise, y);
                At(_setAt, at.Set, y);
                if (height > line.Height && (at.Rise + rise > daylight.From * width || at.Set < daylight.To * width))
                {
                    return y - FamilySpace.S1;
                }

                break;
        }

        return height;
    }

    /// <summary>A time as the form says it: whole, or its figures.</summary>
    private string Said(DateTimeOffset at)
    {
        var time = SunFace.Clock(Strings.Current, at, TimeZoneInfo.Local);
        return _fitted.Meridiem ? time : SunFace.Split(time).Value;
    }

    /// <summary>Draw <paramref name="text"/> at the form's size; its width there.</summary>
    private double Sized(TextBlock text)
    {
        var scale = _fitted.Time / SunForms.TimeStep.FontSize;
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        text.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
        return text.DesiredSize.Width * scale;
    }

    /// <summary>Stand a sized time with its capitals' top at <paramref name="y"/>.</summary>
    private void At(TextBlock text, double x, double y)
    {
        Canvas.SetLeft(text, x);
        Canvas.SetTop(text, y - (LineInk.Of(SunForms.TimeStep).Over * _fitted.Time / SunForms.TimeStep.FontSize));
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
