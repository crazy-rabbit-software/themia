using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21183] [S-21184] The sheet a kind draws its graph on: the family's marks (a line of 2, its wash, bars, a dot, a hairline) and the axis every
/// graph of the weather group ends in (<see cref="AnswerAxis"/>). Time runs from the left in every language. Drawn once per size and reading.
/// </summary>
public sealed partial class AnswerGraph : Canvas
{
    private readonly AnswerMeasure _measure;

    /// <param name="width">The graph's width, the card's own.</param>
    /// <param name="height">Its height, the axis in it.</param>
    /// <param name="inset">What its words keep from the card's sides (0 on no card).</param>
    /// <param name="measure">How wide a word is.</param>
    public AnswerGraph(double width, double height, double inset, AnswerMeasure measure)
    {
        _measure = measure;
        (Width, Height, Inset) = (width, height, inset);
        FlowDirection = FlowDirection.LeftToRight;
        IsHitTestVisible = false;
        Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
    }

    /// <summary>What the words keep from the sides.</summary>
    public double Inset { get; }

    /// <summary>Where the marks stand: the axis' hairline.</summary>
    public double Foot => Math.Floor(Height - AnswerAxis.Band);

    /// <summary>Whether it is high enough for a line and what is written in it.</summary>
    public bool Tall => Height / Math.Max(1, FamilyType.TextScale) >= AnswerAxis.Tall;

    /// <summary>A line of 2 through <paramref name="points"/>, all of it or what lies in <paramref name="within"/>.</summary>
    public void Line(IReadOnlyList<ChartPoint> points, ColourRole role, Rect? within = null)
    {
        if (points.Count > 1)
        {
            points = SmoothLine.Through(points, FamilyMotion.SmoothGraphs);
            Add(new Path { Data = Figure(points, null), Stroke = Family.Brush(role), StrokeThickness = FamilyShape.Stroke, StrokeLineJoin = PenLineJoin.Round }, within);
        }
    }

    /// <summary>The wash under <paramref name="points"/> down to the axis: 16 % of its colour, or <paramref name="strength"/> of that.</summary>
    public void Wash(IReadOnlyList<ChartPoint> points, ColourRole role, double strength = 1, Rect? within = null)
    {
        if (points.Count > 1)
        {
            points = SmoothLine.Through(points, FamilyMotion.SmoothGraphs);
            Add(new Path { Data = Figure(points, Foot), Fill = Family.Brush(role), Opacity = FamilyShape.Wash * strength }, within);
        }
    }

    /// <summary>A bar <paramref name="height"/> high on the axis.</summary>
    public void Bar(double left, double width, double height, ColourRole role)
    {
        if (width > 0 && height > 0)
        {
            var radius = Math.Min(FamilyShape.Stroke, FamilyShape.Round(width, height));
            Put(new Rectangle { Width = width, Height = height, RadiusX = radius, RadiusY = radius, Fill = Family.Brush(role) }, left, Foot - height);
        }
    }

    /// <summary>The dot at now, 8 across.</summary>
    public void Dot(double x, double y, ColourRole role)
        => Put(new Ellipse { Width = FamilySpace.S2, Height = FamilySpace.S2, Fill = Family.Brush(role) }, x - (FamilySpace.S2 / 2), y - (FamilySpace.S2 / 2));

    /// <summary>A hairline across the graph at <paramref name="y"/>, in the rail's colour.</summary>
    public void Rule(double y) => Put(new Rectangle { Width = Width, Height = FamilyShape.Hairline, Fill = Family.Brush(ColourRole.Track) }, 0, Math.Round(y));

    /// <summary>A short mark under the axis at <paramref name="x"/> (a midnight).</summary>
    public void Tick(double x) => Put(new Rectangle { Width = FamilyShape.Hairline, Height = FamilySpace.S1, Fill = Family.Brush(ColourRole.Track) }, Math.Round(x), Foot);

    /// <summary>A Caption word in the graph, its line's top at <paramref name="top"/>, pushed in to keep the inset.</summary>
    public void Words(AnswerText text, double at, double top, ColourRole role = ColourRole.TextTertiary, AnswerAnchor anchor = AnswerAnchor.Middle)
        => Put(
            AnswerWords.Of(text, AnswerType.Caption, role),
            AnswerAxis.Within(at, Wide(text), anchor, Width, Inset),
            Math.Round(top));

    /// <summary>How wide a Caption word of the graph is.</summary>
    public double Wide(AnswerText text) => Math.Ceiling(_measure(text, AnswerType.Caption));

    /// <summary>The graph's foot: the hairline from edge to edge and the labels that have their room.</summary>
    public void Axis(IReadOnlyList<AnswerLabel> labels)
    {
        Rule(Foot);
        foreach (var box in AnswerAxis.Lay(labels, Width, _measure, Inset))
        {
            Put(AnswerWords.Of(box.Label.Text, AnswerType.Caption, box.Label.Now ? ColourRole.TextSecondary : ColourRole.TextTertiary), box.Left, AnswerAxis.WordsTop(Height));
        }
    }

    private void Put(FrameworkElement part, double left, double top)
    {
        SetLeft(part, left);
        SetTop(part, top);
        Children.Add(part);
    }

    private void Add(Path path, Rect? within)
    {
        if (within is not { } room)
        {
            Children.Add(path);
            return;
        }

        // A clip is in the clipped part's own room: the path stands in a sheet of the graph's size.
        var sheet = new Canvas { Width = Width, Height = Height, Clip = new RectangleGeometry { Rect = room } };
        sheet.Children.Add(path);
        Children.Add(sheet);
    }

    private static PathGeometry Figure(IReadOnlyList<ChartPoint> points, double? foot)
    {
        var line = new PolyLineSegment();
        foreach (var point in points.Skip(1))
        {
            line.Points.Add(new Point(point.X, point.Y));
        }

        if (foot is { } y)
        {
            line.Points.Add(new Point(points[^1].X, y));
            line.Points.Add(new Point(points[0].X, y));
        }

        var figure = new PathFigure { StartPoint = new Point(points[0].X, points[0].Y), IsClosed = foot is not null, IsFilled = foot is not null };
        figure.Segments.Add(line);
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
