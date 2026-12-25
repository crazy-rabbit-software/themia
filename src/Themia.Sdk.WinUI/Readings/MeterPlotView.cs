using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-20951] A meter's graph drawn: the wash up to the peaks, the line of the means over it, the peak's mark where a legend names it. Always the accent, of two directions the second in the accent's other step, as opaque ([S-20954]).</summary>
public sealed partial class MeterPlotView : Panel
{
    private readonly Path _wash = new() { Fill = Family.Brush(ColourRole.Accent), Opacity = FamilyShape.Wash };
    private readonly Path _line = new() { Stroke = Family.Brush(ColourRole.Accent), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
    private readonly Ellipse _mark = new() { Fill = Family.Brush(ColourRole.Accent), Stretch = Stretch.Fill };
    private MeterPlot? _plot;
    private bool _marked;
    private Size _drawn;

    public MeterPlotView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Children.Add(_wash);
        Children.Add(_line);
        Children.Add(_mark);
    }

    /// <param name="second">Whether it is the second of two directions.</param>
    /// <param name="bare">Whether no card is under it (Transparent).</param>
    /// <param name="hanging">Whether it hangs from its top edge: the same graph the other way up.</param>
    public void Show(MeterPlot plot, bool marked, bool second = false, bool bare = false, bool hanging = false)
    {
        ArgumentNullException.ThrowIfNull(plot);
        var brush = Family.Brush(second ? ColourRole.AccentSecond : ColourRole.Accent);
        (_line.Stroke, _mark.Fill, _wash.Fill) = (brush, brush, brush);
        _wash.Opacity = MeterPlots.WashOf(bare);
        if (hanging != RenderTransform is ScaleTransform)
        {
            RenderTransformOrigin = new Point(0.5, 0.5);
            RenderTransform = hanging ? new ScaleTransform { ScaleY = -1 } : null;
        }

        if (!ReferenceEquals(plot, _plot) || marked != _marked)
        {
            (_plot, _marked, _drawn) = (plot, marked, default);
            InvalidateArrange();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var part in Children)
        {
            part.Measure(availableSize);
        }

        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_plot is { } plot && finalSize != _drawn)
        {
            _drawn = finalSize;
            var curve = MeterPlots.Curve(plot, finalSize.Width, finalSize.Height);
            _wash.Data = Geometry(curve.Wash, finalSize.Height);
            _line.Data = Geometry(curve.Line, null);
            _dot = _marked && curve.Peak is { } peak ? Round(peak, MeterPlots.Mark) : default;
        }

        var all = new Rect(0, 0, finalSize.Width, finalSize.Height);
        _wash.Arrange(all);
        _line.Arrange(all);
        _mark.Arrange(_dot);
        return finalSize;
    }

    private Rect _dot;

    private static Rect Round(ChartPoint at, double radius) => new(at.X - radius, at.Y - radius, 2 * radius, 2 * radius);

    /// <summary>The stretches as lines, or closed down to <paramref name="foot"/> as a filled area.</summary>
    private static PathGeometry Geometry(IReadOnlyList<IReadOnlyList<ChartPoint>> stretches, double? foot)
    {
        var geometry = new PathGeometry();
        foreach (var points in stretches)
        {
            var segment = new PolyLineSegment();
            foreach (var point in points)
            {
                segment.Points.Add(new Point(point.X, point.Y));
            }

            var start = segment.Points[0];
            if (foot is { } y)
            {
                segment.Points.Add(new Point(points[^1].X, y));
                start = new Point(points[0].X, y);
            }

            geometry.Figures.Add(new PathFigure { StartPoint = start, Segments = { segment }, IsClosed = foot is not null, IsFilled = foot is not null });
        }

        return geometry;
    }
}
