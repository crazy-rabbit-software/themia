using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22631] A history that is over (<see cref="MeterTrends"/>) drawn in the field the bars of a meter have.</summary>
internal sealed partial class MeterTrendView : Panel
{
    private readonly Path _wash = new();
    private readonly Path _line = new() { StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
    private readonly Path _rise = new() { Fill = Family.Brush(ColourRole.Gain) };
    private readonly Path _fall = new() { Fill = Family.Brush(ColourRole.Critical) };
    private MeterTrend? _trend;
    private bool _bare, _dim;
    private MeterField _field;
    private Size _drawn;
    private double _scale;

    public MeterTrendView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        foreach (var part in new[] { _wash, _line, _rise, _fall })
        {
            Children.Add(part);
        }

        GlideLayer.Follow(this, () =>
        {
            _drawn = default;
            InvalidateArrange();
        });
    }

    /// <param name="bare">Whether no card is under it (Transparent).</param>
    /// <param name="dim">Whether it is an old answer.</param>
    /// <param name="field">Where it stands on the card.</param>
    public void Show(MeterTrend? trend, bool bare, bool dim, MeterField field)
    {
        if (!ReferenceEquals(trend, _trend) || (bare, dim, field) != (_bare, _dim, _field))
        {
            (_trend, _bare, _dim, _field, _drawn) = (trend, bare, dim, field, default);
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
        if (finalSize != _drawn || _scale != (XamlRoot?.RasterizationScale ?? 1))
        {
            _drawn = finalSize;
            Draw(finalSize.Width - (2 * _field.Side), finalSize.Height - _field.Top - _field.Bottom);
        }

        foreach (var part in Children)
        {
            part.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
        }

        return finalSize;
    }

    private void Draw(double width, double height)
    {
        _scale = XamlRoot?.RasterizationScale ?? 1;
        (_wash.Data, _line.Data, _rise.Data, _fall.Data, Clip) = (null, null, null, null, null);
        if (_trend is not { } trend || width < 1 || height < 1)
        {
            return;
        }

        var strength = _dim ? 0.45 : MeterBars.Strength(MeterTone.First, _bare);
        (_rise.Opacity, _fall.Opacity) = (strength, strength);
        var brush = Family.Brush(trend.Role is ColourRole.Gain or ColourRole.Critical ? trend.Role : ColourRole.Accent);
        switch (trend.Look)
        {
            case TrendLook.Area or TrendLook.Line:
                var points = SmoothLine.Through(MeterTrends.Line(trend.Values, width, height, trend.Ahead), FamilyMotion.SmoothGraphs);
                (_line.Stroke, _line.Opacity) = (brush, _dim ? strength : 1);
                (_wash.Fill, _wash.Opacity) = (brush, MeterPlots.WashOf(_bare) * (_dim ? strength : 1));

                // [S-24202] Both ends and the foot on whole pixels, the line cut at the field's sides.
                var on = CardPixels.Edges(new(_field.Side, _field.Top, width, height), _scale);
                var field = new TraceField(width, height, on.Width / width, on.Height / height);
                Clip = new RectangleGeometry { Rect = new Rect(on.X, on.Y, on.Width, on.Height) };
                _line.Data = Outline(field.Reaching(points), null);
                _wash.Data = trend.Look == TrendLook.Area ? Outline([.. points.Select(field.At)], on.Height) : null;
                break;
            case TrendLook.Candles when trend.Periods.Count > 0:
                var (up, down) = (new GeometryGroup { FillRule = FillRule.Nonzero }, new GeometryGroup { FillRule = FillRule.Nonzero });
                foreach (var candle in MeterTrends.Candles(trend.Periods, width, height, trend.Ahead))
                {
                    var into = (candle.Rises ? up : down).Children;
                    into.Add(Box(candle.BodyLeft, candle.BodyTop, candle.BodyWidth, candle.BodyHeight));
                    into.Add(Box(candle.WickX - (FamilyShape.Hairline / 2), candle.WickTop, FamilyShape.Hairline, Math.Max(0, candle.WickBottom - candle.WickTop)));
                }

                (_rise.Data, _fall.Data) = (up, down);
                break;
            default:
                var bars = new GeometryGroup { FillRule = FillRule.Nonzero };
                foreach (var bar in MeterTrends.Bars(trend.Values, width, height, trend.Ahead))
                {
                    bars.Children.Add(Box(bar.X, bar.Top, bar.Width, bar.Bottom - bar.Top));
                }

                (_wash.Fill, _wash.Opacity, _wash.Data) = (brush, strength, bars);
                break;
        }
    }

    private RectangleGeometry Box(double x, double y, double width, double height)
    {
        var on = CardPixels.Edges(new(x + _field.Side, y + _field.Top, width, height), _scale);
        return new() { Rect = new Rect(on.X, on.Y, on.Width, on.Height) };
    }

    /// <summary>The line, or closed down to <paramref name="foot"/> the area under it.</summary>
    private PathGeometry Outline(IReadOnlyList<ChartPoint> points, double? foot)
    {
        Point At(double x, double y) => new(x + _field.Side, y + _field.Top);
        var segment = new PolyLineSegment();
        foreach (var point in points.Skip(foot is null ? 1 : 0))
        {
            segment.Points.Add(At(point.X, point.Y));
        }

        if (foot is { } end)
        {
            segment.Points.Add(At(points[^1].X, end));
        }

        var figure = new PathFigure { StartPoint = At(points[0].X, foot ?? points[0].Y), Segments = { segment }, IsClosed = foot is not null, IsFilled = foot is not null };
        return new PathGeometry { Figures = { figure } };
    }
}
