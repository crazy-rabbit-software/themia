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
/// numbers into them (a scale and an offset per bar, the curve's and the spokes' points). No layout pass and no allocation
/// a frame, which is what lets it run at the capture rate on the UI thread for nothing. The accent and its wash, nothing else.
/// </summary>
internal sealed partial class SpectrumCanvas : Canvas
{
    private const double Stroke = FamilyShape.Stroke;

    private readonly AudioVisualizerStyle _style;
    private readonly Brush _accent = Family.Brush(ColourRole.Accent);
    private readonly float[] _levels = new float[Spectrum.Bands];
    private double _width;
    private double _height;
    private int _marks;

    // Bars: a wash and the line at its level, one of each a bar.
    private readonly List<(Rectangle Wash, ScaleTransform Scale, Rectangle Line, TranslateTransform Rise)> _bars = [];

    // The wave: the washed area and the line over it, on the same control points.
    private readonly PathFigure _areaFigure = new() { IsClosed = true, IsFilled = true };
    private readonly PathFigure _lineFigure = new() { IsClosed = false, IsFilled = false };
    private readonly LineSegment _rise = new();
    private readonly LineSegment _fall = new();
    private readonly List<BezierSegment> _areaCurve = [];
    private readonly List<BezierSegment> _lineCurve = [];
    private readonly double[] _heights = new double[Spectrum.Bands];
    private readonly (double X, double Y)[] _controls = new (double X, double Y)[3 * (Spectrum.Bands - 1)];

    // The ring: a figure of one line a spoke.
    private readonly PathGeometry _spokes = new();
    private readonly List<LineSegment> _ends = [];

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
                Children.Add(new Path { Fill = _accent, Opacity = FamilyShape.Wash, Data = new PathGeometry { Figures = { _areaFigure } } });
                Children.Add(Line(new PathGeometry { Figures = { _lineFigure } }));
                break;

            case AudioVisualizerStyle.Ring:
                Children.Add(Line(_spokes));
                break;
        }
    }

    private Path Line(Geometry data) => new()
    {
        Stroke = _accent,
        StrokeThickness = Stroke,
        StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        Data = data,
    };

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
                LayRing();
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
            var scale = new ScaleTransform();
            var rise = new TranslateTransform();
            var wash = new Rectangle { Fill = _accent, Opacity = FamilyShape.Wash, RenderTransform = scale, RenderTransformOrigin = new Point(0, 1) };
            var line = new Rectangle { Fill = _accent, Height = Stroke, RenderTransform = rise };
            Children.Add(wash);
            Children.Add(line);
            _bars.Add((wash, scale, line, rise));
        }

        while (_bars.Count > _marks)
        {
            var (wash, _, line, _) = _bars[^1];
            Children.Remove(wash);
            Children.Remove(line);
            _bars.RemoveAt(_bars.Count - 1);
        }

        var thickness = Math.Max(0, (_width - (gap * (_marks - 1))) / _marks);
        for (var i = 0; i < _bars.Count; i++)
        {
            var (wash, _, line, _) = _bars[i];
            wash.Width = line.Width = thickness;
            wash.Height = _height;
            SetLeft(wash, i * (thickness + gap));
            SetLeft(line, i * (thickness + gap));
        }
    }

    private void DrawBars(ReadOnlySpan<float> levels)
    {
        for (var i = 0; i < _bars.Count; i++)
        {
            var tall = Math.Max(Stroke, levels[i] * _height);
            _bars[i].Scale.ScaleY = tall / _height;
            _bars[i].Rise.Y = _height - tall;
        }
    }

    private void LayWave()
    {
        var segments = _marks - 1;
        while (_areaCurve.Count < segments)
        {
            _areaCurve.Add(new BezierSegment());
            _lineCurve.Add(new BezierSegment());
        }

        _areaFigure.Segments.Clear();
        _lineFigure.Segments.Clear();
        _areaFigure.Segments.Add(_rise);
        for (var i = 0; i < segments; i++)
        {
            _areaFigure.Segments.Add(_areaCurve[i]);
            _lineFigure.Segments.Add(_lineCurve[i]);
        }

        _areaFigure.Segments.Add(_fall);
    }

    private void DrawWave(ReadOnlySpan<float> levels)
    {
        // The line's own half is kept inside the box, so no peak is cut flat and silence is a whole line.
        var room = Math.Max(0, _height - Stroke);
        for (var i = 0; i < _marks; i++)
        {
            _heights[i] = (Stroke / 2) + (room * levels[i]);
        }

        VisualizerBands.Wave(_heights.AsSpan(0, _marks), _width, _height - (Stroke / 2), _controls);
        var start = At(0, _heights[0]);
        _areaFigure.StartPoint = At(0, 0);
        _rise.Point = start;
        _lineFigure.StartPoint = start;
        for (var i = 0; i < _marks - 1; i++)
        {
            var (area, line) = (_areaCurve[i], _lineCurve[i]);
            area.Point1 = line.Point1 = At(_controls[3 * i]);
            area.Point2 = line.Point2 = At(_controls[(3 * i) + 1]);
            area.Point3 = line.Point3 = At(_controls[(3 * i) + 2]);
        }

        _fall.Point = At(_width, 0);
    }

    private Point At((double X, double Y) point) => At(point.X, point.Y);

    /// <summary>A point <paramref name="up"/> over the graph's foot.</summary>
    private Point At(double x, double up) => new(x, _height - up);

    private void LayRing()
    {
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
        var outer = Math.Max(0, centre - (Stroke / 2));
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
