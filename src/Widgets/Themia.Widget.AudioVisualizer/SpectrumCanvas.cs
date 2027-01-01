using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using Point = Windows.Foundation.Point;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21334] [S-21335] The audio visualizer's graph in one style: its shapes placed once per layout, and a frame that only writes
/// numbers into them (an offset per bar, the curve's and the spokes' points). No layout pass and no allocation
/// a frame, which is what lets it run at the capture rate on the UI thread for nothing. The accent, solid, nothing else.
/// </summary>
internal sealed partial class SpectrumCanvas : Canvas
{
    /// <summary>The least a mark is drawn high: silence is a line, never nothing.</summary>
    private const double Least = FamilyShape.Stroke;

    private readonly AudioVisualizerStyle _style;
    private readonly float[] _levels = new float[Spectrum.Bands];
    private double _width;
    private double _height;
    private int _marks;

    // Bars: each as high as the graph with round ends, moved down past the graph's foot, which cuts it: its top stays round at every level.
    private readonly List<(Rectangle Bar, TranslateTransform Drop)> _bars = [];
    private readonly RectangleGeometry _foot = new();

    // The wave: one closed shape, its upper edge there and its lower one, the same mirrored, back.
    private readonly PathFigure _shape = new() { IsClosed = true, IsFilled = true };
    private readonly LineSegment _turn = new();
    private readonly List<BezierSegment> _over = [];
    private readonly List<BezierSegment> _under = [];
    private readonly double[] _heights = new double[Spectrum.Bands];
    private readonly (double X, double Y)[] _controls = new (double X, double Y)[3 * (Spectrum.Bands - 1)];

    // The ring: a figure of one line a spoke.
    private readonly PathGeometry _spokes = new();
    private readonly List<LineSegment> _ends = [];
    private Path? _drawn;
    private double _stroke;

    public SpectrumCanvas(AudioVisualizerStyle style)
    {
        _style = style;

        // [S-1113] A spectrum is an axis (low to high), not text: left to right in every language.
        FlowDirection = Microsoft.UI.Xaml.FlowDirection.LeftToRight;

        // [S-6754] A plot of the kind's own: the render walk judges it as a graph's.
        PlotMark.Mark(this);
        switch (style)
        {
            case AudioVisualizerStyle.Wave:
                Children.Add(new Path { Fill = Family.Brush(ColourRole.Accent), Data = new PathGeometry { Figures = { _shape } } });
                break;

            case AudioVisualizerStyle.Ring:
                Children.Add(_drawn = new Path { Stroke = Family.Brush(ColourRole.Accent), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = _spokes });
                break;

            case AudioVisualizerStyle.Bars:
                Clip = _foot;
                break;
        }
    }

    /// <summary>Place the shapes for <paramref name="face"/>'s graph and draw <paramref name="bands"/> in them (empty: silence).</summary>
    public void Lay(VisualizerFace face, ReadOnlySpan<float> bands)
    {
        (_width, _height, _marks) = (face.Graph.Width, face.Graph.Height, face.Marks);
        Width = _width;
        Height = _height;
        switch (_style)
        {
            case AudioVisualizerStyle.Wave:
                LayWave();
                break;
            case AudioVisualizerStyle.Bars:
                LayBars(face.Gap);
                break;
            case AudioVisualizerStyle.Ring:
                LayRing(face.Stroke);
                break;
        }

        Draw(bands);
    }

    /// <summary>One frame of the analyser's bands; missing ones are silence.</summary>
    public void Draw(ReadOnlySpan<float> bands)
    {
        if (_marks <= 0 || _width <= 0 || _height <= 0)
        {
            return;
        }

        // The ring shows every mark twice, once a side.
        var levels = _levels.AsSpan(0, _style == AudioVisualizerStyle.Ring ? _marks / 2 : _marks);
        VisualizerBands.Group(bands, levels);
        switch (_style)
        {
            case AudioVisualizerStyle.Wave:
                DrawWave(levels);
                break;
            case AudioVisualizerStyle.Bars:
                DrawBars(levels);
                break;
            case AudioVisualizerStyle.Ring:
                DrawRing(levels);
                break;
        }
    }

    private void LayBars(double gap)
    {
        while (_bars.Count < _marks)
        {
            var drop = new TranslateTransform();
            var bar = new Rectangle { Fill = Family.Brush(ColourRole.Accent), RenderTransform = drop };
            Children.Add(bar);
            _bars.Add((bar, drop));
        }

        while (_bars.Count > _marks)
        {
            Children.Remove(_bars[^1].Bar);
            _bars.RemoveAt(_bars.Count - 1);
        }

        _foot.Rect = new Windows.Foundation.Rect(0, 0, _width, _height);
        var thickness = Math.Max(0, (_width - (gap * (_marks - 1))) / _marks);
        var round = Math.Min(FamilyShape.Stroke, thickness / 2);
        for (var i = 0; i < _bars.Count; i++)
        {
            var bar = _bars[i].Bar;
            bar.Width = thickness;
            bar.Height = _height + round;
            bar.RadiusX = bar.RadiusY = round;
            SetLeft(bar, i * (thickness + gap));
        }
    }

    private void DrawBars(ReadOnlySpan<float> levels)
    {
        for (var i = 0; i < _bars.Count; i++)
        {
            _bars[i].Drop.Y = _height - Math.Max(Math.Min(Least, _height), levels[i] * _height);
        }
    }

    private void LayWave()
    {
        var segments = _marks - 1;
        while (_over.Count < segments)
        {
            _over.Add(new BezierSegment());
            _under.Add(new BezierSegment());
        }

        _shape.Segments.Clear();
        for (var i = 0; i < segments; i++)
        {
            _shape.Segments.Add(_over[i]);
        }

        _shape.Segments.Add(_turn);
        for (var i = segments - 1; i >= 0; i--)
        {
            _shape.Segments.Add(_under[i]);
        }
    }

    private void DrawWave(ReadOnlySpan<float> levels)
    {
        // Heights over the middle; the lower edge is the same under it.
        var (half, least) = (_height / 2, Math.Min(Least, _height) / 2);
        for (var i = 0; i < _marks; i++)
        {
            _heights[i] = least + ((half - least) * levels[i]);
        }

        VisualizerBands.Wave(_heights.AsSpan(0, _marks), _width, half, _controls);
        _shape.StartPoint = new Point(0, half - _heights[0]);
        for (var i = 0; i < _marks - 1; i++)
        {
            var (one, two, end) = (_controls[3 * i], _controls[(3 * i) + 1], _controls[(3 * i) + 2]);
            var (over, under) = (_over[i], _under[i]);
            (over.Point1, over.Point2, over.Point3) = (new(one.X, half - one.Y), new(two.X, half - two.Y), new(end.X, half - end.Y));
            var back = i == 0 ? new Point(0, half + _heights[0]) : new Point(_controls[(3 * i) - 1].X, half + _controls[(3 * i) - 1].Y);
            (under.Point1, under.Point2, under.Point3) = (new(two.X, half + two.Y), new(one.X, half + one.Y), back);
        }

        _turn.Point = new Point(_width, half + _heights[_marks - 1]);
    }

    private void LayRing(double stroke)
    {
        _drawn!.StrokeThickness = _stroke = stroke;
        while (_ends.Count < _marks)
        {
            var end = new LineSegment();
            _ends.Add(end);
            _spokes.Figures.Add(new PathFigure { IsClosed = false, IsFilled = false, Segments = { end } });
        }

        while (_ends.Count > _marks)
        {
            _ends.RemoveAt(_ends.Count - 1);
            _spokes.Figures.RemoveAt(_spokes.Figures.Count - 1);
        }
    }

    private void DrawRing(ReadOnlySpan<float> levels)
    {
        var centre = _width / 2;
        var outer = Math.Max(0, centre - (_stroke / 2));
        var inner = outer / 2;
        for (var i = 0; i < _marks; i++)
        {
            var (angle, mark) = VisualizerBands.Spoke(i, _marks);
            var (sin, cos) = Math.SinCos(angle);

            // A silent spoke is its round ends alone: a dot on the circle.
            var reach = Math.Max(inner + FamilyShape.Hairline, inner + ((outer - inner) * levels[mark]));
            _spokes.Figures[i].StartPoint = new Point(centre + (inner * sin), centre - (inner * cos));
            _ends[i].Point = new Point(centre + (reach * sin), centre - (reach * cos));
        }
    }
}
