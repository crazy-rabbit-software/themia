namespace Themia.Sdk.Kit;

/// <summary>
/// [S-23520] The curve a graph's line is drawn as with Smooth graphs on: through every value, flat at every high and low, and never past
/// one (a monotone cubic, Fritsch and Carlson), so nothing is drawn that was not read. Handed on as short straight pieces: whatever cuts
/// or fills a line (a region's colour, a gap, the wash) takes them as it takes a line's own points. Off, the points as they are. Pure.
/// </summary>
public static class SmoothLine
{
    /// <summary>The longest straight piece across (DIPs): under it a bend is not seen as corners.</summary>
    private const double Piece = 2;

    /// <summary>The most pieces between two values, so a wide chart of few values stays cheap.</summary>
    private const int MostPieces = 32;

    /// <summary>The line through <paramref name="points"/>, from left to right; <paramref name="smooth"/>: as a curve.</summary>
    public static IReadOnlyList<ChartPoint> Through(IReadOnlyList<ChartPoint> points, bool smooth)
    {
        ArgumentNullException.ThrowIfNull(points);
        return !smooth || points.Count < 3 ? points : [points[0], .. Between(points, smooth).SelectMany(p => p)];
    }

    /// <summary>
    /// The same line cut at its values: for each two neighbours the points after the first up to the second. A curve's have one halfway
    /// between the two, where a colour may change.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<ChartPoint>> Between(IReadOnlyList<ChartPoint> points, bool smooth)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2)
        {
            return [];
        }

        if (!smooth || points.Count < 3)
        {
            return [.. points.Skip(1).Select(p => (IReadOnlyList<ChartPoint>)[p])];
        }

        var slopes = Slopes(points);
        var pieces = new List<IReadOnlyList<ChartPoint>>(points.Count - 1);
        for (var i = 1; i < points.Count; i++)
        {
            var (a, b) = (points[i - 1], points[i]);
            var wide = b.X - a.X;
            if (!(wide > 0) || a.Y == b.Y)
            {
                pieces.Add([b]);
                continue;
            }

            var count = 2 * Math.Clamp((int)Math.Ceiling(wide / Piece / 2), 1, MostPieces / 2);
            var piece = new List<ChartPoint>(count);
            var (low, high) = (Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y));
            for (var k = 1; k < count; k++)
            {
                var t = k / (double)count;
                var (t2, t3) = (t * t, t * t * t);
                var y = (((2 * t3) - (3 * t2) + 1) * a.Y) + ((t3 - (2 * t2) + t) * wide * slopes[i - 1])
                    + (((3 * t2) - (2 * t3)) * b.Y) + ((t3 - t2) * wide * slopes[i]);

                // The rule never leaves the two; the clamp is the rounding's.
                piece.Add(new ChartPoint(a.X + (t * wide), Math.Clamp(y, low, high)));
            }

            piece.Add(b);
            pieces.Add(piece);
        }

        return pieces;
    }

    /// <summary>The curve's slope at each value: none at a high or a low, else the harmonic mean of its two sides, which never overshoots.</summary>
    private static double[] Slopes(IReadOnlyList<ChartPoint> points)
    {
        double Side(int i)
        {
            var wide = points[i + 1].X - points[i].X;
            return wide > 0 ? (points[i + 1].Y - points[i].Y) / wide : 0;
        }

        var slopes = new double[points.Count];
        for (var i = 1; i < points.Count - 1; i++)
        {
            var (before, after) = (Side(i - 1), Side(i));
            if (before * after > 0)
            {
                var (h0, h1) = (points[i].X - points[i - 1].X, points[i + 1].X - points[i].X);
                var (w0, w1) = ((2 * h1) + h0, h1 + (2 * h0));
                slopes[i] = (w0 + w1) / ((w0 / before) + (w1 / after));
            }
        }

        slopes[0] = Side(0);
        slopes[^1] = Side(points.Count - 2);
        return slopes;
    }
}
