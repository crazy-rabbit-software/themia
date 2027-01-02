using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-11875] [S-11876] Desktop icons placed as widgets are (owner, 2026-11-15: "the desktop icons should
/// follow the same behaviour, they dont have to follow how windows does it anymore"): on the one widget
/// grid ([S-06]), each icon a whole number of its cells, and every rule that puts an icon somewhere the
/// widget grid's. Where a view has its icon grid on ([S-25100]), they take the cells of it
/// (<see cref="IconCells"/>) instead of any spot. Pure; fractions of the display.
/// <list type="bullet">
/// <item><see cref="IconSize"/>: Explorer's cell at the icon size in force (<see cref="DesktopCell.Grid"/>)
/// plus the gap round every card, rounded <b>up</b> to whole cells on each axis, as any widget's sizing is
/// (<see cref="SizeFit.Limits(WidgetSizing, ScreenMetrics, double, double)"/>: an icon is drawn at scale 1).</item>
/// <item><see cref="FirstFree"/>: the first spot on the grid, in reading order (rows from the work area's
/// top, each from its left), where an icon's box overlaps no widget and no icon: where a new icon with
/// nowhere asked for arrives, and the order Auto arrange and Sort by pack in.</item>
/// <item><see cref="Arrive"/> at a point (a drop, a paste at the click): the icon's box centred on the
/// point, snapped to the grid, or the free spot nearest to it when that one is taken.</item>
/// <item>A drag of icons on the desktop is the widgets' move ([S-2008], [S-1584]); one dropped back on
/// the desktop from outside lands by <see cref="Drop"/>, the block's move. Neither looks for room: icons
/// and widgets may overlap there, as widgets do.</item>
/// </list>
/// </summary>
public static class DesktopGrid
{
    /// <summary>
    /// [S-11875] An icon's box on <paramref name="screen"/> as fractions: <paramref name="cell"/> (the icon's
    /// cell in DIPs) rounded up to whole grid cells on each axis. Falls back to
    /// the cell itself on an unusable screen.
    /// </summary>
    public static (double W, double H) IconSize(SizeDip cell, ScreenMetrics screen)
    {
        if (!screen.IsUsable)
        {
            return (cell.Width, cell.Height);
        }

        return SizeFit.Limits(WidgetSizing.Fixed(cell), screen, 1) is { } limits
            ? (limits.Width.Min, limits.Height.Min)
            : (cell.Width / screen.Width, cell.Height / screen.Height);
    }

    /// <summary>Whether <paramref name="rect"/> overlaps none of <paramref name="occupied"/> (edges that only touch do not overlap).</summary>
    public static bool Free(FracRect rect, IReadOnlyList<FracRect> occupied)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        return Blocker(rect, occupied) is null;
    }

    /// <summary>The widgets of <paramref name="layout"/> as the room they take (a rolled-up fence its title rows, <see cref="FenceCells.Standing(WidgetInstance, GridSpace)"/>), leaving out <paramref name="except"/>.</summary>
    public static List<FracRect> Occupied(Arrangement layout, IReadOnlySet<string>? except = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return [.. layout.Widgets.Where(w => except is null || !except.Contains(w.Id)).Select(w => FenceCells.Standing(w, layout.Grid))];
    }

    /// <summary>
    /// [S-11876] The first free spot for a box of <paramref name="size"/> in reading order: grid rows from the
    /// allowed area's top, each from its left, the box whole inside the area. Null when none is free.
    /// </summary>
    public static FracRect? FirstFree((double W, double H) size, IReadOnlyList<FracRect> occupied, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        return Range(size, screen) is null ? null : FirstFree(size, Occupancy.Of(occupied, screen), screen);
    }

    /// <summary>[S-15667] <see cref="FirstFree(ValueTuple{double, double}, IReadOnlyList{FracRect}, ScreenMetrics)"/> over the room already looked up by cell.</summary>
    public static FracRect? FirstFree((double W, double H) size, Occupancy occupied, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        if (Range(size, screen) is not { } range)
        {
            return null;
        }

        var (c0, c1, r0, r1, cols, rows) = range;

        for (var r = r0; r <= r1; r++)
        {
            var c = c0;
            while (c <= c1)
            {
                var rect = new FracRect((double)c / cols, (double)r / rows, size.W, size.H);
                if (occupied.Blocker(rect) is not { } blocker)
                {
                    return rect;
                }

                // Past the widget in the way: the next line at or after its right edge.
                c = Math.Max(c + 1, GridSpace.Up(blocker.Right * cols));
            }
        }

        return null;
    }

    /// <summary>[S-24801] The last spot in reading order, free or not: where icons stand over each other once a desktop is full.</summary>
    public static FracRect LastSpot((double W, double H) size, ScreenMetrics screen)
        => Range(size, screen) is var (_, c1, _, r1, cols, rows)
            ? new FracRect((double)c1 / cols, (double)r1 / rows, size.W, size.H)
            : new FracRect(0, 0, size.W, size.H);

    /// <summary>
    /// [S-11876] The free spot for a box of <paramref name="size"/> nearest to the corner
    /// (<paramref name="x"/>, <paramref name="y"/>): that corner on its nearest grid line when the box is free
    /// there, else the free spot whose corner is the fewest cells away (among equals the one further up, then
    /// further left, so the answer never depends on the order things were asked in). Null when none is free.
    /// </summary>
    public static FracRect? NearestFree((double W, double H) size, double x, double y, IReadOnlyList<FracRect> occupied, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        return Range(size, screen) is null ? null : NearestFree(size, x, y, Occupancy.Of(occupied, screen), screen);
    }

    /// <summary>
    /// [S-15667] <see cref="NearestFree(ValueTuple{double, double}, double, double, IReadOnlyList{FracRect}, ScreenMetrics)"/>
    /// over the room already looked up by cell: each spot asks the cells its box covers.
    /// </summary>
    public static FracRect? NearestFree((double W, double H) size, double x, double y, Occupancy occupied, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        if (Range(size, screen) is not { } range || !double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }

        var (c0, c1, r0, r1, cols, rows) = range;

        var wc = Math.Clamp(GridSpace.Nearest(x * cols), c0, c1);
        var wr = Math.Clamp(GridSpace.Nearest(y * rows), r0, r1);
        FracRect? best = null;
        var bestD = long.MaxValue;
        var (bestC, bestR) = (0, 0);
        var reach = Math.Max(Math.Max(wc - c0, c1 - wc), Math.Max(wr - r0, r1 - wr));
        for (var ring = 0; ring <= reach; ring++)
        {
            if (best is not null && (long)ring * ring > bestD)
            {
                break;
            }

            for (var r = wr - ring; r <= wr + ring; r++)
            {
                // The ring alone: its first and last row whole, of the rows between only their two ends.
                var step = ring > 0 && Math.Abs(r - wr) != ring ? 2 * ring : 1;
                for (var c = wc - ring; c <= wc + ring; c += step)
                {
                    if (c < c0 || c > c1 || r < r0 || r > r1)
                    {
                        continue;
                    }

                    long dc = c - wc;
                    long dr = r - wr;
                    var d = (dc * dc) + (dr * dr);
                    if (d > bestD || (d == bestD && (r > bestR || (r == bestR && c >= bestC))))
                    {
                        continue;
                    }

                    var rect = new FracRect((double)c / cols, (double)r / rows, size.W, size.H);
                    if (occupied.IsFree(rect))
                    {
                        (best, bestD, bestC, bestR) = (rect, d, c, r);
                    }
                }
            }
        }

        return best;
    }

    /// <summary>
    /// [S-11876] Where an icon that arrives lands (a new file, a paste, New ›, a drop from outside, a stand-in):
    /// with a point (<paramref name="cx"/>, <paramref name="cy"/>), its box centred there and on the grid, or
    /// the nearest free spot; with none, the first free spot (<see cref="FirstFree"/>). The spot is added to
    /// <paramref name="occupied"/>, so the arrivals of one pass never share one. Null when nothing is free.
    /// </summary>
    /// <param name="cells">[S-25103] The cells the view's icons stand in; null where they stand free.</param>
    public static FracRect? Arrive(List<FracRect> occupied, (double W, double H) size, double? cx, double? cy, ScreenMetrics screen, IconCells? cells = null)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        var spot = Arrive(Occupancy.Of(occupied, screen), size, cx, cy, screen, cells);
        if (spot is { } placed)
        {
            occupied.Add(placed);
        }

        return spot;
    }

    /// <summary>[S-15667] <see cref="Arrive(List{FracRect}, ValueTuple{double, double}, double?, double?, ScreenMetrics)"/> over the room looked up by cell, the spot taken there.</summary>
    public static FracRect? Arrive(Occupancy occupied, (double W, double H) size, double? cx, double? cy, ScreenMetrics screen, IconCells? cells = null)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        var spot = cells is { } grid
            ? InCell(grid, occupied, size, cx, cy, screen)
            : cx is { } px && cy is { } py
            ? NearestFree(size, px - (size.W / 2), py - (size.H / 2), occupied, screen)
            : FirstFree(size, occupied, screen);
        if (spot is { } placed)
        {
            occupied.Add(placed);
        }

        return spot;
    }

    /// <summary>[S-25102] [S-25103] The cell an icon that arrives takes: the free one nearest to its box round the point, else the first free one in the order they fill.</summary>
    private static FracRect? InCell(IconCells cells, Occupancy occupied, (double W, double H) size, double? cx, double? cy, ScreenMetrics screen)
    {
        var tiles = GridGeometry.GridDims(screen);
        bool Free(int cell) => occupied.IsFree(tiles.Frac(cells.Box(cell)));
        var cell = cx is { } px && cy is { } py
            ? cells.NearestFree(GridBoxes.Cells(new FracRect(px - (size.W / 2), py - (size.H / 2), size.W, size.H), tiles).Box, Free)
            : cells.First(Free);
        return cell is { } at ? tiles.Frac(cells.Box(at)) : null;
    }

    /// <summary>
    /// [S-5594] [S-11876] Auto arrange icons, once: every icon packed by <see cref="FirstFree"/> round the
    /// other widgets, in the reading order of where they stand now (by grid row, then left to right; two in
    /// one place keep the order they are listed in), each at <paramref name="size"/>. Returns, per icon, its
    /// new rectangle, or null where it already stands there (or no room is left for it): packing a packed
    /// desktop changes nothing.
    /// </summary>
    /// <param name="cells">[S-25102] The cells the icons stand in, taken in the order they fill and read in it too; null where they stand free.</param>
    public static IReadOnlyList<FracRect?> Pack(IReadOnlyList<FracRect> icons, IReadOnlyList<FracRect> others, (double W, double H) size, ScreenMetrics screen, IconCells? cells = null)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(others);
        var result = new FracRect?[icons.Count];
        var grid = GridGeometry.GridDims(screen);
        var occupied = Occupancy.Of(others, screen);
        var order = cells is { } standing
            ? Enumerable.Range(0, icons.Count).OrderBy(i => standing.Nearest(GridBoxes.Cells(icons[i], grid).Box)).ThenBy(i => i)
            : Enumerable.Range(0, icons.Count)
            .OrderBy(i => grid.Row(icons[i].Y))
            .ThenBy(i => Math.Round(icons[i].X, 6))
            .ThenBy(i => i);
        foreach (var i in order)
        {
            if (Arrive(occupied, size, null, null, screen, cells) is not { } packed)
            {
                break;
            }

            result[i] = Lattice.Same(packed, icons[i]) ? null : packed;
        }

        return result;
    }

    /// <summary>
    /// [S-5594] Auto arrange over every view <paramref name="surfaces"/> show, as the change works on it
    /// (<see cref="ViewState.Arrangement"/>): each once, for the first writable surface of its grid (list the primary first;
    /// [S-854]: a surface not settled is left alone), its free icons packed (<see cref="Pack"/>) at the box the view gives them
    /// ([S-24430]). A
    /// view no surface shows keeps its icons where they are. Pure.
    /// </summary>
    public static List<(WidgetInstance Widget, FracRect Rect)> Packs(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        var moves = new List<(WidgetInstance Widget, FracRect Rect)>();
        var seen = new HashSet<Arrangement>(ReferenceEqualityComparer.Instance);
        foreach (var surface in surfaces)
        {
            if (!surface.Writable || state.FindView(surface.ViewId)?.Arrangement is not { } layout || !ArrangementScreens.Shows(surface, layout) || !seen.Add(layout))
            {
                continue;
            }

            // [S-13042] A fence's icons are its own to lay: Auto arrange packs the free ones.
            var icons = DesktopFences.FreeIcons(layout);
            if (icons.Count == 0)
            {
                continue;
            }

            var others = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig).Select(w => FenceCells.Standing(w, layout.Grid)).ToList();
            var packed = Pack([.. icons.Select(w => w.Rect)], others, IconSize(layout.View.IconLook.Cell, surface.Screen), surface.Screen, IconCells.Of(layout, surface.Screen));
            for (var i = 0; i < icons.Count; i++)
            {
                if (packed[i] is { } rect)
                {
                    moves.Add((icons[i], rect));
                }
            }
        }

        return moves;
    }

    /// <summary>
    /// [S-5593] [S-11875] [S-11887] The icons of one view when the icon size changes their box from
    /// <paramref name="from"/> to <paramref name="to"/>. Icons that stand together (within half a box of each
    /// other: a column, a row, a block) are one arrangement, and each icon's distance from its arrangement's
    /// top-left corner grows or shrinks with the box (its anchor), so the arrangement keeps its shape and its
    /// corner, and a size and back puts it where it was. Then all are laid at the new size by the one collision
    /// rule (<see cref="Settle"/>'s): in reading order of the anchors, each on its anchor's grid spot inside the
    /// inset area ([S-11888]), pushed down its column or along its row past the icons laid before it, else the
    /// nearest free spot. So a column stays a column in the same order, no two icons overlap and none lands on
    /// a widget of <paramref name="others"/>. Returns every icon's new rectangle (where no room is left, its
    /// anchor's spot at the new size). The same box both ways changes nothing on a valid layout.
    /// </summary>
    public static IReadOnlyList<FracRect> Rescale(IReadOnlyList<FracRect> icons, IReadOnlyList<FracRect> others, (double W, double H) from, (double W, double H) to, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(others);
        var corner = Arrangements(icons, from);
        var anchors = icons.Select((r, i) => (
            X: from.W > 0 ? corner[i].X + ((r.X - corner[i].X) * to.W / from.W) : r.X,
            Y: from.H > 0 ? corner[i].Y + ((r.Y - corner[i].Y) * to.H / from.H) : r.Y)).ToList();
        var laid = Lay([.. ReadingOrder(anchors, screen)], anchors, new Occupancy(screen), others, to, screen);
        return [.. icons.Select((r, i) => laid[i] ?? Fallback(anchors[i], to, screen))];
    }

    /// <summary>
    /// [S-5593] [S-13972] One layout's desktop icons when the desktop's cell changes from <paramref name="from"/> to
    /// <paramref name="to"/> (in DIPs: another icon size, another icon layout, or both): its free icons (<see cref="DesktopFences.FreeIcons"/>)
    /// keep their arrangement at the new box by <see cref="Rescale"/>, round every other widget of the view, a fence where it
    /// stands: its box and its icons' follow its own item size and style ([S-19950]), so nothing of a fence changes here. The one path every change of the cell takes.
    /// Returns whether any icon moved.
    /// </summary>
    public static bool Rebox(Arrangement layout, SizeDip from, SizeDip to, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var icons = DesktopFences.FreeIcons(layout);
        if (icons.Count == 0)
        {
            return false;
        }

        var box = IconSize(to, screen);
        var others = layout.Widgets.Where(w => w.Config is not IDesktopItemConfig)
            .Select(w => FenceCells.Standing(w.Config is IHoldsDesktopItems ? FenceCells.Snap(w.Rect, screen) : w.Rect, w.Config, screen, WidgetScale.For(w, 1))).ToList();
        var rescaled = Rescale([.. icons.Select(w => w.Rect)], others, IconSize(from, screen), box, screen);
        var moved = false;
        for (var i = 0; i < icons.Count; i++)
        {
            moved |= icons[i].Rect != rescaled[i];
            icons[i].Rect = rescaled[i];
        }

        return moved;
    }

    /// <summary>
    /// [S-11887] Per icon, the top-left corner of the arrangement it is part of: the icons joined by standing
    /// within half a box (<paramref name="box"/>) of one another, on both axes.
    /// </summary>
    private static (double X, double Y)[] Arrangements(IReadOnlyList<FracRect> icons, (double W, double H) box)
    {
        var group = Enumerable.Range(0, icons.Count).ToArray();
        int Root(int i)
        {
            while (group[i] != i)
            {
                i = group[i] = group[group[i]];
            }

            return i;
        }

        var (hw, hh) = (box.W / 2, box.H / 2);
        for (var i = 0; i < icons.Count; i++)
        {
            for (var j = i + 1; j < icons.Count; j++)
            {
                var (a, b) = (icons[i], icons[j]);
                if (a.IsFinite && b.IsFinite
                    && a.X < b.Right + hw && b.X < a.Right + hw && a.Y < b.Bottom + hh && b.Y < a.Bottom + hh)
                {
                    group[Root(i)] = Root(j);
                }
            }
        }

        var corners = new Dictionary<int, (double X, double Y)>();
        for (var i = 0; i < icons.Count; i++)
        {
            var root = Root(i);
            var r = icons[i];
            corners[root] = corners.TryGetValue(root, out var c) ? (Math.Min(c.X, r.X), Math.Min(c.Y, r.Y)) : (r.X, r.Y);
        }

        return [.. Enumerable.Range(0, icons.Count).Select(i => corners[Root(i)])];
    }

    /// <summary>
    /// [S-11887] The settle pass's rule for one view's icons (at start, on a display or work-area change, after
    /// the icon size changed): an icon is <b>valid</b> when its rect is the icon's box (<paramref name="size"/>),
    /// whole inside the work area on the grid ([S-19624]), and overlaps no icon before it in reading order; icons never
    /// overlap. [S-19624] An icon off the grid is judged at its nearest cell, and goes there when it is valid there.
    /// Valid icons on the grid stay exactly where they are (no write: a valid layout is left alone; an icon the user put
    /// on a widget or against the work area's edge stays). The others (an icon of another box, a stored size of
    /// an older build, one under the taskbar, the later of two that overlap) are laid at the box by the one
    /// collision rule round the valid icons and <paramref name="others"/> (the view's widgets): in reading
    /// order, on their own corner's grid spot inside the inset area ([S-11888]), pushed down a column (or
    /// along a row) past the icons in the way, else the nearest free spot, so a column stays a column in the
    /// same order and nothing jumps across the screen while a near spot is free. Returns, per icon, its new
    /// rectangle, or null where it stays (or no room is left for it).
    /// </summary>
    public static IReadOnlyList<FracRect?> Settle(IReadOnlyList<FracRect> icons, IReadOnlyList<FracRect> others, (double W, double H) size, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(others);
        var none = new FracRect?[icons.Count];
        if (!screen.IsUsable || icons.Count == 0)
        {
            return none;
        }

        var a = screen.GridArea;
        var grid = GridGeometry.GridDims(screen);
        var anchors = icons.Select(r => (r.X, r.Y)).ToList();
        var kept = new Occupancy(screen);
        var moving = new List<int>();
        var onCell = new FracRect?[icons.Count];
        foreach (var i in ReadingOrder(anchors, screen))
        {
            // [S-19624] An icon off the grid is taken at its nearest cell: valid there, it goes there and nowhere else.
            var r = icons[i].IsFinite ? NearestCell(icons[i], grid) : icons[i];
            var valid = r.IsFinite
                && Lattice.Same(r.W, size.W) && Lattice.Same(r.H, size.H)
                && r.X >= a.X - Lattice.Epsilon && r.Y >= a.Y - Lattice.Epsilon && r.Right <= a.Right + Lattice.Epsilon && r.Bottom <= a.Bottom + Lattice.Epsilon
                && kept.Blocker(r) is null;
            if (valid)
            {
                kept.Add(r);
                onCell[i] = r == icons[i] ? null : r;
            }
            else
            {
                moving.Add(i);
            }
        }

        if (moving.Count == 0)
        {
            return onCell;
        }

        var laid = Lay(moving, anchors, kept, others, size, screen);
        for (var i = 0; i < laid.Length; i++)
        {
            laid[i] ??= onCell[i];
        }

        for (var i = 0; i < laid.Length; i++)
        {
            if (laid[i] is { } rect && Lattice.Same(rect, icons[i]))
            {
                laid[i] = null;
            }
        }

        return laid;
    }

    /// <summary>
    /// [S-11887] The one collision rule: the icons <paramref name="order"/> names laid one by one at
    /// <paramref name="size"/>, each on its anchor's grid spot (clamped into the inset area, [S-11888]); where an
    /// icon already there (<paramref name="kept"/>, or one laid before it) is in the way, pushed past it down
    /// the column (when they stand more above each other than beside) or along the row, as long as no widget of
    /// <paramref name="others"/> is in the way; else the free spot nearest the anchor. Null for an icon with no
    /// room.
    /// </summary>
    private static FracRect?[] Lay(IReadOnlyList<int> order, IReadOnlyList<(double X, double Y)> anchors, Occupancy kept, IReadOnlyList<FracRect> others, (double W, double H) size, ScreenMetrics screen)
    {
        var result = new FracRect?[anchors.Count];
        if (Range(size, screen) is not { } range)
        {
            return result;
        }

        var (c0, c1, r0, r1, cols, rows) = range;
        var wCells = Math.Max(1, size.W * cols);
        var hCells = Math.Max(1, size.H * rows);

        // [S-15667] The widgets, the icons (the kept and those laid so far) and both together, each looked up by cell.
        var widgets = Occupancy.Of(others, screen);
        var icons = Occupancy.Of(kept.Rects, screen);
        var all = Occupancy.Of([.. others, .. kept.Rects], screen);
        foreach (var i in order)
        {
            var (ax, ay) = anchors[i];
            if (!double.IsFinite(ax) || !double.IsFinite(ay))
            {
                continue;
            }

            var c = Math.Clamp(GridSpace.Nearest(ax * cols), c0, c1);
            var r = Math.Clamp(GridSpace.Nearest(ay * rows), r0, r1);
            FracRect? spot = null;
            bool? down = null;
            for (var step = 0; step <= cols + rows; step++)
            {
                var rect = new FracRect((double)c / cols, (double)r / rows, size.W, size.H);
                if (widgets.Blocker(rect) is not null)
                {
                    break;
                }

                if (icons.Blocker(rect) is not { } icon)
                {
                    spot = rect;
                    break;
                }

                // The way the first icon in the way says (more above each other: down the column; more beside
                // each other: along the row), kept for the rest of this icon's push.
                down ??= Math.Abs(r - (icon.Y * rows)) / hCells >= Math.Abs(c - (icon.X * cols)) / wCells;
                if (down.Value)
                {
                    r = Math.Max(r + 1, GridSpace.Up(icon.Bottom * rows));
                }
                else
                {
                    c = Math.Max(c + 1, GridSpace.Up(icon.Right * cols));
                }

                if (r > r1 || c > c1)
                {
                    break;
                }
            }

            spot ??= NearestFree(size, ax, ay, all, screen);
            if (spot is { } placed)
            {
                icons.Add(placed);
                all.Add(placed);
                result[i] = placed;
            }
        }

        return result;
    }

    /// <summary>[S-19624] <paramref name="r"/> with its corner on the nearest grid lines, its size kept; itself where it is on them.</summary>
    private static FracRect NearestCell(FracRect r, GridSpace grid)
    {
        var (x, y) = (grid.X(grid.Col(r.X)), grid.Y(grid.Row(r.Y)));
        return Lattice.Same(x, r.X) && Lattice.Same(y, r.Y) ? r : r with { X = x, Y = y };
    }

    /// <summary>Indices of <paramref name="corners"/> in reading order: by grid row, then left to right, then as listed.</summary>
    private static IEnumerable<int> ReadingOrder(IReadOnlyList<(double X, double Y)> corners, ScreenMetrics screen)
    {
        var grid = GridGeometry.GridDims(screen);
        return Enumerable.Range(0, corners.Count)
            .OrderBy(i => double.IsFinite(corners[i].Y) ? grid.Row(corners[i].Y) : int.MaxValue)
            .ThenBy(i => double.IsFinite(corners[i].X) ? Math.Round(corners[i].X, 6) : double.MaxValue)
            .ThenBy(i => i);
    }

    /// <summary>An anchor with no room left: its grid spot at <paramref name="size"/>, kept inside the allowed area.</summary>
    private static FracRect Fallback((double X, double Y) anchor, (double W, double H) size, ScreenMetrics screen)
    {
        var a = screen.GridArea;
        var grid = GridGeometry.GridDims(screen);
        var x = double.IsFinite(anchor.X) ? grid.X(grid.Col(anchor.X)) : a.X;
        var y = double.IsFinite(anchor.Y) ? grid.Y(grid.Row(anchor.Y)) : a.Y;
        return new FracRect(Math.Clamp(x, a.X, Math.Max(a.X, a.Right - size.W)), Math.Clamp(y, a.Y, Math.Max(a.Y, a.Bottom - size.H)), size.W, size.H);
    }

    /// <summary>
    /// [S-5546] [S-1584] Icons dragged out and let go back on the desktop: <paramref name="moving"/> (in the
    /// target display's fractions) move as one block, the held one's corner at (<paramref name="x"/>,
    /// <paramref name="y"/>), the block snapped to the grid and kept in reach as a widget move is
    /// (<see cref="BlockGeometry.Move"/>). Each keeps its size and its offset to the others; nothing is pushed
    /// aside. An unknown held index moves nothing.
    /// </summary>
    public static IReadOnlyList<FracRect> Drop(IReadOnlyList<FracRect> moving, int held, double x, double y, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(moving);
        if (held < 0 || held >= moving.Count || !screen.IsUsable)
        {
            return moving;
        }

        var delta = BlockGeometry.Move(moving, x - moving[held].X, y - moving[held].Y, screen);
        return [.. moving.Select(r => BlockGeometry.Apply(r, delta, screen))];
    }

    /// <summary>
    /// [S-11888] How many grid cells a rule's placement keeps clear of the work area's edges: one, as
    /// Explorer keeps its icons off the screen's edge. A user's own move may still go to the edge.
    /// </summary>
    public const int EdgeInset = 1;

    /// <summary>
    /// The grid lines a box of <paramref name="size"/> may start on with the whole box inside the allowed area
    /// less <see cref="EdgeInset"/> cells on every side ([S-11888]); the allowed area itself where the inset
    /// leaves no room; null when not even that holds the box.
    /// </summary>
    internal static (int C0, int C1, int R0, int R1, int Cols, int Rows)? Range((double W, double H) size, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !(size.W > 0) || !(size.H > 0))
        {
            return null;
        }

        var a = screen.GridArea;
        var (cols, rows) = GridGeometry.GridDims(screen);
        var c0 = GridSpace.Up(a.X * cols);
        var r0 = GridSpace.Up(a.Y * rows);
        var c1 = GridSpace.Down((a.Right - size.W) * cols);
        var r1 = GridSpace.Down((a.Bottom - size.H) * rows);
        if (c1 < c0 || r1 < r0)
        {
            return null;
        }

        return c1 - c0 >= 2 * EdgeInset && r1 - r0 >= 2 * EdgeInset
            ? (c0 + EdgeInset, c1 - EdgeInset, r0 + EdgeInset, r1 - EdgeInset, cols, rows)
            : (c0, c1, r0, r1, cols, rows);
    }

    /// <summary>The first of <paramref name="occupied"/> that overlaps <paramref name="rect"/>, or null.</summary>
    private static FracRect? Blocker(FracRect rect, IReadOnlyList<FracRect> occupied)
    {
        foreach (var other in occupied)
        {
            if (Occupancy.Overlaps(rect, other))
            {
                return other;
            }
        }

        return null;
    }
}
