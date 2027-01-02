using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-25101] The space the icon grid keeps between its icons, across and down alike: none beyond what an icon's box has, as Explorer, or whole tiles more.</summary>
public enum IconSpacing
{
    /// <summary>One tile between two icons.</summary>
    Normal,

    /// <summary>The icons' boxes side by side, as near as Explorer has them.</summary>
    Compact,

    /// <summary>Three tiles between two icons.</summary>
    Wide,
}

/// <summary>
/// [S-25100] Whether a view's free icons stand in the cells of an icon grid, as Explorer's do with Align icons to grid, how far
/// apart, and [S-25102] whether the cells are counted from the right edge (set with the switch, in a right-to-left language, so an
/// arrangement never turns over by itself).
/// </summary>
public readonly record struct IconGrid(bool On, IconSpacing Spacing = IconSpacing.Normal, bool FromRight = false)
{
    /// <summary>The tiles between two icons.</summary>
    public int Gap => Spacing switch
    {
        IconSpacing.Compact => 0,
        IconSpacing.Wide => 3,
        _ => 1,
    };
}

/// <summary>[S-24431] [S-25104] What a view's free icons are laid by: how they are drawn, which is their box, and the grid they stand in.</summary>
public readonly record struct IconLaw(DesktopLook Look, IconGrid Grid);

/// <summary>
/// [S-25101] The cells of the icon grid on one screen, in whole tiles of the one widget grid: each holds an icon's box
/// (<see cref="DesktopGrid.IconSize"/>) and the space to the next. A cell is known by its place in the order icons fill them: down
/// the first column, then the next ([S-25102]). The first stands in the work area's top corner, one tile in ([S-11888]). Pure.
/// </summary>
public readonly record struct IconCells(int Cols, int Rows, int W, int H, int StepX, int StepY, int X0, int Y0, bool FromRight, int Spare)
{
    /// <summary>The cells <paramref name="law"/> makes on <paramref name="screen"/>; null where its grid is off or the screen holds not one.</summary>
    public static IconCells? Of(IconLaw law, ScreenMetrics screen)
    {
        if (!law.Grid.On)
        {
            return null;
        }

        var size = DesktopGrid.IconSize(law.Look.Cell, screen);
        if (DesktopGrid.Range(size, screen) is not { } range)
        {
            return null;
        }

        var (w, h) = (GridSpace.Nearest(size.W * range.Cols), GridSpace.Nearest(size.H * range.Rows));
        var (stepX, stepY) = (w + law.Grid.Gap, h + law.Grid.Gap);
        return new IconCells(
            ((range.C1 - range.C0) / stepX) + 1, ((range.R1 - range.R0) / stepY) + 1,
            w, h, stepX, stepY,
            law.Grid.FromRight ? range.C1 : range.C0, range.R0, law.Grid.FromRight,
            range.C0 >= DesktopGrid.EdgeInset && range.R0 >= DesktopGrid.EdgeInset ? DesktopGrid.EdgeInset : 0);
    }

    /// <summary>The cells <paramref name="layout"/>'s view has on <paramref name="screen"/>; null where its icons stand free.</summary>
    public static IconCells? Of(Arrangement layout, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return Of(layout.View.IconLaw, screen);
    }

    /// <summary>How many there are.</summary>
    public int Count => Cols * Rows;

    /// <summary>The cell in column <paramref name="col"/> and row <paramref name="row"/>, or the nearest there is.</summary>
    public int Cell(int col, int row) => (Math.Clamp(col, 0, Cols - 1) * Rows) + Math.Clamp(row, 0, Rows - 1);

    /// <summary>The icon's box in <paramref name="cell"/>, in tiles.</summary>
    public CellBox Box(int cell)
    {
        var (col, row) = (cell / Rows, cell % Rows);
        return new CellBox(FromRight ? X0 - (col * StepX) : X0 + (col * StepX), Y0 + (row * StepY), W, H);
    }

    /// <summary>The cell nearest to <paramref name="box"/>, by the corners.</summary>
    public int Nearest(CellBox box)
        => Cell(Near(FromRight ? X0 - box.X : box.X - X0, StepX), Near(box.Y - Y0, StepY));

    /// <summary>The cell <paramref name="box"/> stands in exactly, or null.</summary>
    public int? On(CellBox box) => Nearest(box) is var cell && Box(cell) == box ? cell : null;

    /// <summary>[S-25103] Which cells <paramref name="widgets"/> touch: an icon can't be put there.</summary>
    public bool[] Touched(IEnumerable<CellBox> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        var touched = new bool[Count];
        foreach (var widget in widgets)
        {
            for (var cell = 0; cell < touched.Length; cell++)
            {
                touched[cell] |= Box(cell).Overlaps(widget);
            }
        }

        return touched;
    }

    /// <summary>[S-25102] The first free cell in the order they fill; null when none is.</summary>
    public int? First(Func<int, bool> free)
    {
        ArgumentNullException.ThrowIfNull(free);
        for (var cell = 0; cell < Count; cell++)
        {
            if (free(cell))
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>[S-25103] The free cell nearest to <paramref name="box"/> by the corners, of several the one further up, then further left; null when none is.</summary>
    public int? NearestFree(CellBox box, Func<int, bool> free)
    {
        ArgumentNullException.ThrowIfNull(free);
        (long Far, int Y, int X)? best = null;
        int? nearest = null;
        for (var cell = 0; cell < Count; cell++)
        {
            var at = Box(cell);
            long dx = at.X - box.X;
            long dy = at.Y - box.Y;
            var here = (Far: (dx * dx) + (dy * dy), at.Y, at.X);
            if ((best is not { } so || here.CompareTo(so) < 0) && free(cell))
            {
                (best, nearest) = (here, cell);
            }
        }

        return nearest;
    }

    /// <summary>
    /// [S-25103] Every icon of <paramref name="icons"/> in a cell of its own. One that stands in one stays, though a widget was put over it
    /// since; one that <paramref name="moved"/>, stands in none or in another's goes to the cell under it, or the free one nearest to
    /// it, those whose cell is free first, so several keep their arrangement. [S-25107] Those left when every cell is taken stand on the
    /// cells again (<see cref="Over"/>). What stands right already is not touched, so doing it twice is doing it once.
    /// </summary>
    public CellBox[] Keep(IReadOnlyList<CellBox> icons, Func<int, bool> moved, IReadOnlyList<bool> touched)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(moved);
        ArgumentNullException.ThrowIfNull(touched);
        var result = icons.ToArray();
        var taken = new bool[Count];
        var loose = new List<int>();
        for (var i = 0; i < result.Length; i++)
        {
            if (!moved(i) && On(result[i]) is { } cell && !taken[cell])
            {
                taken[cell] = true;
            }
            else
            {
                loose.Add(i);
            }
        }

        bool Free(int cell) => !taken[cell] && !touched[cell];
        var cells = this;
        void Put(int i, int cell)
        {
            taken[cell] = true;
            result[i] = cells.Box(cell);
        }

        // Those let go together in their order, each over a free cell before any that has to look for one.
        var seeking = new List<int>();
        foreach (var i in loose.OrderBy(i => cells.Nearest(icons[i])).ThenBy(i => i))
        {
            if (Nearest(icons[i]) is var under && Free(under))
            {
                Put(i, under);
            }
            else
            {
                seeking.Add(i);
            }
        }

        var homeless = new List<int>();
        foreach (var i in seeking)
        {
            if (NearestFree(icons[i], Free) is { } cell)
            {
                Put(i, cell);
            }
            else
            {
                homeless.Add(i);
            }
        }

        Stack(result, homeless, touched);
        return result;
    }

    /// <summary>
    /// [S-25104] [S-25106] The icons of <paramref name="from"/>'s cells in these, which are more or fewer, or larger, in the same order down the columns (<see cref="Wanted"/>).
    /// An icon that finds its cell gone or
    /// taken goes on to the next one, and what follows it with it, and back from the end where that is reached. An icon that stood in no cell comes after the others.
    /// </summary>
    /// <param name="icons">The icons' boxes as they stood in <paramref name="from"/>.</param>
    /// <param name="touched">The cells here a widget touches.</param>
    /// <param name="stays">Whether an icon may stand in a cell though a widget touches it: one that stood under that widget.</param>
    public CellBox[] Flow(IconCells from, IReadOnlyList<CellBox> icons, IReadOnlyList<bool> touched, Func<int, int, bool>? stays = null)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(touched);
        var (w, h) = (W, H);
        var result = icons.Select(b => b with { W = w, H = h }).ToArray();
        var order = new List<(int Icon, int Cell)>(icons.Count);
        var homeless = new List<int>();
        for (var i = 0; i < icons.Count; i++)
        {
            if (from.On(icons[i]) is { } cell)
            {
                order.Add((i, cell));
            }
            else
            {
                homeless.Add(i);
            }
        }

        order.Sort((a, b) => a.Cell != b.Cell ? a.Cell.CompareTo(b.Cell) : a.Icon.CompareTo(b.Icon));
        var wanted = Wanted(from, [.. order.Select(o => o.Cell)]);
        bool Open(int k, int cell) => !touched[cell] || (cell == wanted[k] && stays?.Invoke(order[k].Icon, cell) == true);

        // More than there are cells: the last of the order have none.
        var room = touched.Count(t => !t);
        var count = Math.Min(order.Count, room);
        homeless.InsertRange(0, order.Skip(count).Select(o => o.Icon));

        var at = new int[count];
        var next = 0;
        for (var k = 0; k < count; k++)
        {
            var cell = Math.Max(wanted[k], next);
            while (cell < Count && !Open(k, cell))
            {
                cell++;
            }

            at[k] = cell;
            next = cell + 1;
        }

        var end = Count;
        for (var k = count - 1; k >= 0 && at[k] >= end; k--)
        {
            var cell = end - 1;
            while (cell >= 0 && !Open(k, cell))
            {
                cell--;
            }

            at[k] = cell;
            end = Math.Max(0, cell);
        }

        for (var k = 0; k < count; k++)
        {
            if (at[k] >= 0)
            {
                result[order[k].Icon] = Box(at[k]);
            }
            else
            {
                homeless.Add(order[k].Icon);
            }
        }

        if (homeless.Count > 0)
        {
            // What came out of the cells there may have a cell here.
            var taken = at.Where(c => c >= 0).ToHashSet();
            var left = new List<int>();
            foreach (var i in homeless)
            {
                if (First(cell => !touched[cell] && !taken.Contains(cell)) is { } cell)
                {
                    taken.Add(cell);
                    result[i] = Box(cell);
                }
                else
                {
                    left.Add(i);
                }
            }

            Stack(result, left, touched);
        }

        return result;
    }

    /// <summary>
    /// The cell here each of <paramref name="cells"/> of <paramref name="from"/> would like, in their order: columns that stand together move as one, and
    /// so do icons below each other, each run by its share of the room beside it, so an arrangement is about where it was seen. Those of one column stay
    /// in it while it has room.
    /// </summary>
    private int[] Wanted(IconCells from, IReadOnlyList<int> cells)
    {
        var (cols, rows) = (new int[cells.Count], new int[cells.Count]);
        for (var first = 0; first < cells.Count;)
        {
            var last = Run(cells, first, (a, b) => (b / from.Rows) - (a / from.Rows) <= 1);
            var (left, right) = (cells[first] / from.Rows, cells[last] / from.Rows);
            for (var k = first; k <= last; k++)
            {
                var col = cells[k] / from.Rows;
                cols[k] = Spread(left, right, from.Cols, Cols) + col - left;
            }

            first = last + 1;
        }

        for (var first = 0; first < cells.Count;)
        {
            var last = Run(cells, first, (a, b) => b - a <= 1 && a / from.Rows == b / from.Rows);
            var (top, bottom) = (cells[first] % from.Rows, cells[last] % from.Rows);
            for (var k = first; k <= last; k++)
            {
                var row = cells[k] % from.Rows;
                rows[k] = Spread(top, bottom, from.Rows, Rows) + row - top;
            }

            first = last + 1;
        }

        // Those of one column, each below the one before, and up again from its foot; more than it has rows go on into the next.
        for (var first = 0; first < cells.Count;)
        {
            var last = first;
            while (last + 1 < cells.Count && cols[last + 1] == cols[first])
            {
                last++;
                rows[last] = Math.Max(rows[last], rows[last - 1] + 1);
            }

            var foot = Math.Max(Rows, last - first + 1);
            for (var k = last; k >= first && rows[k] >= foot; k--)
            {
                rows[k] = --foot;
            }

            first = last + 1;
        }

        var wanted = new int[cells.Count];
        for (var k = 0; k < wanted.Length; k++)
        {
            wanted[k] = Math.Min((cols[k] * Rows) + rows[k], Count - 1);
        }

        return wanted;
    }

    /// <summary>The last of the run from <paramref name="first"/> whose neighbours are <paramref name="joined"/>.</summary>
    private static int Run(IReadOnlyList<int> cells, int first, Func<int, int, bool> joined)
    {
        var last = first;
        while (last + 1 < cells.Count && joined(cells[last], cells[last + 1]))
        {
            last++;
        }

        return last;
    }

    /// <summary>Where a run from <paramref name="first"/> to <paramref name="last"/> of <paramref name="was"/> begins among <paramref name="now"/>: its share of the room beside it.</summary>
    private static int Spread(int first, int last, int was, int now)
    {
        var (before, beside) = (was - (last - first + 1), now - (last - first + 1));
        return before <= 0 || beside <= 0 ? 0 : GridSpace.Nearest(first * beside / (double)before);
    }

    /// <summary>[S-25106] The cell of <paramref name="from"/> that an icon standing alone in <paramref name="cell"/> here comes from, or the nearest to it.</summary>
    public int Back(IconCells from, int cell)
    {
        var (col, row) = (cell / Rows, cell % Rows);
        return from.Cell(Of(col, from.Cols, Cols), Of(row, from.Rows, Rows));

        static int Of(int at, int was, int now)
            => now <= 1 ? 0 : GridSpace.Nearest(at * (was - 1) / (double)(now - 1));
    }

    /// <summary>[S-25107] The icons <paramref name="homeless"/>, for which there is no cell, over those that have one: one that stands so already stays.</summary>
    private void Stack(CellBox[] result, IReadOnlyList<int> homeless, IReadOnlyList<bool> touched)
    {
        if (homeless.Count == 0)
        {
            return;
        }

        var open = Enumerable.Range(0, Count).Where(c => !touched[c]).ToList();
        var on = open.Count > 0 ? open : [.. Enumerable.Range(0, Count)];
        var cells = this;
        var spots = Enumerable.Range(0, homeless.Count).Select(n => cells.Over(on, n)).ToList();
        var left = new List<int>();
        foreach (var i in homeless)
        {
            if (!spots.Remove(result[i]))
            {
                left.Add(i);
            }
        }

        for (var n = 0; n < left.Count; n++)
        {
            result[left[n]] = spots[n];
        }
    }

    /// <summary>
    /// [S-25107] Where the <paramref name="n"/>th icon without a cell stands: on the last cell, the next on the one before, each a tile further in than
    /// the icon under it, so a strip of both is seen and takes a click; over again where there are more yet.
    /// </summary>
    private CellBox Over(IReadOnlyList<int> on, int n)
    {
        var box = Box(on[on.Count - 1 - (n % on.Count)]);
        var (x, y) = ((n / on.Count) % 3) switch
        {
            0 => (Spare, Spare),
            1 => (Spare, 0),
            _ => (0, Spare),
        };

        return box with { X = box.X + (FromRight ? -x : x), Y = box.Y + y };
    }

    /// <summary>How many steps of <paramref name="step"/> are nearest to <paramref name="tiles"/>, half a step the next.</summary>
    private static int Near(int tiles, int step) => (int)Math.Floor((tiles / (double)step) + 0.5);
}
