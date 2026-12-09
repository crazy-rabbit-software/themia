using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Bases.Gauge;

/// <summary>
/// [S-6302] [S-17861] The gauge base's arc: 240 degrees of the track's stroke (<see cref="GaugeLayout.Stroke"/>) from lower
/// left over the top to lower right, open 120 at its foot (<see cref="GaugeLayout.Start"/>, <see cref="GaugeLayout.Sweep"/>),
/// the track in the Track role and the reading's arc over it in its role from the arc's start by its share, round caps. As
/// wide as its box, <see cref="GaugeLayout.Height"/> of that tall. The track is drawn again only for a new size.
/// </summary>
public sealed partial class GaugeArc : Grid
{
    private readonly Path _track = Stroked(ColourRole.Track);
    private readonly Path _arc = Stroked(ColourRole.Accent);
    private double _share = double.NaN;
    private ColourRole? _role;

    public GaugeArc()
    {
        IsHitTestVisible = false;
        Children.Add(_track);
        Children.Add(_arc);
        Role(ColourRole.Accent);
        SizeChanged += (_, _) => Draw(resized: true);
    }

    /// <summary>[S-6330] The reading's share, drawn at once; the same share again draws nothing.</summary>
    public void Show(double share)
    {
        if (share.Equals(_share))
        {
            return;
        }

        _share = share;
        Draw(resized: false);
    }

    /// <summary>The arc's role, set again only when it changes.</summary>
    public void Role(ColourRole role)
    {
        if (role != _role)
        {
            _role = role;
            _arc.Stroke = Family.Brush(role);
        }
    }

    private void Draw(bool resized)
    {
        var r = Radius;
        if (r <= 0)
        {
            _track.Data = null;
            _arc.Data = null;
            return;
        }

        if (resized || _track.Data is null)
        {
            _track.Data = Arc(GaugeLayout.Start, GaugeLayout.Start + GaugeLayout.Sweep);
        }

        var end = GaugeLayout.Angle(_share);
        _arc.Data = double.IsFinite(_share) && end > GaugeLayout.Start ? Arc(GaugeLayout.Start, end) : null;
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

    private static Path Stroked(ColourRole role) => new()
    {
        Stroke = Family.Brush(role),
        StrokeThickness = GaugeLayout.Stroke,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
    };
}
