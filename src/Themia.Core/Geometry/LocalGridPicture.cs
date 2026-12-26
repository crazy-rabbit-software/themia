namespace Themia.Core.Geometry;

/// <summary>
/// [S-24304] The local grid's lines round one target as a small picture: the box and the fade round it and no more, in device
/// pixels, each line at its place's strength (<see cref="LocalGrid.Levels"/>). A screen's lines in ten layers, clipped to the
/// same rectangles, held ten pictures of the whole screen on the graphics card from the first move on.
/// </summary>
public sealed class LocalGridPicture
{
    private readonly ScreenMetrics _screen;
    private readonly double _scale;
    private readonly int _line;
    private readonly int[] _columns;
    private readonly int[] _rows;

    /// <summary>The lines of <paramref name="screen"/> (DIPs) at <paramref name="scale"/> physical pixels per DIP.</summary>
    public LocalGridPicture(ScreenMetrics screen, double scale)
    {
        _screen = screen;
        _scale = scale > 0 && double.IsFinite(scale) ? scale : 1;
        _line = GridGeometry.LineWidthsPx(_scale).Minor;
        var (columns, rows) = GridGeometry.GridDims(screen);

        // [S-19622] On the pixel a card's edge on that line is painted on.
        _columns = [.. Enumerable.Range(0, columns + 1).Select(c => LineStrip.FirstPixel(GridGeometry.LinePixel(c, true, screen, _scale), _scale, _line))];
        _rows = [.. Enumerable.Range(0, rows + 1).Select(r => LineStrip.FirstPixel(GridGeometry.LinePixel(r, false, screen, _scale), _scale, _line))];
    }

    /// <summary>Whether these are the lines of <paramref name="screen"/> at <paramref name="scale"/>.</summary>
    public bool Is(ScreenMetrics screen, double scale)
        => screen.Width == _screen.Width && screen.Height == _screen.Height && GridGeometry.GridDims(screen) == GridGeometry.GridDims(_screen)
            && _scale == (scale > 0 && double.IsFinite(scale) ? scale : 1);

    /// <summary>Where the picture for <paramref name="target"/> stands on the screen, in device pixels; a box of the same size has one of the same size wherever it is. Empty for none.</summary>
    public (int X, int Y, int Width, int Height) Box(FracRect target)
        => LocalGrid.Levels(target, _screen) is { Count: > 0 } levels ? Box(levels) : default;

    private (int X, int Y, int Width, int Height) Box(IReadOnlyList<GridLevel> levels)
    {
        // The first level reaches farthest; a pixel more, for wherever in a pixel it starts. Rounded first: the last digit of a sum is no pixel.
        var region = levels[0].Region;
        static int Up(double value) => (int)Math.Ceiling(Math.Round(value, 3));
        return ((int)Math.Floor(Math.Round(region.X * _scale, 3)), (int)Math.Floor(Math.Round(region.Y * _scale, 3)), Up(region.Width * _scale) + 1, Up(region.Height * _scale) + 1);
    }

    /// <summary>
    /// How strongly a line of a colour of <paramref name="alpha"/> (0 to 1) is drawn at each step, 0 (nothing) to <see cref="LocalGrid.Steps"/>:
    /// what the levels make over one another.
    /// </summary>
    public static double[] Strengths(double alpha)
    {
        var strengths = new double[LocalGrid.Steps + 1];
        var (under, clear) = (0.0, 1.0);
        for (var k = 1; k <= LocalGrid.Steps; k++)
        {
            var wanted = LocalGrid.PeakOpacity * k / LocalGrid.Steps;
            clear *= 1 - (alpha * (1 - ((1 - wanted) / (1 - under))));
            under = wanted;
            strengths[k] = 1 - clear;
        }

        return strengths;
    }

    /// <summary>
    /// Draw the lines round <paramref name="target"/> into <paramref name="pixels"/>, row by row in the size <see cref="Box(FracRect)"/> says,
    /// a line at step k as <paramref name="colours"/>[k]; everything else is made clear.
    /// </summary>
    public void Draw(FracRect target, Span<uint> pixels, ReadOnlySpan<uint> colours)
    {
        var levels = LocalGrid.Levels(target, _screen);
        if (levels.Count == 0)
        {
            return;
        }

        var (left, top, width, height) = Box(levels);
        pixels[..(width * height)].Clear();
        var across = Steps(left, width, levels, static r => (r.X, r.X + r.Width), _screen.Width);
        var down = Steps(top, height, levels, static r => (r.Y, r.Y + r.Height), _screen.Height);
        var upright = LineStrip.Covered(width, _columns.Select(c => c - left), _line);
        var level = LineStrip.Covered(height, _rows.Select(r => r - top), _line);
        var columns = Enumerable.Range(0, width).Where(x => upright[x] && across[x] > 0).ToArray();
        for (var y = 0; y < height; y++)
        {
            if (down[y] == 0)
            {
                continue;
            }

            var row = pixels.Slice(y * width, width);
            if (level[y])
            {
                for (var x = 0; x < width; x++)
                {
                    row[x] = colours[Math.Min(across[x], down[y])];
                }
            }
            else
            {
                foreach (var x in columns)
                {
                    row[x] = colours[Math.Min(across[x], down[y])];
                }
            }
        }
    }

    /// <summary>The step of each pixel along one axis: how many of the levels, one in the other, its middle is in; 0 past the screen's edge, where no line runs.</summary>
    private int[] Steps(int from, int length, IReadOnlyList<GridLevel> levels, Func<DipRect, (double From, double To)> along, double end)
    {
        var steps = new int[length];
        for (var i = 0; i < length; i++)
        {
            var at = (from + i + 0.5) / _scale;
            if (at < 0 || at > end)
            {
                continue;
            }

            foreach (var level in levels)
            {
                var (start, stop) = along(level.Region);
                if (at >= start && at <= stop)
                {
                    steps[i]++;
                }
            }
        }

        return steps;
    }
}
