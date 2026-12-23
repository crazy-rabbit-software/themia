using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Facts;

/// <summary>[S-21967] A course drawn: the weather group's hour graph on its own sheet (<see cref="AnswerGraph"/>). Made once per size and reading.</summary>
internal static class FactCurveDrawing
{
    /// <summary>How strong the wash under a forecast is, of the family's: .06, a forecast is quieter than a reading.</summary>
    private const double Quiet = 0.06 / FamilyShape.Wash;

    /// <summary>The least room an hour's word has on the axis.</summary>
    private const double Word = 58;

    /// <summary>The steps the hours are named in.</summary>
    private static readonly int[] Steps = [1, 2, 3, 4, 6, 8, 12];

    public static FrameworkElement Of(FactCurve curve, TextRuler ruler)
    {
        var course = curve.Course;
        var (width, high) = (curve.Box.Width, curve.Box.Height);
        double Measure(AnswerText text, TypeStep step) => AnswerWords.Width(ruler, text, step);

        // A bare one has no axis: its sheet is as much higher, under its box.
        var graph = new AnswerGraph(width, curve.Bare ? high + AnswerAxis.Band : high, curve.Inset, Measure)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var plot = graph.Foot;
        var count = course.Values.Count;
        if (count < 3)
        {
            return graph;
        }

        double X(double at) => FactCourses.X(at, count, width, curve.Inset);
        double Y(double value) => FactCourses.Y(course, value, plot);
        var each = X(2) - X(1);
        var now = double.IsFinite(course.Values[1]) ? Y(course.Values[1]) : double.NaN;
        var over = double.NaN;
        if (course.Limit is { } limit && limit.At > course.Low && limit.At < course.High)
        {
            over = Y(limit.At);
            graph.Rule(over);
        }

        if (course.Likely is { } likely)
        {
            for (var i = 1; i < count - 1; i++)
            {
                if (double.IsFinite(course.Values[i]))
                {
                    graph.Bar(X(i), Math.Max(2, each - Math.Min(6, each * 0.3)), Math.Max(2, plot - Y(course.Values[i])), course.Values[i] >= likely ? ColourRole.Accent : ColourRole.TextTertiary);
                }
            }
        }
        else
        {
            foreach (var part in FactCourses.Line(course, course.Partner, width, plot, curve.Inset))
            {
                var line = new Polyline
                {
                    Stroke = Family.Brush(ColourRole.TextTertiary),
                    StrokeThickness = FamilyShape.Stroke,
                    StrokeDashArray = [2, 2],
                };
                foreach (var point in part)
                {
                    line.Points.Add(new Point(point.X, point.Y));
                }

                graph.Children.Add(line);
            }

            foreach (var part in FactCourses.Line(course, course.Values, width, plot, curve.Inset))
            {
                graph.Wash(part, ColourRole.TextSecondary, Quiet);
                graph.Line(part, ColourRole.TextSecondary);
                if (course.Limit is { Warns: true } && over > 0)
                {
                    graph.Line(part, ColourRole.Caution, new Rect(0, 0, width, over));
                }
            }

            if (double.IsFinite(now))
            {
                graph.Dot(X(1), now, ColourRole.Accent);
            }
        }

        if (curve.Bare)
        {
            return graph;
        }

        Words(graph, course, X, Y, each, plot, now, Measure);
        var step = Steps.FirstOrDefault(s => s * each >= Word, Steps[^1]);
        foreach (var day in course.Hours.Where(h => h.Hour is null))
        {
            graph.Tick(X(day.At));
        }

        graph.Axis(
        [
            new AnswerLabel(X(1), course.Now, AnswerAnchor.Start, Now: true),
            .. course.Hours.Where(h => h.Hour is not { } hour || hour % step == 0).Select(h => h.Hour is null
                ? new AnswerLabel(X(h.At) + FamilySpace.S1, h.Label, AnswerAnchor.Start)
                : new AnswerLabel(X(h.At), h.Label)),
        ]);
        return graph;
    }

    /// <summary>The figures at their points, clear of the line and of each other, then the limit's word where the line leaves it an end.</summary>
    private static void Words(AnswerGraph graph, FactCourse course, Func<double, double> x, Func<double, double> y, double each, double plot, double now, AnswerMeasure measure)
    {
        if (plot < FactCourses.Worded)
        {
            return;
        }

        var line = AnswerType.Caption.LineHeight;
        var taken = new List<Rect>();
        if (double.IsFinite(now) && course.Likely is null)
        {
            taken.Add(new Rect(Math.Max(0, x(1) - 8), Math.Max(0, now - 8), 16, 16));
        }

        bool Free(Rect box) => box.Top >= 0 && box.Bottom <= plot && !taken.Exists(t => box.Left < t.Right + 6 && box.Right > t.Left - 6 && box.Top < t.Bottom && box.Bottom > t.Top);
        IEnumerable<double> Under(IReadOnlyList<double> values, double left, double right)
            => Enumerable.Range(0, values.Count).Where(i => x(i) >= left - each && x(i) <= right + each && double.IsFinite(values[i])).Select(i => y(values[i]));

        foreach (var peak in course.Peaks)
        {
            var values = peak.Partner ? course.Partner : course.Values;
            if (peak.At < 0 || peak.At >= values.Count || !double.IsFinite(values[peak.At]))
            {
                continue;
            }

            var wide = Math.Ceiling(measure(peak.Label, AnswerType.Caption));
            var left = AnswerAxis.Within(x(peak.At) + (course.Likely is null ? 0 : each / 2), wide, AnswerAnchor.Middle, graph.Width, graph.Inset);
            var lines = Under(values, left, left + wide).DefaultIfEmpty(y(values[peak.At])).ToList();
            var box = new Rect(left, peak.Under ? lines.Max() + 2 : lines.Min() - line - 2, wide, line);
            if (Free(box))
            {
                taken.Add(box);
                graph.Words(peak.Label, left, box.Top, ColourRole.TextPrimary, AnswerAnchor.Start);
            }
        }

        if (course.Limit is { } limit && limit.At > course.Low && limit.At < course.High)
        {
            var wide = Math.Ceiling(measure(limit.Label, AnswerType.Caption));
            foreach (var left in new[] { graph.Inset, graph.Width - graph.Inset - wide })
            {
                var box = new Rect(Math.Max(0, left), y(limit.At) - line - 1, wide, line);
                if (Free(box) && Under(course.Values, box.Left, box.Right).All(v => v > box.Bottom + 2 || v < box.Top - 2))
                {
                    graph.Words(limit.Label, box.Left, box.Top, ColourRole.TextTertiary, AnswerAnchor.Start);
                    break;
                }
            }
        }
    }
}
