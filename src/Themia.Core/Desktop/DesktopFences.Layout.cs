using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13007] [S-13008] [S-13040]..[S-13043] The fences' layout on the desktop icon grid: a fence's rect from a drawn
/// rectangle or near the selected icons, every fence and its icons laid on its cells, what it does not show, the paint order, and the
/// one drop computation with a move let go landing icons in a fence or out of one.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>
    /// [S-13008] [S-24965] Where a fence made of <paramref name="keys"/> stands on <paramref name="layout"/>: as large as shows them all,
    /// in the shape they stand in where they stand together (a fence of a column is a tall one) and near square otherwise, at the
    /// place nearest to them where it covers nothing. Icons far apart gather at <paramref name="opened"/>, the one the menu was opened on;
    /// icons of other fences alone at <paramref name="at"/>, the menu's place. The selected icons' own places are free: they go in.
    /// With no room for it whole, one that scrolls; with none at all, over the icons' place, and the free icons under it step aside (<see cref="StepAside"/>). Null on an
    /// unusable screen or with no key.
    /// </summary>
    /// <param name="fence">The new fence's config: its item size and its head.</param>
    /// <param name="ground">What it stands on: on no card its items stand apart.</param>
    /// <param name="spare">Cells more than it needs, each way: where the view is shown scaled its box may come back a cell smaller ([S-20900]), which would hide a whole column.</param>
    public static FracRect? RoundSelection(Arrangement layout, IReadOnlyList<string> keys, string? opened, (double X, double Y) at, IHoldsDesktopItems fence, WidgetGround ground, ScreenMetrics screen, int spare = 0)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(fence);
        var count = keys.Distinct(DesktopItemKeys.Comparer).Count();
        if (count == 0 || !screen.IsUsable)
        {
            return null;
        }

        var (box, gap, title) = (FenceCells.Box(fence, screen), FenceCells.Gap(fence, screen, ground), FenceCells.TitleHeight(fence, screen));
        var chosen = new HashSet<string>(keys, DesktopItemKeys.Comparer);
        var free = FreeIcons(layout).Where(w => chosen.Contains(KeyOf(w))).ToList();
        var occupied = Occupancy.Of(DesktopGrid.Occupied(layout, free.Select(w => w.Id).ToHashSet(StringComparer.Ordinal)), screen);

        // Together: their box is at most about twice what they fill.
        var (x, y) = at;
        var columns = Math.Clamp((int)Math.Ceiling(Math.Sqrt(count)), 1, FenceGrid.MaxColumns);
        if (free.Count > 0)
        {
            var (left, top) = (free.Min(w => w.Rect.X), free.Min(w => w.Rect.Y));
            var (wide, high) = (free.Max(w => w.Rect.Right) - left, free.Max(w => w.Rect.Bottom) - top);
            if (wide * high <= (2.5 * free.Sum(w => w.Rect.W * w.Rect.H)) + Lattice.Epsilon)
            {
                (x, y) = (left, top);
                columns = Math.Clamp((int)Math.Round(wide / free.Max(w => w.Rect.W)), 1, FenceGrid.MaxColumns);
            }
            else
            {
                var held = free.Find(w => DesktopItemKeys.Comparer.Equals(KeyOf(w), opened)) ?? free[0];
                (x, y) = (held.Rect.X, held.Rect.Y);
            }
        }

        // The title stands above the icons, which stay where they were as far as there is room.
        if (fence.Head.Place != HeadPlace.Bottom)
        {
            y -= title;
        }

        var least = FenceGrid.MinAcross(new SizeDip(box.W * screen.Width, box.H * screen.Height));
        columns = Math.Max(least, columns);
        var whole = Size(columns, FenceGrid.RowsOf(count, columns));
        return Nearest(static (count, across) => FenceGrid.RowsOf(count, across))
            ?? Nearest(static (_, _) => 1)
            ?? Snap(new FracRect(Math.Max(0, x), Math.Max(0, y), whole.W, whole.H), screen);

        (double W, double H) Size(int across, int down)
            => ((across * box.W) + ((across - 1) * gap.W) + (spare / (double)layout.Grid.Cols), title + (down * box.H) + ((down - 1) * gap.H) + (spare / (double)layout.Grid.Rows));

        FracRect? Nearest(Func<int, int, int> rows)
        {
            FracRect? best = null;
            var closest = double.MaxValue;
            for (var across = least; across <= Math.Clamp(count, least, FenceGrid.MaxColumns); across++)
            {
                if (DesktopGrid.NearestFree(Size(across, rows(count, across)), x, y, occupied, screen) is not { } spot)
                {
                    continue;
                }

                var away = Math.Sqrt(Math.Pow((spot.X - x) * screen.Width, 2) + Math.Pow((spot.Y - y) * screen.Height, 2)) + (Math.Abs(across - columns) * box.W * screen.Width / 2);
                if (away < closest)
                {
                    (best, closest) = (spot, away);
                }
            }

            return best;
        }
    }

    /// <summary>
    /// [S-24965] <paramref name="keys"/> as their icons stand on <paramref name="layout"/>, row by row: the order a fence fills its rows in,
    /// so a block of icons keeps its picture. One with no icon there comes last.
    /// </summary>
    public static IReadOnlyList<string> AsTheyStand(Arrangement layout, IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(keys);
        var icons = IconsByKey(layout);
        return [.. keys.Distinct(DesktopItemKeys.Comparer)
            .OrderBy(key => icons.TryGetValue(key, out var icon) ? layout.Grid.Row(icon.Rect.Y) : int.MaxValue)
            .ThenBy(key => icons.TryGetValue(key, out var icon) ? Math.Round(icon.Rect.X, 6) : double.MaxValue)];
    }

    /// <summary>
    /// [S-24965] The free icons <paramref name="fenceId"/> of <paramref name="layout"/> stands over step to the nearest free place, those
    /// its own icons left among them: what a fence made with no room for it does. An icon with none stays. Returns how many stepped.
    /// </summary>
    public static int StepAside(Arrangement layout, string fenceId, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!screen.IsUsable || layout.Find(fenceId) is not { } fence)
        {
            return 0;
        }

        var under = FreeIcons(layout).Where(w => Lattice.Overlaps(w.Rect, fence.Rect)).ToList();
        if (under.Count == 0)
        {
            return 0;
        }

        // What the fences hold stands on them: their places are the fences'.
        var away = Members(layout).Keys.Concat(under.Select(w => w.Id)).ToHashSet(StringComparer.Ordinal);
        var occupied = Occupancy.Of(DesktopGrid.Occupied(layout, away), screen);
        var stepped = 0;
        foreach (var icon in under)
        {
            if (DesktopGrid.NearestFree((icon.Rect.W, icon.Rect.H), icon.Rect.X, icon.Rect.Y, occupied, screen) is { } spot)
            {
                icon.Rect = spot;
                stepped++;
            }

            occupied.Add(icon.Rect);
        }

        return stepped;
    }

    /// <summary>
    /// [S-13007] A rectangle drawn on empty desktop (fractions of its display) as a fence's rect: snapped out to whole grid
    /// cells, at least <paramref name="min"/> DIPs, kept on the display. Null with no usable screen.
    /// </summary>
    public static FracRect? FromRect(FracRect drawn, SizeDip min, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !drawn.IsFinite)
        {
            return null;
        }

        var w = Math.Max(drawn.W, min.Width / screen.Width);
        var h = Math.Max(drawn.H, min.Height / screen.Height);
        return Snap(drawn with { W = w, H = h }, screen);
    }

    /// <summary>Out to whole cells of the widget grid ([S-06]: the corner down to its line, the size up), then kept on the display ([S-09]).</summary>
    internal static FracRect Snap(FracRect rect, ScreenMetrics screen)
    {
        var (cols, rows) = GridGeometry.GridDims(screen);
        double Down(double f, int n) => GridSpace.Down(f * n) / (double)n;
        double Up(double f, int n) => Math.Min(1, GridSpace.Up(f * n) / (double)n);
        return GridGeometry.Clamp(new FracRect(Down(rect.X, cols), Down(rect.Y, rows), Up(rect.W, cols), Up(rect.H, rows)), screen);
    }

    /// <summary>
    /// [S-13040] [S-13042] [S-13043] Every fence of <paramref name="layout"/> laid on the widget grid of
    /// <paramref name="screen"/>, each at the icon box of its own item size and style ([S-19950], <see cref="FenceCells.Box"/>):
    /// an item whose icon has left the view (hidden, deleted, cut, moved to another display) leaves its fence; the fence's
    /// rect is whole cells, whole boxes in it under its title bar (<see cref="FenceCells.Snap(FracRect, ScreenMetrics)"/>), [S-20210] a block between two on a Transparent fence; its scroll (the view's, never
    /// written here) is shown between the top and its last row there; and each item's icon stands on its cell, in the fence's order, where the body shows it, or
    /// tucked in the fence's corner where it does not (scrolled away, rolled up: drawn by no surface, <see cref="Hidden"/>).
    /// A search fence holds nothing. Runs in every change of the state (the host's). Returns whether anything changed.
    /// </summary>
    /// <param name="shows">[S-18810] Which of a fence's items its head's search finds (the fence's id, the item's key); null:
    /// no fence is searched. A searched fence lays the items it finds on its first cells, in its order, and tucks the rest.</param>
    public static bool Lay(Arrangement layout, ScreenMetrics screen, Func<string, string, bool>? shows = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var changed = false;
        var icons = IconsByKey(layout);
        foreach (var on in On(layout).ToList())
        {
            if (on.Fence.Items.RemoveAll(key => !icons.ContainsKey(key)) > 0)
            {
                changed = true;
            }

            if (!screen.IsUsable)
            {
                continue;
            }

            var snapped = FenceCells.Snap(on.Widget.Rect, screen);
            if (!Lattice.Same(snapped, on.Widget.Rect))
            {
                on.Widget.Rect = snapped;
                changed = true;
            }

            // The scroll is the fence's own: each display shows it clamped to what its box there scrolls, and writes it not.
            foreach (var (key, rect, _) in Stand(on, on.Fence.Items, screen, shows))
            {
                var icon = icons[key];
                if (!Lattice.Same(rect, icon.Rect))
                {
                    icon.Rect = rect;
                    changed = true;
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// [S-18810] The cell each of a fence's <paramref name="items"/> stands on, by their order: every item its own when the fence
    /// is not searched (<paramref name="shows"/> null), else the items the search finds on the first cells in the fence's order
    /// and the others none (-1: tucked, drawn by no surface). The stored order is never touched.
    /// </summary>
    public static int[] Slots(IReadOnlyList<string> items, Func<string, bool>? shows)
    {
        ArgumentNullException.ThrowIfNull(items);
        var slots = new int[items.Count];
        var next = 0;
        for (var i = 0; i < items.Count; i++)
        {
            slots[i] = shows is null || shows(items[i]) ? next++ : -1;
        }

        return slots;
    }

    /// <summary>
    /// [S-13042] [S-13043] Where the icons of <paramref name="items"/>, in that order, stand in the fence <paramref name="on"/>: each
    /// on its cell where the body shows it, else tucked in the fence's corner. What <see cref="Lay"/> stores and, [S-20220], what
    /// a move held over the fence shows; [S-24268] in <paramref name="at"/>, the box a resize still held gives the fence (null: its own).
    /// </summary>
    private static IEnumerable<(string Key, FracRect Rect, bool Shown)> Stand(FenceOn on, IReadOnlyList<string> items, ScreenMetrics screen, Func<string, string, bool>? shows, FracRect? at = null)
    {
        var fence = at ?? on.Widget.Rect;
        var slots = Slots(items, ShowsOf(on, shows));
        var cells = FenceCells.Of(fence, on.Fence, screen, FenceCells.GroundOf(on.Widget)).Clamped(slots.Count(s => s >= 0));
        for (var i = 0; i < items.Count; i++)
        {
            var shown = on.Shown && slots[i] >= 0 && cells.Shows(slots[i]);
            yield return (items[i], shown ? FenceCells.Cell(cells, slots[i]) : Tucked(fence, (cells.CellWidth, cells.CellHeight)), shown);
        }
    }

    /// <summary>[S-18810] The search of the fence <paramref name="on"/>, from every fence's (<paramref name="shows"/>), or null.</summary>
    private static Func<string, bool>? ShowsOf(FenceOn on, Func<string, string, bool>? shows)
        => shows is null ? null : key => shows(on.Id, key);

    /// <summary>Where an item's icon waits while its fence does not show it: the fence's corner, inside the fence.</summary>
    private static FracRect Tucked(FracRect fence, (double W, double H) box)
        => new(fence.X, fence.Y, Math.Min(box.W, fence.W), Math.Min(box.H, fence.H));

    /// <summary>
    /// [S-13042] [S-13043] The widget ids of the icons <paramref name="layout"/>'s fences do not show now (scrolled away, rolled
    /// up, [S-25051] in a tab that is not shown): no surface draws them, nothing selects them.
    /// </summary>
    public static HashSet<string> Hidden(Arrangement layout, ScreenMetrics screen, Func<string, string, bool>? shows = null)
        => Hidden(FenceIndex.Of(layout), screen, shows);

    /// <summary>
    /// [S-15666] What the fences of a view already looked up (<paramref name="fences"/>) do not show now; [S-18810] a searched
    /// fence (<paramref name="shows"/>) the items its search does not find either.
    /// </summary>
    public static HashSet<string> Hidden(FenceIndex fences, ScreenMetrics screen, Func<string, string, bool>? shows = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        var hidden = new HashSet<string>(StringComparer.Ordinal);
        var laid = new Dictionary<string, (int[] Slots, FenceGrid.Layout Cells)>(StringComparer.Ordinal);
        foreach (var (id, (on, index)) in fences.Members)
        {
            if (!on.Shown || RollUps.IsUp(on.Fence) || !screen.IsUsable)
            {
                hidden.Add(id);
                continue;
            }

            if (!laid.TryGetValue(on.Widget.Id, out var fence))
            {
                var slots = Slots(on.Fence.Items, ShowsOf(on, shows));
                fence = (slots, FenceCells.Of(on.Widget, on.Fence, screen).Clamped(slots.Count(s => s >= 0)));
                laid[on.Widget.Id] = fence;
            }

            var slot = index >= 0 && index < fence.Slots.Length ? fence.Slots[index] : -1;
            if (slot < 0 || !fence.Cells.Shows(slot))
            {
                hidden.Add(id);
            }
        }

        return hidden;
    }

    /// <summary>
    /// [S-13042] The order <paramref name="layout"/>'s widgets are painted in: the view's own ([S-874]), each fence's icons
    /// right over their fence, in its order.
    /// </summary>
    public static List<WidgetInstance> PaintOrder(Arrangement layout) => PaintOrder(FenceIndex.Of(layout));

    /// <summary>[S-15666] The paint order of the view whose fences were already looked up (<paramref name="fences"/>).</summary>
    public static List<WidgetInstance> PaintOrder(FenceIndex fences)
    {
        ArgumentNullException.ThrowIfNull(fences);
        var layout = fences.Layout;
        var members = fences.Members;
        if (members.Count == 0)
        {
            return [.. layout.Widgets];
        }

        var byFence = members.GroupBy(m => m.Value.Fence.Widget.Id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.OrderBy(m => m.Value.Index).Select(m => m.Key).ToList(), StringComparer.Ordinal);
        var widgets = new Dictionary<string, WidgetInstance>(StringComparer.Ordinal);
        foreach (var widget in layout.Widgets)
        {
            widgets.TryAdd(widget.Id, widget);
        }

        var order = new List<WidgetInstance>(layout.Widgets.Count);
        foreach (var widget in layout.Widgets)
        {
            if (members.ContainsKey(widget.Id))
            {
                continue;
            }

            order.Add(widget);
            if (byFence.TryGetValue(widget.Id, out var icons))
            {
                order.AddRange(icons.Select(id => widgets[id]));
            }
        }

        return order;
    }

    /// <summary>
    /// [S-13041] The one drop computation for the free desktop and a fence: where an icon moved to
    /// <paramref name="landing"/> (already on the widget grid, the move's) lands. On a fence's body (its centre on one of the
    /// body; a fence <paramref name="moving"/> carries, a rolled-up or a search fence aside) the cell of the place it
    /// takes there: the cell under it, never past the items that stay (a fence fills its cells in order) nor a row the body
    /// does not show; [S-20460] in the empty room under its items the end's, along a line by where it is. Anywhere else, [S-20461]
    /// the title bar of a rolled-up fence included, the landing itself. Both are cells of the one grid.
    /// </summary>
    public static FracRect DropCell(Arrangement layout, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving)
        => DropCell(FenceIndex.Of(layout), landing, screen, moving);

    /// <summary>[S-15666] The one drop computation over a view whose fences were already looked up (a move asks it at every step).</summary>
    /// <param name="searched">[S-18810] The fences whose head's search holds words: they take no drop while it does (what they
    /// show is not their order).</param>
    public static FracRect DropCell(FenceIndex fences, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving, IReadOnlySet<string>? searched = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(moving);
        return Under(fences, landing, screen, moving, searched) is { AtHead: false } at ? FenceCells.Cell(at.Layout, at.Slot) : landing;
    }

    /// <summary>
    /// [S-13041] The fence whose body <paramref name="landing"/>'s centre is on (the topmost), its layout and the place a drop
    /// there takes; null for none. [S-19952] A landing whose corner is on a cell's corner stands for that cell whatever its own
    /// box is: a move puts the held icon there (<see cref="DropCell(FenceIndex, FracRect, ScreenMetrics, IReadOnlySet{string}, IReadOnlySet{string}?)"/>)
    /// still at its own size, and the centre of a large icon on a small cell is over another one. [S-20461] A rolled-up fence takes
    /// it on its title bar, at the end of its items (<c>AtHead</c>): by the pointer (<paramref name="pointer"/>) where a pointer
    /// holds the icon, else by the landing's centre; open for now, its title bar takes it still.
    /// </summary>
    private static (FenceOn Fence, FenceGrid.Layout Layout, int Slot, bool AtHead)? Under(FenceIndex fences, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving, IReadOnlySet<string>? searched = null, (double X, double Y)? pointer = null)
    {
        if (!screen.IsUsable || !landing.IsFinite)
        {
            return null;
        }

        var (cx, cy) = (landing.X + (landing.W / 2), landing.Y + (landing.H / 2));
        for (var f = fences.Fences.Count - 1; f >= 0; f--)
        {
            var on = fences.Fences[f];
            if (!on.Shown || moving.Contains(on.Widget.Id) || on.Fence.Source == FenceSource.Search || searched?.Contains(on.Widget.Id) == true)
            {
                continue;
            }

            var cells = FenceCells.Of(on.Widget, on.Fence, screen).Clamped(on.Fence.Items.Count);
            var staying = on.Fence.Items.Count(key => !(fences.Icon(key) is { } icon && moving.Contains(icon.Id)));
            var (px, py) = pointer ?? (cx, cy);
            if (on.Fence.Head is { RolledUp: true } && RollUps.Rolls(on.Fence.Head) && OnHead(on, px, py, screen))
            {
                return (on, cells, staying, true);
            }

            // [S-20844] A fence that shows no icon takes one anywhere on it, at the end of its items, as a title bar does.
            if (HidesIcons(on, screen))
            {
                if (On(on.Widget.Rect, px, py))
                {
                    return (on, cells, staying, true);
                }

                continue;
            }

            var slot = RollUps.IsUp(on.Fence) ? -1 : OnCorner(cells, landing) is var corner and >= 0 ? corner : cells.PlaceAt(cx, cy);
            if (slot < 0)
            {
                continue;
            }

            var first = cells.First;
            var last = first + Math.Max(0, cells.Shown - 1);
            return (on, cells, Math.Clamp(Math.Min(slot, staying), first, last), false);
        }

        return null;
    }

    /// <summary>[S-25058] The tab <paramref name="tab"/> as what a move held on it lands in, at the end of its items; null for one that takes nothing now.</summary>
    private static (FenceOn Fence, FenceGrid.Layout Layout, int Slot, bool AtHead)? OnTab(FenceIndex fences, string tab, IReadOnlySet<string> moving, IReadOnlySet<string>? searched)
        => fences.Tab(tab) is { } on && on.Fence.Source != FenceSource.Search && !moving.Contains(on.Widget.Id) && searched?.Contains(on.Id) != true && searched?.Contains(on.Widget.Id) != true
            ? (on, default, on.Fence.Items.Count, true) : null;

    /// <summary>[S-20844] Whether <paramref name="on"/> stands in a form too small for icon boxes now, none of its icons on the desktop, though it is not rolled up.</summary>
    private static bool HidesIcons(FenceOn on, ScreenMetrics screen)
        => !RollUps.IsUp(on.Fence) && !FenceForms.HoldsIcons(FenceCells.Form(on.Widget.Rect, on.Fence, screen));

    private static bool On(FracRect box, double x, double y) => x >= box.X && x < box.X + box.W && y >= box.Y && y < box.Y + box.H;

    /// <summary>[S-20461] Whether (<paramref name="x"/>, <paramref name="y"/>) is on the title bar of <paramref name="on"/>, at whichever edge it stands.</summary>
    private static bool OnHead(FenceOn on, double x, double y, ScreenMetrics screen)
    {
        var (box, title) = (on.Widget.Rect, FenceCells.TitleHeight(on.Fence, screen));
        var top = on.Fence.Head.Place == HeadPlace.Bottom ? box.Y + box.H - title : box.Y;
        return x >= box.X && x < box.X + box.W && y >= top && y < top + title;
    }

    /// <summary>
    /// [S-20461] The rolled-up fence, or one open for now, the pointer at (<paramref name="x"/>, <paramref name="y"/>) is on as
    /// it stands, and whether it is on its title bar: what a held icon there lights. The topmost;
    /// null for none, for one <paramref name="moving"/> carries and for one that takes no icon now.
    /// </summary>
    public static (FenceOn Fence, bool OnHead)? RolledUnder(FenceIndex fences, double x, double y, ScreenMetrics screen, IReadOnlySet<string> moving, IReadOnlySet<string>? searched = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(moving);
        if (!screen.IsUsable)
        {
            return null;
        }

        for (var f = fences.Fences.Count - 1; f >= 0; f--)
        {
            var on = fences.Fences[f];
            var at = FenceCells.Standing(on.Widget.Rect, on.Widget.Config, screen);
            if (!on.Shown || x < at.X || x >= at.X + at.W || y < at.Y || y >= at.Y + at.H || moving.Contains(on.Widget.Id))
            {
                continue;
            }

            if (on.Fence.Source == FenceSource.Search || searched?.Contains(on.Widget.Id) == true)
            {
                return null;
            }

            // [S-20844] One that shows no icon takes it as a title bar does, all of it.
            return HidesIcons(on, screen) ? (on, true)
                : on.Fence.Head is { RolledUp: true } && RollUps.Rolls(on.Fence.Head) ? (on, OnHead(on, x, y, screen)) : null;
        }

        return null;
    }

    /// <summary>[S-19952] The cell of <paramref name="cells"/> whose top-left corner <paramref name="landing"/>'s is on, or -1.</summary>
    private static int OnCorner(FenceGrid.Layout cells, FracRect landing)
    {
        var slot = cells.SlotAt(landing.X + (cells.CellWidth / 2), landing.Y + (cells.CellHeight / 2));
        return slot >= 0 && FenceCells.Cell(cells, slot) is var cell && Lattice.Same(cell.X, landing.X) && Lattice.Same(cell.Y, landing.Y) ? slot : -1;
    }

    /// <summary>
    /// [S-13041] [S-16461] A move of <paramref name="moved"/> (widget ids of <paramref name="layout"/>, already at the rects they
    /// landed on) let go. Where it lands is decided once, for the whole move, by the icon the pointer holds
    /// (<paramref name="held"/>; none, as for icons nudged with the keys: the first moving icon in reading order): dropped on a
    /// fence's body, every desktop icon it carries (of either source, [S-21750]) is that fence's, the block in reading order from the place the held
    /// icon's cell stands for (<see cref="DropCell"/>), leaving any fence it was in, each on a cell of its own when the fence
    /// is laid, however many: one whose box was still outside the fence included ([S-16462]: a fence too small for them all
    /// takes them all and scrolls by rows to the rest). Dropped anywhere else, none is a fence's: each is a free icon where it
    /// stands ([S-16463]), and one whose centre stands on a fence (its box entered it before the pointer) steps to the nearest
    /// free cell, so no free icon is left under a fence. Never by an icon's own box (before 2026-11-23 each icon landed by
    /// its own centre, so one of several stayed outside: owner, "sometimes when one desktop icon enters first before the mouse
    /// entered it does not move one of the widgets inside"). An icon carried with its own fence stays in it. [S-19953] A free icon takes the desktop's own box <paramref name="box"/> (an icon that left a fence of
    /// another item size, <see cref="TakeBox"/>). The caller lays the fences after (<see cref="Lay"/>). Returns how many icons changed fence, place in
    /// one, or stepped off a fence. [S-20220] What it writes is decided by <see cref="Decide"/>, which a move still held asks too.
    /// </summary>
    /// <param name="searched">[S-18810] The fences whose head's search holds words: they take no drop while it does.</param>
    /// <param name="pointer">[S-20461] Where the pointer let go, as a fraction of the screen; null where none holds the icon.</param>
    public static int Land(Arrangement layout, IReadOnlyCollection<string> moved, string? held, ScreenMetrics screen, (double W, double H) box, IReadOnlySet<string>? searched = null, (double X, double Y)? pointer = null, string? tab = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moved);
        var set = new HashSet<string>(moved, StringComparer.Ordinal);
        var rects = layout.Widgets.Where(w => set.Contains(w.Id)).ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
        if (Decide(FenceIndex.Of(layout), rects, held, screen, box, searched, pointer: pointer, tab: tab) is not { } decided)
        {
            return 0;
        }

        var icons = decided.Icons;
        var before = Places(layout, icons.Select(KeyOf));
        TakeOut(layout.View, icons.Select(KeyOf));
        if (decided.Target is { } into)
        {
            into.Fence.Items = [.. decided.Items[into.Id]];
        }

        foreach (var icon in icons)
        {
            icon.Rect = decided.Free.TryGetValue(icon.Id, out var free) ? free : icon.Rect;
        }

        var after = Places(layout, icons.Select(KeyOf));

        return icons.Count(w => Changed(w) || !Lattice.Same(rects[w.Id], w.Rect));
        bool Changed(WidgetInstance w) => before[KeyOf(w)] != after[KeyOf(w)];
    }

    /// <summary>[S-16463] Whether <paramref name="rect"/>'s centre stands on a fence of <paramref name="fences"/> that does not move (its title bar or body).</summary>
    private static bool OnFence(FenceIndex fences, FracRect rect, IReadOnlySet<string> moving)
    {
        var (cx, cy) = (rect.X + (rect.W / 2), rect.Y + (rect.H / 2));
        return fences.Fences.Any(on => on.Shown && !moving.Contains(on.Widget.Id)
            && FenceCells.Standing(on.Widget, fences.Layout.Grid) is var r && cx > r.X && cx < r.Right && cy > r.Y && cy < r.Bottom);
    }

    /// <summary>Where each of <paramref name="keys"/> stands among <paramref name="layout"/>'s fences: the fence's id and the place, or none.</summary>
    private static Dictionary<string, (string? Fence, int At)> Places(Arrangement layout, IEnumerable<string> keys)
    {
        var places = new Dictionary<string, (string?, int)>(DesktopItemKeys.Comparer);
        foreach (var key in keys)
        {
            places[key] = (null, -1);
            foreach (var on in On(layout))
            {
                var at = on.Fence.Items.FindIndex(k => DesktopItemKeys.Comparer.Equals(k, key));
                if (at >= 0)
                {
                    places[key] = (on.Id, at);
                    break;
                }
            }
        }

        return places;
    }
}
