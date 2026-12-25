using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22606] The gauge's band as <see cref="MeterArches"/> lays it: its track in its regions, and over it what is filled.</summary>
internal sealed partial class MeterArchView : Canvas
{
    private MeterArch? _shown;

    public MeterArchView()
    {
        IsHitTestVisible = false;
        FlowDirection = Microsoft.UI.Xaml.FlowDirection.LeftToRight;
    }

    public void Show(MeterArch arch)
    {
        if (_shown is { } last && last with { Regions = arch.Regions } == arch && last.Regions.SequenceEqual(arch.Regions))
        {
            return;
        }

        _shown = arch;
        Children.Clear();
        foreach (var stretch in MeterArches.Track(arch, FamilyShape.Stroke))
        {
            Children.Add(Drawn(arch, stretch, stretch.Role ?? ColourRole.Track, stretch.Role is null ? 1 : GaugeLayout.SegmentTone));
        }

        foreach (var stretch in MeterArches.Value(arch, FamilyShape.Stroke))
        {
            Children.Add(Drawn(arch, stretch, stretch.Role ?? ColourRole.Accent, 1));
        }
    }

    private static Microsoft.UI.Xaml.FrameworkElement Drawn(MeterArch arch, MeterStretch stretch, ColourRole role, double strength)
    {
        if (arch.Straight)
        {
            var (from, to) = (Math.Round(stretch.From * arch.Box.Width), Math.Round(stretch.To * arch.Box.Width));
            var (start, end) = (stretch.RoundStart ? arch.Radius : 0, stretch.RoundEnd ? arch.Radius : 0);
            var piece = new Border { Width = Math.Max(1, to - from), Height = arch.Box.Height, Background = Family.Brush(role), CornerRadius = new Microsoft.UI.Xaml.CornerRadius(start, end, end, start), Opacity = strength };
            SetLeft(piece, from);
            return piece;
        }

        var points = MeterArches.Line(arch, stretch.From, stretch.To);
        var line = new PolyLineSegment();
        foreach (var point in points.Skip(1))
        {
            line.Points.Add(new Point(point.X, point.Y));
        }

        return new Path
        {
            Data = new PathGeometry { Figures = { new PathFigure { StartPoint = new Point(points[0].X, points[0].Y), IsFilled = false, Segments = { line } } } },
            Stroke = Family.Brush(role),
            StrokeThickness = arch.Stroke,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = stretch.RoundStart ? PenLineCap.Round : PenLineCap.Flat,
            StrokeEndLineCap = stretch.RoundEnd ? PenLineCap.Round : PenLineCap.Flat,
            Opacity = strength,
        };
    }
}
