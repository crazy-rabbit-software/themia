using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20767] The walk of a face whose card grows (WR-157): from 20 to 800 across at several heights, down at several widths, and along
/// the diagonal, a step of 4 at a time. Between a box and the next one its main value is drawn no smaller and no part it says leaves.
/// </summary>
internal static class GrowthWalk
{
    private static readonly double[] Held = [20, 24, 30, 36, 40, 52, 60, 80, 100, 118, 124, 152, 200, 300, 400, 600, 800];

    /// <summary>
    /// <paramref name="drawn"/> gives a box's look (sizes are compared inside one look alone, and a look once taken stays: it counts up), the size of its
    /// main value and its parts as flags.
    /// </summary>
    public static void Over(Func<double, double, (int Look, double Size, int Parts)> drawn, double slack = 0)
    {
        foreach (var held in Held)
        {
            Walk(drawn, slack, v => (v, held));
            Walk(drawn, slack, v => (held, v));
        }

        Walk(drawn, slack, v => (v, v));
        Walk(drawn, slack, v => (2 * v, v));
        Walk(drawn, slack, v => (v, 2 * v));
    }

    private static void Walk(Func<double, double, (int Look, double Size, int Parts)> drawn, double slack, Func<double, (double Width, double Height)> box)
    {
        (int Look, double Size, int Parts)? before = null;
        for (var v = 20.0; v <= 800; v += 4)
        {
            var (width, height) = box(v);
            var now = drawn(width, height);
            if (before is { } was)
            {
                Assert.True((was.Parts & ~now.Parts) == 0, $"{width}x{height}: parts {now.Parts:b} after {was.Parts:b}");
                Assert.True(now.Look >= was.Look, $"{width}x{height}: look {now.Look} after {was.Look}");
                Assert.True(now.Look != was.Look || now.Size >= was.Size * (0.999 - slack), $"{width}x{height}: {now.Size:0.###} after {was.Size:0.###}");
            }

            before = now;
        }
    }
}
