using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22631] A history that is over (<see cref="MeterTrends"/>) drawn in the field the bars of a meter have, and [S-24230] what its kind writes beside it.</summary>
internal sealed partial class MeterTrendView : Panel
{
    private readonly Path _wash = new();
    private readonly Path _line = new() { StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round };
    private readonly Path _rise = new() { Fill = Family.Brush(ColourRole.Gain) };
    private readonly Path _fall = new() { Fill = Family.Brush(ColourRole.Critical) };
    private readonly Path _levels = new() { Fill = Family.Brush(ColourRole.Track) };
    private readonly List<TextBlock> _written = [];
    private readonly TextRuler _ruler = new();
    private MeterTrend? _trend;
    private bool _bare, _dim, _alone;
    private MeterField _field;
    private Size _asked, _drawn;
    private double _scale;

    public MeterTrendView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        foreach (var part in new[] { _levels, _wash, _line, _rise, _fall })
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
    /// <param name="alone">Whether the card has no title bar, so nothing else says the newest value.</param>
    public void Show(MeterTrend? trend, bool bare, bool dim, MeterField field, bool alone)
    {
        if (!ReferenceEquals(trend, _trend) || (bare, dim, field, alone) != (_bare, _dim, _field, _alone))
        {
            (_trend, _bare, _dim, _field, _alone, _drawn) = (trend, bare, dim, field, alone, default);
            InvalidateMeasure();
            InvalidateArrange();
        }
    }

    /// <summary>[S-24230] The graph's own box, from the field's top-left corner: the field less what is written beside and under it.</summary>
    public Size Plot => new(_frame?.Width ?? 0, _frame?.Height ?? 0);

    protected override Size MeasureOverride(Size availableSize)
    {
        // Laid here: a text is measured before it is arranged.
        _asked = availableSize;
        Lay(availableSize.Width - (2 * _field.Side), availableSize.Height - _field.Top - _field.Bottom);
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

            // [S-24202] The box given is on whole pixels, the one asked about a part of one beside it.
            Draw((_frame?.Width ?? 0) + finalSize.Width - _asked.Width, (_frame?.Height ?? 0) + finalSize.Height - _asked.Height);
        }

        foreach (var part in Children)
        {
            if (part is Path)
            {
                part.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            }
        }

        if (_frame is { } frame)
        {
            var right = finalSize.Width - _field.Side;
            for (var i = 0; i < _written.Count; i++)
            {
                var (text, wide) = (_written[i], Math.Ceiling(_written[i].DesiredSize.Width));
                text.Arrange(i < frame.Prices.Count
                    ? new Rect(right - wide, _field.Top + frame.Prices[i].Top, wide, FamilyType.CaptionLine)
                    : new Rect(_field.Side + frame.Times[i - frame.Prices.Count].Left, _field.Top + frame.Height + FamilySpace.S1, wide, FamilyType.CaptionLine));
            }
        }

        return finalSize;
    }

    private TrendFrame? _frame;

    /// <summary>[S-24230] What stands where in a field so large, and its texts; without an axis the graph alone.</summary>
    private void Lay(double width, double height)
    {
        _frame = _trend is { } trend && width >= 1 && height >= 1 && double.IsFinite(width) && double.IsFinite(height)
            ? TrendAxes.Of(trend, width, height, text => _ruler.Wide(text, FamilyType.Caption), _alone)
            : null;
        (string Text, ColourRole Role)[] said =
        [
            .. (_frame?.Prices ?? []).Select(p => (p.Text, p.Last ? _trend!.Role is ColourRole.Gain or ColourRole.Critical ? _trend.Role : ColourRole.TextPrimary : ColourRole.TextSecondary)),
            .. (_frame?.Times ?? []).Select(t => (t.Text, ColourRole.TextSecondary)),
        ];
        while (_written.Count > said.Length)
        {
            Children.Remove(_written[^1]);
            _written.RemoveAt(_written.Count - 1);
        }

        for (var i = 0; i < said.Length; i++)
        {
            if (i == _written.Count)
            {
                var text = Family.Text(FamilyType.Caption);
                Family.Figures(text);
                _written.Add(text);
                Children.Add(text);
            }

            Family.Step(_written[i], FamilyType.Caption);
            (_written[i].Text, _written[i].Foreground, _written[i].Opacity) = (said[i].Text, Family.Brush(said[i].Role), _dim ? 0.45 : 1);
        }
    }

    private void Draw(double width, double height)
    {
        _scale = XamlRoot?.RasterizationScale ?? 1;
        (_wash.Data, _line.Data, _rise.Data, _fall.Data, _levels.Data, _line.Clip) = (null, null, null, null, null, null);
        if (_trend is not { } trend || width < 1 || height < 1)
        {
            return;
        }

        if (_frame is { Prices.Count: > 0 } frame)
        {
            var levels = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (var price in frame.Prices.Where(p => !p.Last))
            {
                levels.Children.Add(Box(0, price.Line, width, FamilyShape.Hairline));
            }

            _levels.Data = levels;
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

                // [S-24202] Both ends and the foot on whole pixels, the line cut at the field's sides, never what is written beside it.
                var on = CardPixels.Edges(new(_field.Side, _field.Top, width, height), _scale);
                var field = new TraceField(width, height, on.Width / width, on.Height / height);
                _line.Clip = new RectangleGeometry { Rect = new Rect(on.X, on.Y, on.Width, on.Height) };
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
