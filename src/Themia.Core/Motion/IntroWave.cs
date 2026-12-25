using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Motion;

/// <summary>[S-23510] The corner of the screen an intro's wave starts from.</summary>
public enum WaveFrom
{
    TopLeft,
    TopRight,
}

/// <summary>
/// [S-23510] One widget in an intro's wave: when it starts (<see cref="Start"/>, a share of the wave's way over the screen, 0 for the
/// first) and the box it moves about (<see cref="Body"/>: its own cell, or the frame of the joined cards it is one sheet with).
/// </summary>
public readonly record struct WavePart(double Start, DipRect Body);

/// <summary>
/// [S-23510]..[S-23512] The wave an intro runs over the screen (owner, 2026-12-24: "for the animations like scale or flip, it should
/// animated it staggered in a wave pattern over the screen, not all at the same time"): a front that leaves one corner and crosses the
/// screen at one speed, each widget starting as it passes the widget's middle. Where a widget stands decides when it moves, never its
/// place in the drawing order, so neighbours follow each other.
/// </summary>
public static class IntroWave
{
    /// <summary>How much of the front's way is across the screen; the rest is down it, so a row ripples and columns lean.</summary>
    private const double Across = 0.7;

    /// <summary>
    /// [S-23511] The most of the wave's way one joined sheet may span and still move as one. A sheet that covers most of the screen
    /// ripples card by card: moved as one, the whole screen would go at the same time.
    /// </summary>
    public const double BodySpan = 0.5;

    /// <summary>
    /// [S-23510] Where the wave comes from: the side of the view it leads to in the view bar (a later view from the right, an earlier
    /// one from the left, the other way round where the language reads right to left); any other intro from where reading starts.
    /// </summary>
    public static WaveFrom From(IntroMode mode, int wasIndex, int nowIndex, bool rightToLeft)
    {
        var later = mode == IntroMode.Transition && wasIndex >= 0 && nowIndex > wasIndex;
        return later != rightToLeft ? WaveFrom.TopRight : WaveFrom.TopLeft;
    }

    /// <summary>
    /// The wave over <paramref name="cells"/> (the widgets' cells on a screen of <paramref name="width"/> × <paramref name="height"/>).
    /// <paramref name="joins"/> says which take part in joins (<see cref="CardJoins.Joins"/>) and <paramref name="holders"/> which
    /// widget holds each one (a fence its icons; -1: none): cards that meet, and what a holder holds, move as one body.
    /// </summary>
    public static WavePart[] Of(
        IReadOnlyList<DipRect> cells,
        IReadOnlyList<bool> joins,
        IReadOnlyList<int> holders,
        double width,
        double height,
        double rasterScale,
        WaveFrom from)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(joins);
        ArgumentNullException.ThrowIfNull(holders);
        if (joins.Count != cells.Count || holders.Count != cells.Count)
        {
            throw new ArgumentException("one join and one holder per cell");
        }

        double Way(DipRect box)
        {
            var x = width > 0 ? Math.Clamp((box.X + (box.Width / 2)) / width, 0, 1) : 0;
            var y = height > 0 ? Math.Clamp((box.Y + (box.Height / 2)) / height, 0, 1) : 0;
            return (Across * (from == WaveFrom.TopRight ? 1 - x : x)) + ((1 - Across) * y);
        }

        var parts = new WavePart[cells.Count];
        foreach (var body in Bodies(cells, joins, holders, rasterScale))
        {
            var ways = body.ConvertAll(i => Way(cells[i]));
            var one = ways.Max() - ways.Min() <= BodySpan;
            var frame = one ? CardJoins.Frame(body.Select(i => cells[i])) : null;
            foreach (var i in body)
            {
                var box = frame ?? cells[i];
                parts[i] = new WavePart(Way(box), box);
            }
        }

        // The first widget starts at once: a view with nothing by the wave's corner does not wait for the front to reach it.
        var first = parts.Length == 0 ? 0 : parts.Min(p => p.Start);
        return [.. parts.Select(p => p with { Start = p.Start - first })];
    }

    /// <summary>The bodies: every cell in exactly one, by its lowest index.</summary>
    private static List<List<int>> Bodies(IReadOnlyList<DipRect> cells, IReadOnlyList<bool> joins, IReadOnlyList<int> holders, double rasterScale)
    {
        var root = Enumerable.Range(0, cells.Count).ToArray();
        int Root(int i)
        {
            while (root[i] != i)
            {
                i = root[i] = root[root[i]];
            }

            return i;
        }

        void Tie(int a, int b)
        {
            var (x, y) = (Root(a), Root(b));
            root[Math.Max(x, y)] = Math.Min(x, y);
        }

        for (var i = 0; i < cells.Count; i++)
        {
            if (holders[i] >= 0 && holders[i] < cells.Count)
            {
                Tie(i, holders[i]);
            }

            for (var j = i + 1; joins[i] && j < cells.Count; j++)
            {
                if (joins[j] && CardJoins.Meeting(cells[i], cells[j], rasterScale) is not null)
                {
                    Tie(i, j);
                }
            }
        }

        return [.. Enumerable.Range(0, cells.Count).GroupBy(Root).Select(g => g.ToList())];
    }
}
