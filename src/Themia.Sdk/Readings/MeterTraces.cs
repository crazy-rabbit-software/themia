using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>A line, or the outline of what is filled, in its colour.</summary>
public readonly record struct MeterShape(IReadOnlyList<ChartPoint> Points, ColourRole Role);

/// <summary>[S-22966] A graph over time drawn as an area or as a line, in the place and on the scale of its bars.</summary>
/// <param name="Washes">What is filled under the lines; none of a line alone.</param>
/// <param name="Lines">The lines, whole between two gaps, cut only where the colour changes.</param>
/// <param name="Missed">The updates asked in vain, at the foot as in the bars.</param>
public sealed record MeterTrace(IReadOnlyList<MeterShape> Washes, IReadOnlyList<MeterShape> Lines, IReadOnlyList<MeterBar> Missed)
{
    public static MeterTrace None { get; } = new([], [], []);
}

/// <summary>[S-22966] A picture's hours as an area or a line.</summary>
public sealed record MeterTraced(GraphBox Box, MeterTrace Trace) : MeterPart(Box);

/// <summary>
/// [S-22966] The area and the line of a meter's graph (WR-198): a point an update as the bars have a bar, the newest at the right edge; a gap
/// stays a gap. [S-23520] With Smooth graphs on the line between two gaps is a curve (<see cref="SmoothLine"/>), and what lies under it with it. Of the area and the line only what stands in a region has its colour. Pure.
/// </summary>
public static class MeterTraces
{
    /// <summary>The air over the highest point and under the lowest, so half a line is never cut.</summary>
    private const double Air = FamilyShape.Stroke;

    /// <summary>How wide a point alone between two gaps is.</summary>
    private const double Alone = FamilySpace.S1;

    /// <summary>
    /// Whether <paramref name="facts"/> has a course over time a line can show in a field <paramref name="width"/> by <paramref name="height"/>: a share
    /// without a history has none, nor have the processors where only their loads now have room ([S-24834]).
    /// </summary>
    public static bool Draws(MeterFacts facts, double width, double height, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return !facts.Bare && !facts.Level && (facts.Cores.Count == 0 ? Plots(facts).Any(p => p is not null) : MeterBars.Cells(facts, width, height, scale).Count > 0);
    }

    /// <summary>The history of <paramref name="facts"/> in a field <paramref name="width"/> by <paramref name="height"/>.</summary>
    /// <param name="smooth">[S-23520] As a curve.</param>
    /// <param name="lead">[S-23522] While it glides, how many updates that left the field are drawn before its first.</param>
    /// <param name="scale">[S-24902] The display's: the processors' cells are laid in its pixels.</param>
    public static MeterTrace Of(MeterFacts facts, ChartType type, double width, double height, bool smooth, int lead = 0, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (!Draws(facts, width, height, scale) || width <= Alone || height <= 2 * Air)
        {
            return MeterTrace.None;
        }

        // [S-24834] Each processor's own, in its cell.
        if (facts.Cores.Count > 0)
        {
            var each = MeterBars.Cells(facts, width, height, scale).Select((cell, i) => (Cell: cell, Trace: Of(facts, [facts.CoreCourses[i]], type, cell.Width, cell.Height, smooth, 0, fine: true))).ToList();
            IReadOnlyList<MeterShape> Placed(Func<MeterTrace, IReadOnlyList<MeterShape>> of)
                => [.. each.SelectMany(e => of(e.Trace).Select(s => s with { Points = [.. s.Points.Select(p => p with { X = p.X + e.Cell.X, Y = p.Y + e.Cell.Y })] }))];
            return new(Placed(static t => t.Washes), Placed(static t => t.Lines), []);
        }

        return Of(facts, Plots(facts), type, width, height, smooth, lead);
    }

    private static MeterTrace Of(MeterFacts facts, MeterPlot?[] plots, ChartType type, double width, double height, bool smooth, int lead, bool fine = false)
    {
        var plot = plots.First(p => p is not null)!;
        var steps = MeterCourse.Of(plots, width, fine);
        var slots = steps.Slots;
        var shown = Math.Min(slots + lead, steps.Known);

        // An area's second direction stands on the first; lines cross as they are.
        var stacked = type == ChartType.Area;
        double Value(int series, int fromNow) => steps.Value(series, fromNow);
        double Under(int series, int fromNow) => stacked && series == 1 && Value(0, fromNow) is var first && double.IsFinite(first) ? first : 0;
        var highest = Enumerable.Range(0, Math.Min(slots, shown)).SelectMany(i => Enumerable.Range(0, plots.Length).Select(s => Under(s, i) + Value(s, i))).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        var top = Math.Max(plot.Top ?? highest, plot.Floor);
        double X(int fromNow) => slots == 1 ? width : (slots - 1 - fromNow) * width / (slots - 1);

        var pen = new Pen(type, width, height, smooth);
        for (var series = 0; series < plots.Length; series++)
        {
            var run = new List<Point>();
            var regions = series == 0 && plot.Top is 1 && facts.Regions.Count > 0 ? facts : null;
            for (var i = shown - 1; i >= 0; i--)
            {
                if (Value(series, i) is var value && double.IsFinite(value))
                {
                    var under = Under(series, i);
                    run.Add(new(X(i), Math.Clamp((under + value) / top, 0, 1), Math.Clamp(under / top, 0, 1)));
                    continue;
                }

                pen.Draw(run, series == 0 ? ColourRole.Accent : ColourRole.AccentSecond, regions);
                run = [];
                if (series == 0 && steps.Missed(i) && MeterBars.Slot(slots - 1 - i, slots, width) is var (from, to) && to > from)
                {
                    pen.Missed.Add(new(from, to - from, height - MeterBars.Least, height, MeterTone.Missed));
                }
            }

            pen.Draw(run, series == 0 ? ColourRole.Accent : ColourRole.AccentSecond, regions);
        }

        return pen.Trace;
    }

    /// <summary>[S-22951] What is expected, now at the left edge: each step's colour halfway to its neighbours, a dry one that of the wet beside it.</summary>
    /// <param name="smooth">[S-23520] As a curve.</param>
    public static MeterTrace Of(MeterColumns columns, ChartType type, double width, double height, bool smooth)
    {
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Empty || width <= Alone || height <= 2 * Air)
        {
            return MeterTrace.None;
        }

        var count = MeterPictures.Count(columns.Bars.Count, width);
        columns = columns.Joined(count);
        var span = Math.Max(columns.High - columns.Low, 1e-9);
        bool Known(int i) => i >= 0 && i < count && (columns.Bars[i].Quiet || double.IsFinite(columns.Bars[i].Value));
        Point At(int i) => new(count == 1 ? 0 : i * width / (count - 1), columns.Bars[i].Quiet ? 0 : Math.Clamp((columns.Bars[i].Value - columns.Low) / span, 0, 1), 0);
        ColourRole Role(int i, int beside) => !columns.Bars[i].Quiet ? columns.Bars[i].Role : Known(beside) && !columns.Bars[beside].Quiet ? columns.Bars[beside].Role : ColourRole.TextDisabled;

        // What it draws is cut at the halves already: the curve is laid here, over a whole stretch.
        var pen = new Pen(type, width, height, smooth: false);
        var (run, role) = (new List<Point>(), ColourRole.Accent);
        void To(Point from, Point to, ColourRole next)
        {
            if (run.Count > 0 && next != role)
            {
                pen.Draw(run, role, null);
                run = [];
            }

            if (run.Count == 0)
            {
                run.Add(from);
            }

            role = next;
            run.Add(to);
        }

        for (var i = 0; i < count; i++)
        {
            if (!Known(i))
            {
                continue;
            }

            var first = i;
            while (Known(i + 1))
            {
                i++;
            }

            if (first == i)
            {
                pen.Draw([At(i)], Role(i, -1), null);
                continue;
            }

            Point[] known = [.. Enumerable.Range(first, i - first + 1).Select(At)];
            var pieces = SmoothLine.Between([.. known.Select(p => new ChartPoint(p.X, p.Share))], smooth);
            for (var k = 0; k < pieces.Count; k++)
            {
                var (here, there, at) = (known[k], known[k + 1], first + k);
                var middle = (here.X + there.X) / 2;
                IReadOnlyList<ChartPoint> way = pieces[k].Count > 1 ? pieces[k] : [new(middle, (here.Share + there.Share) / 2), .. pieces[k]];
                var from = here;
                foreach (var point in way)
                {
                    var to = new Point(point.X, point.Y, 0);
                    To(from, to, from.X < middle - 1e-6 ? Role(at, at + 1) : Role(at + 1, at));
                    from = to;
                }
            }

            pen.Draw(run, role, null);
            run = [];
        }

        return pen.Trace;
    }

    private static MeterPlot?[] Plots(MeterFacts facts) => facts.Directions.Count > 1 ? [facts.Directions[0].Plot, facts.Directions[1].Plot] : [facts.Plot];

    /// <summary>A value on the way, as a share of the graph's height, and what it stands on.</summary>
    private readonly record struct Point(double X, double Share, double Under);

    private sealed class Pen(ChartType type, double width, double height, bool smooth)
    {
        private readonly List<MeterShape> _washes = [], _lines = [];

        public List<MeterBar> Missed { get; } = [];

        public MeterTrace Trace => new(_washes, _lines, Missed);

        /// <summary>One stretch without a gap in <paramref name="role"/>, or cut at the regions of <paramref name="regions"/>.</summary>
        public void Draw(IReadOnlyList<Point> run, ColourRole role, MeterFacts? regions)
        {
            if (run.Count == 0)
            {
                return;
            }

            if (run.Count == 1)
            {
                var x = Math.Clamp(run[0].X - Alone, 0, width - Alone);
                run = [run[0] with { X = x }, run[0] with { X = x + Alone }];
            }

            else if (smooth)
            {
                // The same places across for both, so the two lie point over point; what stands on another never sinks into it.
                var over = SmoothLine.Through([.. run.Select(p => new ChartPoint(p.X, p.Share))], smooth);
                var under = run.All(p => p.Under <= 0) ? null : Along(SmoothLine.Through([.. run.Select(p => new ChartPoint(p.X, p.Under))], smooth));
                run = [.. over.Select(p => (Point: p, Under: under?.Invoke(p.X) ?? 0)).Select(p => new Point(p.Point.X, Math.Max(p.Point.Y, p.Under), p.Under))];
            }

            if (regions is not null)
            {
                Cut(run, regions);
                return;
            }

            _lines.Add(new([.. run.Select(p => new ChartPoint(p.X, Y(p.Share)))], role));
            Fill([.. run.Select(p => new ChartPoint(p.X, Y(p.Share)))], [.. run.Select(p => new ChartPoint(p.X, Foot(p.Under)))], role);
        }

        /// <summary>A line's height at places asked from left to right.</summary>
        private static Func<double, double> Along(IReadOnlyList<ChartPoint> line)
        {
            var at = 0;
            return x =>
            {
                while (at < line.Count - 2 && line[at + 1].X < x)
                {
                    at++;
                }

                var (a, b) = (line[at], line[at + 1]);
                return b.X > a.X ? a.Y + ((b.Y - a.Y) * Math.Clamp((x - a.X) / (b.X - a.X), 0, 1)) : b.Y;
            };
        }

        /// <summary>[S-22609] Only what stands in a region has its colour, of the line and of what is under it.</summary>
        private void Cut(IReadOnlyList<Point> run, MeterFacts facts)
        {
            double[] edges = [.. facts.Regions.SelectMany(r => new[] { r.From, r.To }).Distinct()];
            var points = new List<Point> { run[0] };
            for (var i = 1; i < run.Count; i++)
            {
                var (a, b) = (run[i - 1], run[i]);
                points.AddRange(edges.Where(e => (e - a.Share) * (e - b.Share) < 0).Select(e => new Point(a.X + ((b.X - a.X) * (e - a.Share) / (b.Share - a.Share)), e, 0)).OrderBy(p => p.X));
                points.Add(b);
            }

            var open = new Dictionary<(double From, ColourRole Role), List<ChartPoint>>();
            var (line, tone) = (new List<ChartPoint>(), ColourRole.Accent);
            void End((double From, ColourRole Role) part)
            {
                var over = open[part];
                Fill(over, [.. over.Select(p => p with { Y = Foot(part.From) })], part.Role);
                open.Remove(part);
            }

            for (var i = 1; i < points.Count; i++)
            {
                var (a, b) = (points[i - 1], points[i]);
                var parts = Parts(facts, (a.Share + b.Share) / 2);
                foreach (var gone in open.Keys.Where(k => !parts.Any(p => (p.From, p.Role) == k)).ToList())
                {
                    End(gone);
                }

                for (var p = 0; p < parts.Count; p++)
                {
                    var part = parts[p];
                    double Top(double share) => Y(p == parts.Count - 1 ? share : part.To);
                    if (!open.TryGetValue((part.From, part.Role), out var over))
                    {
                        open[(part.From, part.Role)] = over = [new(a.X, Top(a.Share))];
                    }

                    over.Add(new(b.X, Top(b.Share)));
                }

                if (line.Count > 0 && parts[^1].Role != tone)
                {
                    _lines.Add(new(line, tone));
                    line = [];
                }

                tone = parts[^1].Role;
                if (line.Count == 0)
                {
                    line.Add(new(a.X, Y(a.Share)));
                }

                line.Add(new(b.X, Y(b.Share)));
            }

            foreach (var part in open.Keys.ToList())
            {
                End(part);
            }

            _lines.Add(new(line, tone));
        }

        /// <summary>The regions up to <paramref name="share"/>, those of one colour as one.</summary>
        private static List<(double From, double To, ColourRole Role)> Parts(MeterFacts facts, double share)
        {
            var parts = new List<(double From, double To, ColourRole Role)>();
            foreach (var (from, to, tone) in MeterBars.Parts(facts, Math.Max(share, 1e-4), MeterTone.First))
            {
                var role = MeterBars.RoleOf(tone);
                if (parts.Count > 0 && parts[^1].Role == role)
                {
                    parts[^1] = parts[^1] with { To = to };
                }
                else
                {
                    parts.Add((from, to, role));
                }
            }

            return parts;
        }

        private void Fill(IReadOnlyList<ChartPoint> over, IReadOnlyList<ChartPoint> under, ColourRole role)
        {
            if (type == ChartType.Area)
            {
                _washes.Add(new([.. over, .. under.Reverse()], role));
            }
        }

        private double Y(double share) => Air + ((height - (2 * Air)) * (1 - share));

        /// <summary>What is filled reaches the field's foot.</summary>
        private double Foot(double share) => share <= 0 ? height : Y(share);
    }
}
