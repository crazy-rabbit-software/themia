using Themia.Core.Desktop;
using Themia.Core.Widgets;

namespace Themia.Core.Geometry;

/// <summary>[S-20891] A screen an arrangement is made on or shown on: its grid and the whole cells of it that are visible, from its first (<see cref="ScreenMetrics.GridArea"/>).</summary>
public readonly record struct ScaleScreen(GridSpace Grid, GridSpace Area)
{
    /// <summary><paramref name="screen"/>'s grid and its visible area on it.</summary>
    public static ScaleScreen Of(ScreenMetrics screen)
    {
        var grid = GridGeometry.GridDims(screen);
        var area = screen.GridArea;
        return new ScaleScreen(grid, new GridSpace(Math.Clamp(grid.Col(area.Right), 1, Math.Max(1, grid.Cols)), Math.Clamp(grid.Row(area.Bottom), 1, Math.Max(1, grid.Rows))));
    }

    /// <summary>The screen in DIPs, its area the one allowed.</summary>
    public ScreenMetrics Metrics
        => new(Grid.Cols * GridGeometry.CellDip, Grid.Rows * GridGeometry.CellDip) { Allowed = new FracRect(0, 0, Grid.X(Area.Cols), Grid.Y(Area.Rows)) };

    internal ScaleAxis Across => new(Grid.Cols, Area.Cols);

    internal ScaleAxis Down => new(Grid.Rows, Area.Rows);
}

/// <summary>
/// [S-20891] A widget as the scale takes it: the box it stands in, in whole cells of the screen it was made on, the least
/// cells it is given, and what holds its size: an icon keeps it, a rolled-up head its height.
/// </summary>
public readonly record struct ScaleItem(CellBox Box, int LeastW, int LeastH)
{
    public bool Icon { get; init; }

    public bool KeepsHeight { get; init; }
}

/// <summary>
/// [S-20902] The boxes last scaled for one display and what they came from: asked for the same again, they are the answer, so a
/// setting changed or a card drawn again scales nothing.
/// </summary>
public sealed class ScaleSolution
{
    private (ScaleItem[] Items, ScaleScreen From, ScaleScreen To, CellBox[] Boxes)? _last;

    /// <summary>How often it was worked out.</summary>
    internal int Solved { get; private set; }

    /// <summary><see cref="ArrangementScale.Boxes"/>, worked out where an item or a screen is another than the last time.</summary>
    public IReadOnlyList<CellBox> Boxes(IReadOnlyList<ScaleItem> items, ScaleScreen from, ScaleScreen to)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (_last is { } last && last.From == from && last.To == to && last.Items.AsSpan().SequenceEqual([.. items]))
        {
            return last.Boxes;
        }

        Solved++;
        CellBox[] boxes = [.. ArrangementScale.Boxes(items, from, to)];
        _last = ([.. items], from, to, boxes);
        return boxes;
    }
}

/// <summary>
/// [S-20891] [S-20892] An arrangement made on one screen's grid put on another's, every box on whole cells there: each axis on
/// its own (<see cref="AxisScale"/>). Nothing is zoomed: a cell is 10 DIPs on every screen ([S-19621]), a widget gets more
/// or fewer of them. A desktop icon keeps its size and icons that stand together their places to each other. [S-20894] On a
/// screen too small for it all, the least sizes win over the gaps and then over the order: a widget keeps its least size
/// inside the screen and may lie over another; an icon with no room where it would stand takes the nearest free cells.
/// Pure and deterministic.
/// </summary>
public static class ArrangementScale
{
    /// <summary>How often an arrangement is laid again to part its icons from what came over them, at the most.</summary>
    private const int MostRounds = 4;

    /// <summary>[S-20891] The box of each of <paramref name="items"/> on <paramref name="to"/>; as they are where the two are one, grid and visible area.</summary>
    public static IReadOnlyList<CellBox> Boxes(IReadOnlyList<ScaleItem> items, ScaleScreen from, ScaleScreen to)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (from == to || items.Count == 0)
        {
            return [.. items.Select(i => i.Box)];
        }

        var block = Blocks(items);
        var (across, down) = Facing(items);
        var (touchDown, touchAcross) = Touching(items, across, down);
        var whole = Enumerable.Range(0, items.Count).Where(i => block[i] >= 0).GroupBy(i => block[i])
            .ToDictionary(g => g.Key, g => Around([.. g.Select(i => items[i].Box)]));
        CellBox Whole(int i) => block[i] >= 0 ? whole[block[i]] : items[i].Box;

        var boxes = new CellBox[items.Count];
        var said = (Across: across.ToHashSet(), Down: down.ToHashSet());
        for (var round = 0; round < MostRounds; round++)
        {
            var xs = AxisScale.Map([.. items.Select((i, n) => new AxisSpan(i.Box.X, i.Box.Right, i.LeastW, Block: block[n]))], across, touchAcross, from.Across, to.Across);
            var ys = AxisScale.Map([.. items.Select((i, n) => new AxisSpan(i.Box.Y, i.Box.Bottom, i.LeastH, i.KeepsHeight, block[n]))], down, touchDown, from.Down, to.Down);
            for (var i = 0; i < boxes.Length; i++)
            {
                var (x, w) = Held(items[i], items[i].LeastW, items[i].Box.W, xs[i], to.Across);
                var (y, h) = Held(items[i], items[i].LeastH, items[i].Box.H, ys[i], to.Down);
                boxes[i] = new CellBox(x, y, w, h);
            }

            // An icon keeps its size where the rest shrinks: what came over one is told to stay beside it, and all laid again.
            if (!PartIcons(items, boxes, Whole, across, down, said))
            {
                break;
            }
        }

        SettleIcons(items, boxes, to);
        return boxes;
    }

    /// <summary>[S-20894] A card the screen had no cells for: its least size, inside the screen.</summary>
    private static (int At, int Size) Held(ScaleItem item, int least, int was, AxisSpan span, ScaleAxis axis)
    {
        var size = Math.Max(span.Size, Math.Max(1, Math.Min(least, was)));
        return item.Icon || size == span.Size ? (span.Start, span.Size) : (Math.Max(0, Math.Min(span.Start, axis.Area - size)), size);
    }

    /// <summary>Which block each icon is of (icons standing within half a box of one another), -1 for every other widget.</summary>
    private static int[] Blocks(IReadOnlyList<ScaleItem> items)
    {
        var block = Enumerable.Repeat(-1, items.Count).ToArray();
        var next = 0;
        var waiting = new Stack<int>();
        for (var i = 0; i < items.Count; i++)
        {
            if (!items[i].Icon || block[i] >= 0)
            {
                continue;
            }

            block[i] = next;
            waiting.Push(i);
            while (waiting.TryPop(out var at))
            {
                var a = items[at].Box;
                for (var j = 0; j < items.Count; j++)
                {
                    var b = items[j].Box;
                    if (items[j].Icon && block[j] < 0 && Near(a.X, a.Right, b.X, b.Right, a.W) && Near(a.Y, a.Bottom, b.Y, b.Bottom, a.H))
                    {
                        block[j] = next;
                        waiting.Push(j);
                    }
                }
            }

            next++;
        }

        return block;

        static bool Near(int a0, int a1, int b0, int b1, int box) => 2 * (b0 - a1) < box && 2 * (a0 - b1) < box;
    }

    /// <summary>The cards that stand one after the other on each axis: those that share lines on the other axis, so face each other.</summary>
    private static (List<AxisPair> Across, List<AxisPair> Down) Facing(IReadOnlyList<ScaleItem> items)
    {
        var (across, down) = (new List<AxisPair>(), new List<AxisPair>());
        for (var i = 0; i < items.Count; i++)
        {
            for (var j = i + 1; j < items.Count; j++)
            {
                if (items[i].Icon || items[j].Icon)
                {
                    continue;
                }

                var (a, b) = (items[i].Box, items[j].Box);
                switch (Order(i, j, a.X, a.Right, b.X, b.Right), Order(i, j, a.Y, a.Bottom, b.Y, b.Bottom))
                {
                    case ({ } beside, null):
                        across.Add(beside);
                        break;
                    case (null, { } under):
                        down.Add(under);
                        break;
                }
            }
        }

        return (across, down);
    }

    /// <summary>[S-20892] The cards that touch side by side (they share an edge down the screen) and one over the other (an edge across it).</summary>
    private static (List<AxisPair> Down, List<AxisPair> Across) Touching(IReadOnlyList<ScaleItem> items, List<AxisPair> across, List<AxisPair> down)
        => ([.. across.Where(p => items[p.A].Box.Right == items[p.B].Box.X)], [.. down.Where(p => items[p.A].Box.Bottom == items[p.B].Box.Y)]);

    /// <summary>
    /// Each icon and widget (or icon of another block) that came to overlap and did not before, told to stand one after the
    /// other: on the axis they did, on both that on which the icon's whole block and the widget were farther apart (a card
    /// beside a column of icons is beside every one of them). Whether there was one not told yet.
    /// </summary>
    private static bool PartIcons(IReadOnlyList<ScaleItem> items, CellBox[] boxes, Func<int, CellBox> whole, List<AxisPair> across, List<AxisPair> down, (HashSet<AxisPair> Across, HashSet<AxisPair> Down) said)
    {
        var told = false;
        for (var i = 0; i < items.Count; i++)
        {
            for (var j = i + 1; j < items.Count; j++)
            {
                var (a, b) = (items[i].Box, items[j].Box);
                if (!(items[i].Icon || items[j].Icon) || !boxes[i].Overlaps(boxes[j]) || a.Overlaps(b))
                {
                    continue;
                }

                var (p, q) = (whole(i), whole(j));
                var x = Order(i, j, a.X, a.Right, b.X, b.Right);
                var y = Order(i, j, a.Y, a.Bottom, b.Y, b.Bottom);
                var beside = y is null || (x is not null && Room(p.X, p.Right, q.X, q.Right) >= Room(p.Y, p.Bottom, q.Y, q.Bottom));
                var (pair, on, known) = beside ? (x!.Value, across, said.Across) : (y!.Value, down, said.Down);
                if (known.Add(pair))
                {
                    on.Add(pair);
                    told = true;
                }
            }
        }

        return told;
    }

    /// <summary>Which of two spans stands before the other; null where they share cells.</summary>
    private static AxisPair? Order(int i, int j, int a0, int a1, int b0, int b1)
        => a1 <= b0 ? new AxisPair(i, j) : b1 <= a0 ? new AxisPair(j, i) : null;

    private static int Room(int a0, int a1, int b0, int b1) => Math.Max(b0 - a1, a0 - b1);

    private static CellBox Around(List<CellBox> boxes)
        => new(boxes.Min(b => b.X), boxes.Min(b => b.Y), boxes.Max(b => b.Right) - boxes.Min(b => b.X), boxes.Max(b => b.Bottom) - boxes.Min(b => b.Y));

    /// <summary>
    /// [S-20894] The icons that would leave the visible area or come over a widget or an icon they did not lie over: each on
    /// the nearest free cells, in reading order; with none free, inside the area where it is.
    /// </summary>
    private static void SettleIcons(IReadOnlyList<ScaleItem> items, CellBox[] boxes, ScaleScreen to)
    {
        var icons = Enumerable.Range(0, items.Count).Where(i => items[i].Icon).OrderBy(i => boxes[i].Y).ThenBy(i => boxes[i].X).ThenBy(i => i).ToList();
        var taken = Enumerable.Range(0, items.Count).Where(i => !items[i].Icon).ToList();
        var homeless = new List<int>();
        foreach (var i in icons)
        {
            var box = boxes[i];
            if (box.X >= 0 && box.Y >= 0 && box.Right <= to.Area.Cols && box.Bottom <= to.Area.Rows
                && !taken.Exists(t => boxes[t].Overlaps(box) && !items[t].Box.Overlaps(items[i].Box)))
            {
                taken.Add(i);
            }
            else
            {
                homeless.Add(i);
            }
        }

        if (homeless.Count == 0)
        {
            return;
        }

        var screen = to.Metrics;
        var occupied = Occupancy.Of([.. taken.Select(t => to.Grid.Frac(boxes[t]))], screen);
        var full = new HashSet<(int W, int H)>(); // the sizes with no free cells left: none comes free
        foreach (var i in homeless)
        {
            var box = to.Grid.Frac(boxes[i]);
            if (!full.Contains((boxes[i].W, boxes[i].H))
                && DesktopGrid.NearestFree((box.W, box.H), box.X, box.Y, occupied, screen) is { } free)
            {
                occupied.Add(free);
                boxes[i] = GridBoxes.Cells(free, to.Grid).Box;
            }
            else
            {
                full.Add((boxes[i].W, boxes[i].H));
                boxes[i] = boxes[i] with { X = Math.Max(0, Math.Min(boxes[i].X, to.Area.Cols - boxes[i].W)), Y = Math.Max(0, Math.Min(boxes[i].Y, to.Area.Rows - boxes[i].H)) };
            }
        }
    }
}
