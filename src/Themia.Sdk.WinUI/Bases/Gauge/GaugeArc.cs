using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Bases.Gauge;

/// <summary>
/// [S-6302] [S-17861] The gauge base's arc: 240 degrees of the track's stroke (<see cref="GaugeLayout.Stroke"/>) from lower
/// left over the top to lower right, open 120 at its foot (<see cref="GaugeLayout.Start"/>, <see cref="GaugeLayout.Sweep"/>),
/// the reading's arc over the track from the arc's start by its share, round at its two ends. As wide as its box,
/// and from its top to the arc's two ends' feet tall: three quarters of its width, the stroke's halves inside.
/// <para>
/// [S-18661] The track is drawn in its segments (<see cref="GaugeSegments.Track"/>): a neutral one in the Track role, a
/// coloured one in its role at <see cref="GaugeLayout.SegmentTone"/>, a gap of whole device pixels between two
/// (<see cref="Pixels"/>), flat there, round at the arc's own ends. It is drawn again only for a new size, new segments or
/// a new scale. It is a canvas: a panel that lays its paths out would cut a stroke's edge that passes its box by a rounding.
/// </para>
/// <para>
/// [S-18663] The value is drawn in the same segments over the track (<see cref="GaugeSegments.Value"/>, WR-43): each
/// stretch in its own segment's colour, the gaps kept, so the segments show under the value too.
/// </para>
/// </summary>
public sealed partial class GaugeArc : Canvas
{
    /// <summary>[S-17860] How the gauge's sweep is drawn.</summary>
    internal enum Line
    {
        /// <summary>The arc.</summary>
        Arc,

        /// <summary>Drawn out as a bar, from its start to its end across.</summary>
        Across,

        /// <summary>Drawn out as a bar, from its foot up.</summary>
        Up,
    }

    private readonly List<Path> _track = [];
    private readonly List<Path> _value = [];
    private IReadOnlyList<GaugeSegment> _segments = [];
    private double _share = double.NaN;
    private double _pixels = 1;
    private double _stroke = GaugeLayout.Stroke;
    private ColourRole? _role;
    private Line _as;

    public GaugeArc()
    {
        IsHitTestVisible = false;
        SizeChanged += (_, _) => Draw(track: true);
    }

    /// <summary>
    /// [S-18661] Device pixels a DIP of the face as it is drawn (its block's scale times the display's): the gaps between
    /// segments are whole ones of them.
    /// </summary>
    public double Pixels
    {
        get => _pixels;
        set
        {
            if (double.IsFinite(value) && value > 0 && !value.Equals(_pixels))
            {
                _pixels = value;
                if (_segments.Count > 0)
                {
                    Draw(track: true);
                }
            }
        }
    }

    /// <summary>[S-17861] The stroke in the scale the arc is drawn at: the track's 4 in the gauge's natural proportions.</summary>
    internal double Stroke
    {
        get => _stroke;
        set
        {
            if (Math.Abs(value - _stroke) > 0.001)
            {
                _stroke = value;
                Draw(track: true);
            }
        }
    }

    /// <summary>[S-17860] The arc, or the same track, segments and value drawn out as a bar the length of its box.</summary>
    internal Line As
    {
        get => _as;
        set
        {
            if (value != _as)
            {
                _as = value;
                Draw(track: true);
            }
        }
    }

    /// <summary>
    /// [S-6330] [S-18660] [S-18663] The reading's share, the track's segments and the role the fill states for the whole
    /// value (none: each stretch its segment's colour), drawn at once; the same again draws nothing.
    /// </summary>
    public void Show(double share, IReadOnlyList<GaugeSegment> segments, ColourRole? stated)
    {
        ArgumentNullException.ThrowIfNull(segments);
        var track = !segments.SequenceEqual(_segments);
        if (!track && share.Equals(_share) && stated == _role)
        {
            return;
        }

        _share = share;
        _role = stated;
        if (track)
        {
            _segments = [.. segments];
        }

        Draw(track);
    }

    private void Draw(bool track)
    {
        var r = Radius;
        if (r <= 0)
        {
            ClearTrack();
            ClearValue();
            return;
        }

        var gap = _segments.Count > 0 ? GaugeSegments.GapDegrees(r, _pixels) : 0;
        if (track || _track.Count == 0)
        {
            ClearTrack();
            foreach (var span in GaugeSegments.Track(_segments, gap))
            {
                var path = Stroked(span.Role ?? ColourRole.Track, span.RoundStart, span.RoundEnd);
                path.Opacity = span.Role is null ? 1 : GaugeLayout.SegmentTone;
                path.Data = Arc(span.From, span.To);
                _track.Add(path);
                Children.Insert(_track.Count - 1, path);
            }
        }

        // [S-18663] The value over the track, in the track's own stretches: each its segment's colour, the gaps kept.
        ClearValue();
        foreach (var span in GaugeSegments.Value(_segments, _share, gap, _role))
        {
            var path = Stroked(span.Role ?? ColourRole.Accent, span.RoundStart, span.RoundEnd);
            path.Data = Arc(span.From, span.To);
            _value.Add(path);
            Children.Add(path);
        }
    }

    private void ClearValue()
    {
        foreach (var path in _value)
        {
            Children.Remove(path);
        }

        _value.Clear();
    }

    private void ClearTrack()
    {
        foreach (var path in _track)
        {
            Children.Remove(path);
        }

        _track.Clear();
    }

    /// <summary>The ring's radius at the stroke's middle, as wide as the box; a bar's is the one its length is the sweep of.</summary>
    private double Radius => _as == Line.Arc ? (ActualWidth - Stroke) / 2
        : Math.Max(0, (_as == Line.Across ? ActualWidth : ActualHeight) - Stroke) / (GaugeLayout.Sweep * Math.PI / 180);

    /// <summary>The arc from <paramref name="from"/> to <paramref name="to"/> degrees, clockwise.</summary>
    private PathGeometry Arc(double from, double to)
    {
        var r = Radius;
        if (_as != Line.Arc)
        {
            Point On(double degrees)
            {
                var along = (Stroke / 2) + (r * (degrees - GaugeLayout.Start) * Math.PI / 180);
                return _as == Line.Across ? new(along, ActualHeight / 2) : new(ActualWidth / 2, ActualHeight - along);
            }

            return new PathGeometry { Figures = { new PathFigure { StartPoint = On(from), IsFilled = false, Segments = { new LineSegment { Point = On(to) } } } } };
        }

        var (cx, cy) = (ActualWidth / 2, (Stroke / 2) + r);
        Point At(double degrees) => new(cx + (r * Math.Cos(degrees * Math.PI / 180)), cy + (r * Math.Sin(degrees * Math.PI / 180)));

        // A full sweep's two ends would meet: never drawn quite to it.
        var sweep = Math.Min(to - from, 359.99);
        var figure = new PathFigure { StartPoint = At(from), IsClosed = false, IsFilled = false };
        figure.Segments.Add(new ArcSegment { Point = At(from + sweep), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise, IsLargeArc = sweep > 180 });
        return new PathGeometry { Figures = { figure } };
    }

    private Path Stroked(ColourRole role, bool roundStart, bool roundEnd) => new()
    {
        Stroke = Family.Brush(role),
        StrokeThickness = Stroke,
        StrokeStartLineCap = roundStart ? PenLineCap.Round : PenLineCap.Flat,
        StrokeEndLineCap = roundEnd ? PenLineCap.Round : PenLineCap.Flat,
    };
}
