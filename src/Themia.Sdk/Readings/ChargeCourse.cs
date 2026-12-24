namespace Themia.Sdk.Readings;

/// <summary>[S-21460] A battery's charge as a graph: the span behind drawn smooth, and the straight way ahead. Pure.</summary>
public static class ChargeCourse
{
    /// <summary>The corners the held line has over a whole span: the charge comes in whole percents, and more of them would draw its stairs.</summary>
    public const int Corners = 8;

    /// <summary>
    /// [S-21460] The graph: the held charge, and from now on, where there is an estimate, the straight way to empty (charging: to full) at the
    /// estimated moment; time runs evenly over both. Null without a charge.
    /// </summary>
    /// <param name="charge">The charge now, 0..1; null: Windows says none.</param>
    /// <param name="ahead">The time to empty (charging: to full); null: no estimate.</param>
    public static MeterPlot? Plot(double? charge, TimeSpan? ahead, bool charging, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        if (charge is not { } now)
        {
            return null;
        }

        var plot = new MeterPlot(Smooth(span), 1);
        return ahead is { } left
            ? plot with { Ahead = new MeterAhead(span.Seconds / (span.Seconds + left.TotalSeconds), now, charging ? 1 : 0) }
            : plot;
    }

    /// <summary>The span with straight lines between <see cref="Corners"/> means of it, in place of the stairs of whole percents. Gaps stay gaps.</summary>
    public static MeterSpan Smooth(MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        var means = span.Means;
        var first = 0;
        while (first < means.Count && !double.IsFinite(means[first]))
        {
            first++;
        }

        var steps = means.Count - 1 - first;
        if (steps < 2 || !double.IsFinite(means[^1]))
        {
            return span;
        }

        var parts = Math.Clamp((int)Math.Round(Corners * (double)steps / (means.Count - 1)), 1, steps);
        var reach = steps / (2 * parts);
        double Corner(int part)
        {
            var middle = first + (int)Math.Round(steps * (double)part / parts);
            return part == parts
                ? span.Now
                : Enumerable.Range(middle - reach, (2 * reach) + 1).Where(i => i >= first && i < means.Count && double.IsFinite(means[i])).Select(i => means[i]).DefaultIfEmpty(double.NaN).Average();
        }

        double[] corners = [.. Enumerable.Range(0, parts + 1).Select(Corner)];
        var line = new double[means.Count];
        for (var i = 0; i < line.Length; i++)
        {
            var at = (i - first) * (double)parts / steps;
            var part = Math.Clamp((int)Math.Floor(at), 0, parts - 1);
            line[i] = double.IsFinite(means[i]) ? corners[part] + ((corners[part + 1] - corners[part]) * (at - part)) : double.NaN;
        }

        return span with { Means = line, Peaks = line };
    }
}
