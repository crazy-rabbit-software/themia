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
/// the reading's arc over the track in its role from the arc's start by its share, round caps. As wide as its box,
/// <see cref="GaugeLayout.Height"/> of that tall.
/// <para>
/// [S-18661] The track is drawn in its segments (<see cref="GaugeSegments.Track"/>): a neutral one in the Track role, a
/// coloured one in its role at <see cref="GaugeLayout.SegmentTone"/>, a gap of whole device pixels between two
/// (<see cref="Pixels"/>), flat there, round at the arc's own ends. It is drawn again only for a new size, new segments or
/// a new scale.
/// </para>
/// </summary>
public sealed partial class GaugeArc : Grid
{
    private readonly List<Path> _track = [];
    private readonly Path _arc = Stroked(ColourRole.Accent, roundStart: true, roundEnd: true);
    private IReadOnlyList<GaugeSegment> _segments = [];
    private double _share = double.NaN;
    private double _pixels = 1;
    private ColourRole? _role;

    public GaugeArc()
    {
        IsHitTestVisible = false;
        Children.Add(_arc);
        Role(ColourRole.Accent);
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

    /// <summary>[S-6330] [S-18660] The reading's share and the track's segments, drawn at once; the same again draws nothing.</summary>
    public void Show(double share, IReadOnlyList<GaugeSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        var track = !segments.SequenceEqual(_segments);
        if (!track && share.Equals(_share))
        {
            return;
        }

        _share = share;
        if (track)
        {
            _segments = [.. segments];
        }

        Draw(track);
    }

    /// <summary>The value arc's role, set again only when it changes.</summary>
    public void Role(ColourRole role)
    {
        if (role != _role)
        {
            _role = role;
            _arc.Stroke = Family.Brush(role);
        }
    }

    private void Draw(bool track)
    {
        var r = Radius;
        if (r <= 0)
        {
            ClearTrack();
            _arc.Data = null;
            return;
        }

        if (track || _track.Count == 0)
        {
            ClearTrack();
            var gap = _segments.Count > 0 ? GaugeSegments.GapDegrees(r, _pixels) : 0;
            foreach (var span in GaugeSegments.Track(_segments, gap))
            {
                var path = Stroked(span.Role ?? ColourRole.Track, span.RoundStart, span.RoundEnd);
                path.Opacity = span.Role is null ? 1 : GaugeLayout.SegmentTone;
                path.Data = Arc(span.From, span.To);
                _track.Add(path);
                Children.Insert(_track.Count - 1, path);
            }
        }

        var end = GaugeLayout.Angle(_share);
        _arc.Data = double.IsFinite(_share) && end > GaugeLayout.Start ? Arc(GaugeLayout.Start, end) : null;
    }

    private void ClearTrack()
    {
        foreach (var path in _track)
        {
            Children.Remove(path);
        }

        _track.Clear();
    }

    /// <summary>The ring's radius at the stroke's middle: as wide as the box.</summary>
    private double Radius => (ActualWidth - GaugeLayout.Stroke) / 2;

    /// <summary>The arc from <paramref name="from"/> to <paramref name="to"/> degrees, clockwise.</summary>
    private PathGeometry Arc(double from, double to)
    {
        var r = Radius;
        var (cx, cy) = (ActualWidth / 2, (GaugeLayout.Stroke / 2) + r);
        Point At(double degrees) => new(cx + (r * Math.Cos(degrees * Math.PI / 180)), cy + (r * Math.Sin(degrees * Math.PI / 180)));

        // A full sweep's two ends would meet: never drawn quite to it.
        var sweep = Math.Min(to - from, 359.99);
        var figure = new PathFigure { StartPoint = At(from), IsClosed = false, IsFilled = false };
        figure.Segments.Add(new ArcSegment { Point = At(from + sweep), Size = new Size(r, r), SweepDirection = SweepDirection.Clockwise, IsLargeArc = sweep > 180 });
        return new PathGeometry { Figures = { figure } };
    }

    private static Path Stroked(ColourRole role, bool roundStart, bool roundEnd) => new()
    {
        Stroke = Family.Brush(role),
        StrokeThickness = GaugeLayout.Stroke,
        StrokeStartLineCap = roundStart ? PenLineCap.Round : PenLineCap.Flat,
        StrokeEndLineCap = roundEnd ? PenLineCap.Round : PenLineCap.Flat,
    };
}
