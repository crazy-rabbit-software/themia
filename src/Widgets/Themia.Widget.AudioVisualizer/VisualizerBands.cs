namespace Themia.Core.Widgets;

/// <summary>The visualizer's arithmetic from the analyser's bands to what is drawn: how they are grouped, the wave's curve and the ring's spokes. Pure.</summary>
public static class VisualizerBands
{
    /// <summary>
    /// [S-21334] Fold the analyser's bands into <paramref name="marks"/>, never more than there are bands: each mark is the
    /// loudest band of its group, so a kick that lights one band is not averaged away by its quiet neighbours. A level
    /// outside 0..1 (or not a number) is held to it.
    /// </summary>
    public static void Group(ReadOnlySpan<float> bands, Span<float> marks)
    {
        if (bands.Length == 0)
        {
            marks.Clear();
            return;
        }

        for (var i = 0; i < marks.Length; i++)
        {
            var low = i * bands.Length / marks.Length;
            var high = Math.Max(low + 1, (i + 1) * bands.Length / marks.Length);
            var peak = 0f;
            for (var b = low; b < high && b < bands.Length; b++)
            {
                peak = Math.Max(peak, float.IsFinite(bands[b]) ? bands[b] : 0);
            }

            marks[i] = Math.Clamp(peak, 0, 1);
        }
    }

    /// <summary>
    /// [S-21334] The wave's curve: a Catmull-Rom spline through <paramref name="points"/> (heights at even steps across
    /// <paramref name="width"/>), as cubic Bézier controls, three points a segment written to <paramref name="controls"/>
    /// (c1, c2, end). Controls are held in 0..<paramref name="top"/>, so the curve never leaves its box however sharp a peak is.
    /// </summary>
    public static void Wave(ReadOnlySpan<double> points, double width, double top, Span<(double X, double Y)> controls)
    {
        var n = points.Length;
        if (n < 2 || controls.Length < 3 * (n - 1))
        {
            return;
        }

        var step = width / (n - 1);
        for (var i = 0; i < n - 1; i++)
        {
            var before = points[Math.Max(0, i - 1)];
            var from = points[i];
            var to = points[i + 1];
            var after = points[Math.Min(n - 1, i + 2)];
            controls[3 * i] = ((i * step) + (step / 3), Math.Clamp(from + ((to - before) / 6), 0, top));
            controls[(3 * i) + 1] = (((i + 1) * step) - (step / 3), Math.Clamp(to - ((after - from) / 6), 0, top));
            controls[(3 * i) + 2] = ((i + 1) * step, to);
        }
    }

    /// <summary>
    /// [S-21335] Spoke <paramref name="index"/> of <paramref name="spokes"/>: its angle in radians clockwise from the top, and the
    /// mark it shows, the bass at the top on both sides and the left half the right's mirror.
    /// </summary>
    public static (double Angle, int Mark) Spoke(int index, int spokes)
        => ((index + 0.5) / spokes * 2 * Math.PI, index < spokes / 2 ? index : spokes - 1 - index);
}
