namespace Themia.Core.Widgets;

/// <summary>[S-20707] One level of a face that only grows: with it a further part is drawn.</summary>
/// <param name="Size">The size its main part (a value, a glyph) can have in a box of that width and height; 0: it does not fit.</param>
/// <param name="Least">The least size that part is drawn at for the level to come in.</param>
/// <param name="Share">The least share of the size it has in the same box without the level.</param>
public sealed record GrowingLevel(Func<double, double, double> Size, double Least, double Share);

/// <summary>
/// [S-20707] The levels of a face for a box, so that a larger box never says less (WR-156, WR-157). <see cref="FormFit"/> picks the
/// richest legible form box by box, and a part then comes back at the first box it fits, paid for by the value. Here a level is
/// drawn from stated corners on: the least boxes, over a few heights, where it costs the main part at most its share; every box at
/// least as wide and as tall as one of them has the level too, so a part never leaves again. And the main part under a level is
/// never larger than it is in the first box over it that has the level, so it never shrinks when the part arrives. Both hold
/// by construction, for any measures. Pure.
/// </summary>
public sealed class GrowingFit
{
    private static readonly double[] Heights = [20, 30, 40, 50, 60, 70, 80, 90, 100, 120, 160, 200, 300];
    private static readonly double[] Widths = [20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150, 160, 180, 200, 240, 300, 400, 600];

    private readonly IReadOnlyList<GrowingLevel> _levels;
    private readonly List<(double Width, double Height)>[] _corners;
    private readonly Dictionary<(double, double), double> _known = [];
    private readonly Lock _lock = new();

    /// <param name="levels">The levels, the plainest first; the first is in every box.</param>
    /// <param name="always">Boxes that have every level that fits in them at all (those just over a natural card that shows them).</param>
    public GrowingFit(IReadOnlyList<GrowingLevel> levels, IReadOnlyList<(double Width, double Height)>? always = null)
    {
        ArgumentNullException.ThrowIfNull(levels);
        ArgumentOutOfRangeException.ThrowIfZero(levels.Count);
        _levels = levels;
        _corners = new List<(double, double)>[levels.Count];
        _corners[0] = [(0, 0)];
        for (var level = 1; level < levels.Count; level++)
        {
            _corners[level] = Corners(level, always ?? []);
        }
    }

    /// <summary>The level of a box and the size of its main part there.</summary>
    public (int Level, double Size) Fit(double width, double height)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        lock (_lock)
        {
            if (_known.Count > 4096)
            {
                _known.Clear();
            }

            return (LevelOf(width, height), SizeOf(width, height));
        }
    }

    private List<(double Width, double Height)> Corners(int level, IReadOnlyList<(double Width, double Height)> always)
    {
        var (at, under) = (_levels[level], _levels[level - 1]);
        var found = always.Where(box => at.Size(box.Width, box.Height) >= ScaleFloor.Text - LayoutMath.Tolerance).ToList();
        foreach (var height in Heights)
        {
            foreach (var width in Widths)
            {
                if (found.Any(c => c.Width <= width && c.Height <= height))
                {
                    break;
                }

                var size = at.Size(width, height);
                if (size > 0 && size >= at.Least && size >= at.Share * under.Size(width, height))
                {
                    found.Add((width, height));
                    break;
                }
            }
        }

        return found;
    }

    private static bool Holds((double Width, double Height) corner, double width, double height)
        => corner.Width <= width + LayoutMath.Tolerance && corner.Height <= height + LayoutMath.Tolerance;

    private int LevelOf(double width, double height)
    {
        for (var level = _levels.Count - 1; level > 0; level--)
        {
            if (_corners[level].Exists(c => Holds(c, width, height)))
            {
                return level;
            }
        }

        return 0;
    }

    private double SizeOf(double width, double height)
    {
        if (_known.TryGetValue((width, height), out var known))
        {
            return known;
        }

        var level = LevelOf(width, height);
        var size = _levels[level].Size(width, height);
        for (var over = level + 1; over < _levels.Count; over++)
        {
            foreach (var corner in _corners[over])
            {
                size = Math.Min(size, SizeOf(Math.Max(width, corner.Width), Math.Max(height, corner.Height)));
            }
        }

        return _known[(width, height)] = size;
    }

    /// <summary>The largest size at which <paramref name="fits"/> holds; it holds for every smaller one.</summary>
    public static double Largest(Func<double, bool> fits, double most)
    {
        ArgumentNullException.ThrowIfNull(fits);
        var (low, high) = (0.0, Math.Max(0, most));
        for (var i = 0; i < 18; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = fits(middle) ? (middle, high) : (low, middle);
        }

        return low;
    }
}
