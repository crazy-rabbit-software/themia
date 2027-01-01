using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.Sdk.WinUI.Faces;

/// <summary>
/// [S-22980] A drawn face: the marks a pure plan states (<see cref="ArtPlan"/>), each where it says. It decides nothing. A plan that says the same as the one
/// drawn draws nothing again; its leaves are kept, so a new text turns them.
/// </summary>
public sealed partial class ArtPanel : Canvas
{
    private readonly TextRuler _ruler = new(boxed: true);
    private readonly List<FlipCard> _leaves = [];
    private (ArtPlan Plan, double Width, double Height)? _shown;

    /// <summary>The width of a text on a step as it is drawn, its figures all of one width.</summary>
    public double Wide(string text, TypeStep step) => _ruler.Wide(text, step);

    /// <summary>The next plan is drawn anew: another language, look or type.</summary>
    public void Redraw()
    {
        _shown = null;
        foreach (var leaf in _leaves)
        {
            leaf.Redraw();
        }
    }

    public void Show(ArtPlan plan, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (_shown is { } was && (was.Width, was.Height) == (width, height) && ArtRules.Same(was.Plan, plan))
        {
            return;
        }

        _shown = (plan, width, height);
        (Width, Height) = (width, height);
        Clip = plan.Clips ? new RectangleGeometry { Rect = new Rect(0, 0, width, height) } : null;

        // A dial and lit digits stand the same way round in every language.
        if (plan.Fixed)
        {
            FlowDirection = FlowDirection.LeftToRight;
        }
        else
        {
            ClearValue(FlowDirectionProperty);
        }

        Children.Clear();
        var leaf = 0;
        foreach (var mark in plan.Marks)
        {
            Children.Add(mark switch
            {
                ArtBlock block => Block(block),
                ArtArc arc => Arc(arc),
                ArtLine line => new Line { X1 = line.X1, Y1 = line.Y1, X2 = line.X2, Y2 = line.Y2, Stroke = Family.Brush(line.Role), StrokeThickness = line.Stroke, Opacity = line.Strength },
                ArtFrame frame => Frame(frame),
                ArtDigits digits => Digits(digits),
                ArtText text => Text(text),
                ArtLeaf turned => Leaf(turned, leaf++),
                _ => throw new ArgumentOutOfRangeException(nameof(plan), mark, "not a mark the panel draws"),
            });
        }
    }

    private static T At<T>(T part, double x, double y)
        where T : UIElement
    {
        SetLeft(part, x);
        SetTop(part, y);
        return part;
    }

    private static Border Block(ArtBlock block) => At(
        new Border { Width = block.Box.Width, Height = block.Box.Height, CornerRadius = new CornerRadius(block.Top, block.Top, block.Foot, block.Foot), Background = Family.Brush(block.Role), Opacity = block.Strength },
        block.Box.X,
        block.Box.Y);

    private static Shape Arc(ArtArc arc)
    {
        var turn = arc.To - arc.From;
        if (turn >= 360)
        {
            var side = (2 * arc.Radius) + arc.Stroke;
            return At(new Ellipse { Width = side, Height = side, Stroke = Family.Brush(arc.Role), StrokeThickness = arc.Stroke, Opacity = arc.Strength }, arc.X - (side / 2), arc.Y - (side / 2));
        }

        var (from, to) = (ArtRules.At(arc.X, arc.Y, arc.Radius, arc.From), ArtRules.At(arc.X, arc.Y, arc.Radius, arc.To));
        var figure = new PathFigure { StartPoint = new Point(from.X, from.Y) };
        figure.Segments.Add(new ArcSegment { Point = new Point(to.X, to.Y), Size = new Size(arc.Radius, arc.Radius), IsLargeArc = turn > 180, SweepDirection = SweepDirection.Clockwise });
        var cap = arc.Round ? PenLineCap.Round : PenLineCap.Flat;
        return new Path { Data = new PathGeometry { Figures = { figure } }, Stroke = Family.Brush(arc.Role), StrokeThickness = arc.Stroke, StrokeStartLineCap = cap, StrokeEndLineCap = cap, Opacity = arc.Strength };
    }

    private static Border Frame(ArtFrame frame) => At(
        new Border { Width = frame.Box.Width, Height = frame.Box.Height, CornerRadius = new CornerRadius(frame.Radius), BorderThickness = new Thickness(frame.Stroke), BorderBrush = Family.Brush(frame.Role), Opacity = frame.Strength },
        frame.Box.X,
        frame.Box.Y);

    /// <summary>One shape in a box of its own, so that a language written from the right moves the box and never mirrors the digits.</summary>
    private static Path Digits(ArtDigits digits)
    {
        var scale = digits.Height / DrawnDigits.Cap;
        var geometry = new PathGeometry();
        var (left, edge) = (0.0, digits.Stroke / 2);
        foreach (var digit in DrawnDigits.Split(digits.Number))
        {
            foreach (var line in DrawnDigits.Of(digit))
            {
                Point Place((double X, double Y) p) => new(edge + ((left + p.X) * scale), edge + (p.Y * scale));
                var figure = new PathFigure { StartPoint = Place(line[0]), IsClosed = true };
                var points = new PolyLineSegment();
                foreach (var point in line.Skip(1))
                {
                    points.Points.Add(Place(point));
                }

                figure.Segments.Add(points);
                geometry.Figures.Add(figure);
            }

            left += DrawnDigits.Width(digit) + DrawnDigits.Gap;
        }

        return At(
            new Path
            {
                Data = geometry,
                Width = (DrawnDigits.NumberWidth(digits.Number) * scale) + digits.Stroke,
                Height = digits.Height + digits.Stroke,
                FlowDirection = FlowDirection.LeftToRight,
                Stroke = Family.Brush(digits.Role),
                StrokeThickness = digits.Stroke,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = digits.Strength,
            },
            digits.X - edge,
            digits.Y - edge);
    }

    private TextBlock Text(ArtText text)
    {
        // A text wider than its room stands over both its ends, so a stretched or a turned one is laid at its own width in the room's middle.
        var own = _ruler.Wide(text.Text, text.Step) + 2;
        var width = Math.Max(text.Width, own);
        var block = new TextBlock
        {
            Width = width,
            Height = text.Step.LineHeight,
            TextWrapping = TextWrapping.NoWrap,
            IsTextScaleFactorEnabled = false,
            Foreground = Family.Brush(text.Role),
            Opacity = text.Strength,
            TextAlignment = text.Place switch { FacePlace.Middle => TextAlignment.Center, FacePlace.End => TextAlignment.Right, _ => TextAlignment.Left },
        };
        Family.Figures(block);
        Family.Step(block, text.Step);
        if (text.Led is { Length: > 0 } led && ArtRules.NumberAt(text.Text, led) is var at && at >= 0)
        {
            var strong = text.Step with { SemiBold = true };
            block.Inlines.Add(Family.Run(text.Step, text.Role, text.Text[..at]));
            block.Inlines.Add(Family.Run(strong, ColourRole.Accent, led));
            block.Inlines.Add(Family.Run(text.Step, text.Role, text.Text[(at + led.Length)..]));
        }
        else
        {
            block.Text = text.Text;
        }

        if (text.Angle != 0 || Math.Abs(text.Stretch - 1) > 0.001)
        {
            block.RenderTransformOrigin = new Point(0.5, (text.Step.LineHeight * FaceRules.Baseline - (text.Cap / 2)) / text.Step.LineHeight);
            block.RenderTransform = new CompositeTransform { Rotation = text.Angle, ScaleX = text.Stretch };
        }

        var x = text.Place switch
        {
            FacePlace.Middle => text.X - ((width - text.Width) / 2),
            FacePlace.End => text.X - (width - text.Width),
            _ => text.X,
        };
        return At(block, x, text.Middle + (text.Cap / 2) - (FaceRules.Baseline * text.Step.LineHeight));
    }

    private Grid Leaf(ArtLeaf leaf, int index)
    {
        if (index == _leaves.Count)
        {
            _leaves.Add(new FlipCard());
        }

        var card = _leaves[index];
        card.Role = leaf.Role;
        card.Lay(leaf.Step, leaf.Box.Width, leaf.Box.Height);
        card.Show(leaf.Text, IsLoaded);
        return At(card.Root, leaf.Box.X, leaf.Box.Y);
    }
}
