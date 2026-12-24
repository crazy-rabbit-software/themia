using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-20951] A meter's graph as data: its span, and what its top stands for.</summary>
/// <param name="Span">The series over its span.</param>
/// <param name="Top">What the plot's top is (1 for a share); null: the span's own highest.</param>
public sealed record MeterPlot(MeterSpan Span, double? Top = null)
{
    /// <summary>The least a plot without a fixed top reaches to, so a rate near nothing is a line at the foot.</summary>
    public double Floor { get; init; } = double.Epsilon;

    /// <summary>What is still to come (a battery's way to empty or to full); null: the plot ends now.</summary>
    public MeterAhead? Ahead { get; init; }

    /// <summary>[S-21387] The parts of the span that were asked in vain (<see cref="MeterSpan.Missed"/>), said at the graph's foot; null: none can be.</summary>
    public IReadOnlyList<bool>? Missed { get; init; }
}

/// <summary>[S-20966] The way ahead of a graph: the past ends where now stands, from there a dashed line runs to the plot's end.</summary>
/// <param name="At">Now's place along the width, 0..1.</param>
/// <param name="Now">The value now, of the plot's top, 0..1.</param>
/// <param name="End">What it comes to at the plot's end, 0..1: 0 empty, 1 full.</param>
public sealed record MeterAhead(double At, double Now, double End);

/// <summary>[S-20951] The graph in a box: the line of the means and the wash up to the peaks, each in stretches between gaps, and where the peak is.</summary>
public sealed record MeterCurve(IReadOnlyList<IReadOnlyList<ChartPoint>> Line, IReadOnlyList<IReadOnlyList<ChartPoint>> Wash, ChartPoint? Peak)
{
    /// <summary>[S-20966] Now and the plot's end, the dashed line between them; null: the plot ends now.</summary>
    public (ChartPoint Now, ChartPoint End)? Ahead { get; init; }

    /// <summary>[S-21387] The stretches without an answer, from and to along the width.</summary>
    public IReadOnlyList<(double From, double To)> Missed { get; init; } = [];
}

/// <summary>[S-20951] A meter's graph laid in a box. Pure.</summary>
public static class MeterPlots
{
    /// <summary>The air over the highest point and under the lowest.</summary>
    public const double Air = FamilyShape.Stroke;

    /// <summary>The narrowest one point of the line stands: parts are joined until it is that wide.</summary>
    public const double LineStep = FamilySpace.S1;

    /// <summary>The narrowest one point of the wash stands.</summary>
    public const double WashStep = 2;

    /// <summary>
    /// [S-20951] How strong the wash is: stronger than a chart's own (<see cref="FamilyShape.Wash"/>), so the peaks still stand out over a frosted
    /// card, and stronger again where no card is under it. The second of two directions is fainter, in its line's measure.
    /// </summary>
    public static double WashOf(bool bare, bool second) => (bare, second) switch { (false, false) => 0.24, (false, true) => FamilyShape.Wash, (true, false) => 0.34, (true, true) => 0.24 };

    /// <summary>The radius of the peak's mark.</summary>
    public const double Mark = 2;

    /// <summary>[S-20966] The radius of now's dot where there is a way ahead, that line's dash with its gap, and how strong it is.</summary>
    public const double NowMark = 3, Dash = 4, AheadShade = 0.45;

    /// <summary><paramref name="plot"/> in a box; nothing without a reading.</summary>
    public static MeterCurve Curve(MeterPlot plot, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(plot);
        var span = plot.Span;
        if (plot.Ahead is { } ahead && width > 0 && height > 2 * Air)
        {
            double Of(double share) => Air + ((height - (2 * Air)) * (1 - Math.Clamp(share, 0, 1)));
            var at = Math.Clamp(ahead.At, 0, 1) * width;
            var past = Curve(plot with { Ahead = null }, at, height);
            return past with
            {
                Peak = null,
                Ahead = (new ChartPoint(Math.Clamp(at, NowMark, Math.Max(NowMark, width - NowMark)), Math.Clamp(Of(ahead.Now), NowMark, height - NowMark)), new ChartPoint(width, Of(ahead.End))),
            };
        }

        if (span.Means.Count < 2 || width <= 0 || height <= 2 * Air)
        {
            return new MeterCurve([], [], null);
        }

        var missed = Misses(plot.Missed ?? [], width);
        if (!span.HasReadings)
        {
            return new MeterCurve([], [], null) { Missed = missed };
        }

        var top = Math.Max(plot.Top ?? span.Highest, plot.Floor);
        double Y(double value) => Air + ((height - (2 * Air)) * (1 - Math.Clamp(value / top, 0, 1)));
        var peak = new ChartPoint(
            Math.Clamp(span.PeakPart * width / (span.Peaks.Count - 1), 2 * Mark, Math.Max(2 * Mark, width - (2 * Mark))),
            Math.Max(Mark, Y(span.Highest)));
        return new MeterCurve(
            Stretches(span.Means, span.Last, width, LineStep, static v => v.Average(), Y, span.Now),
            Stretches(span.Peaks, span.Last, width, WashStep, static v => v.Max(), Y, double.NaN),
            peak) { Missed = missed };
    }

    /// <summary>[S-21387] The runs of missed parts, each over the whole gap it leaves in the line: from the last answer before it to the first after it.</summary>
    private static List<(double From, double To)> Misses(IReadOnlyList<bool> parts, double width)
    {
        var runs = new List<(double From, double To)>();
        double At(int part) => Math.Clamp(part, 0, parts.Count - 1) * width / (parts.Count - 1);
        for (var i = 0; i < parts.Count; i++)
        {
            if (!parts[i])
            {
                continue;
            }

            var first = i;
            while (i + 1 < parts.Count && parts[i + 1])
            {
                i++;
            }

            runs.Add((At(first - 1), At(i + 1)));
        }

        return runs;
    }

    /// <summary>The parts joined until each stands <paramref name="step"/> wide, by their absolute numbers; the last one is <paramref name="now"/> where that is read.</summary>
    private static List<IReadOnlyList<ChartPoint>> Stretches(IReadOnlyList<double> parts, long last, double width, double step, Func<IEnumerable<double>, double> join, Func<double, double> y, double now)
    {
        var size = Math.Max(1, (int)Math.Ceiling(step * (parts.Count - 1) / width));

        // An offset of whole joined parts keeps the numbers of a series just begun over zero.
        var first = last - parts.Count + 1 + ((long)parts.Count * size);
        var groups = parts.Select((value, i) => (Id: (first + i) / size, Value: value)).GroupBy(p => p.Id, p => p.Value).ToList();
        var each = width / Math.Max(1, groups.Count - 1);
        var stretches = new List<IReadOnlyList<ChartPoint>>();
        var run = new List<ChartPoint>();
        void End()
        {
            if (run.Count == 1)
            {
                // One part between two gaps is as wide as a part.
                var x = Math.Max(0, run[0].X - each);
                run = [new ChartPoint(x, run[0].Y), new ChartPoint(x + each, run[0].Y)];
            }

            if (run.Count > 1)
            {
                stretches.Add(run);
            }

            run = [];
        }

        for (var i = 0; i < groups.Count; i++)
        {
            double[] held = [.. groups[i].Where(double.IsFinite)];
            if (held.Length == 0)
            {
                End();
                continue;
            }

            run.Add(new ChartPoint(Math.Min(width, i * each), y(i == groups.Count - 1 && double.IsFinite(now) ? now : join(held))));
        }

        End();
        return stretches;
    }
}
