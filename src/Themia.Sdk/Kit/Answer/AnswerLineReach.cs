using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>[S-21184] How far a graph's line reaches under or over a word of it, so that the word stands clear of the line over its whole width. Pure.</summary>
public static class AnswerLineReach
{
    /// <summary>The highest (or lowest) <paramref name="points"/> run between <paramref name="from"/> and <paramref name="to"/>; null where they do not.</summary>
    public static double? Of(IReadOnlyList<ChartPoint> points, double from, double to, bool highest)
    {
        ArgumentNullException.ThrowIfNull(points);
        double? best = null;
        for (var k = 0; k + 1 < points.Count; k++)
        {
            var (a, b) = (points[k], points[k + 1]);
            var (left, right) = (Math.Max(from, a.X), Math.Min(to, b.X));
            if (left > right || b.X <= a.X)
            {
                continue;
            }

            foreach (var x in new[] { left, right })
            {
                var y = a.Y + ((b.Y - a.Y) * (x - a.X) / (b.X - a.X));
                best = best is not { } held ? y : highest ? Math.Min(held, y) : Math.Max(held, y);
            }
        }

        return best;
    }
}
