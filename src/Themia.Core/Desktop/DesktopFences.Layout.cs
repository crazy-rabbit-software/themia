using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13007] [S-13008] [S-13040]..[S-13043] The fences' layout on the desktop icon grid: a fence's rect from a drawn
/// rectangle or round icons, every fence and its icons laid on its cells, what it does not show, the paint order, and the
/// one drop computation with a move let go landing icons in a fence or out of one.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>
    /// [S-13008] The rect of a fence made round <paramref name="icons"/> (the selected free icons' rects on a display of
    /// <paramref name="screen"/>): their bounding box with the title bar added above it, at least the size that shows all
    /// <paramref name="count"/> items without scrolling (<see cref="FenceGrid.Around"/>; <paramref name="cell"/> the icon's
    /// box in DIPs), snapped out to whole grid cells and kept on the display. Null with no icon or no usable screen.
    /// </summary>
    public static FracRect? AroundIcons(IReadOnlyList<FracRect> icons, int count, SizeDip cell, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(icons);
        if (icons.Count == 0 || !screen.IsUsable)
        {
            return null;
        }

        var title = FenceCells.TitleHeight(screen) * screen.Height;
        var left = icons.Min(r => r.X) * screen.Width;
        var top = icons.Min(r => r.Y) * screen.Height;
        var right = icons.Max(r => r.X + r.W) * screen.Width;
        var bottom = icons.Max(r => r.Y + r.H) * screen.Height;
        var need = FenceGrid.Around(count, cell);
        var width = Math.Max(right - left, need.Width);
        var height = Math.Max(bottom - top + title, need.Height - FenceGrid.TitleDip + title);
        var y = Math.Max(0, top - title);
        return Snap(new FracRect(left / screen.Width, y / screen.Height, width / screen.Width, height / screen.Height), screen);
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
    /// rect is its title bar's grid rows and whole boxes under it (<see cref="FenceCells.Snap(WidgetInstance, IHoldsDesktopItems, ScreenMetrics)"/>), [S-20210] a block between two on a Transparent fence; its scroll (the view's, never
    /// written here) is shown between the top and its last row there; and each item's icon stands on its cell, in the fence's order, where the body shows it, or
    /// tucked in the fence's corner where it does not (scrolled away, rolled up: drawn by no surface, <see cref="Hidden"/>).
    /// A search fence holds nothing. Runs in every change of the state (the host's). Returns whether anything changed.
    /// </summary>
    /// <param name="shows">[S-18810] Which of a fence's items its head's search finds (the fence's id, the item's key); null:
    /// no fence is searched. A searched fence lays the items it finds on its first cells, in its order, and tucks the rest.</param>
    public static bool Lay(ViewLayout layout, ScreenMetrics screen, Func<string, string, bool>? shows = null)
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

            var snapped = FenceCells.Snap(on.Widget, on.Fence, screen);
            if (!Lattice.Same(snapped, on.Widget.Rect))
            {
                on.Widget.Rect = snapped;
                changed = true;
            }

            // [S-19610] The scroll is the view's: each layout shows it clamped to what its own box scrolls, and writes it not.
            var slots = Slots(on.Fence.Items, ShowsOf(on, shows));
            var cells = FenceCells.Of(on.Widget, on.Fence, screen).Clamped(slots.Count(s => s >= 0));
            for (var i = 0; i < on.Fence.Items.Count; i++)
            {
                var icon = icons[on.Fence.Items[i]];
                var rect = slots[i] >= 0 && cells.Shows(slots[i]) ? FenceCells.Cell(cells, slots[i]) : Tucked(on.Widget.Rect, (cells.CellWidth, cells.CellHeight));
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
    /// [S-13012] [S-19610] Roll <paramref name="fence"/> up to its title bar or unroll it: its config alone, so on every layout
    /// of its view at once; no layout's box changes (each keeps the open one, which the fence stands in the title rows of
    /// while rolled up, <see cref="FenceCells.Standing(FracRect, WidgetConfig, GridSpace)"/>), so unrolled it is the height it
    /// had on each. Returns whether it changed.
    /// </summary>
    public static bool RollUp(IHoldsDesktopItems fence, bool rolledUp)
    {
        ArgumentNullException.ThrowIfNull(fence);
        if (fence.RolledUp == rolledUp)
        {
            return false;
        }

        fence.RolledUp = rolledUp;
        return true;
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

    /// <summary>[S-18810] The search of the fence <paramref name="on"/>, from every fence's (<paramref name="shows"/>), or null.</summary>
    private static Func<string, bool>? ShowsOf(FenceOn on, Func<string, string, bool>? shows)
        => shows is null ? null : key => shows(on.Widget.Id, key);

    /// <summary>Where an item's icon waits while its fence does not show it: the fence's corner, inside the fence.</summary>
    private static FracRect Tucked(FracRect fence, (double W, double H) box)
        => new(fence.X, fence.Y, Math.Min(box.W, fence.W), Math.Min(box.H, fence.H));

    /// <summary>
    /// [S-13042] [S-13043] The widget ids of the icons <paramref name="layout"/>'s fences do not show now (scrolled away, rolled
    /// up): no surface draws them, nothing selects them.
    /// </summary>
    public static HashSet<string> Hidden(ViewLayout layout, ScreenMetrics screen, Func<string, string, bool>? shows = null)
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
            if (on.Fence.RolledUp || !screen.IsUsable)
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
    public static List<WidgetInstance> PaintOrder(ViewLayout layout) => PaintOrder(FenceIndex.Of(layout));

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
    /// body's cells; a fence <paramref name="moving"/> carries, a rolled-up or a search fence aside) the cell of the place it
    /// takes there: the cell under it, never past the items that stay (a fence fills its cells in order) nor a row the body
    /// does not show. Anywhere else the landing itself. Both are cells of the one grid.
    /// </summary>
    public static FracRect DropCell(ViewLayout layout, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving)
        => DropCell(FenceIndex.Of(layout), landing, screen, moving);

    /// <summary>[S-15666] The one drop computation over a view whose fences were already looked up (a move asks it at every step).</summary>
    /// <param name="searched">[S-18810] The fences whose head's search holds words: they take no drop while it does (what they
    /// show is not their order).</param>
    public static FracRect DropCell(FenceIndex fences, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving, IReadOnlySet<string>? searched = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(moving);
        return Under(fences, landing, screen, moving, searched) is { } at ? FenceCells.Cell(at.Layout, at.Slot) : landing;
    }

    /// <summary>
    /// [S-13041] The fence whose body <paramref name="landing"/>'s centre is on (the topmost), its layout and the place a drop
    /// there takes; null for none. [S-19952] A landing whose corner is on a cell's corner stands for that cell whatever its own
    /// box is: a move puts the held icon there (<see cref="DropCell(FenceIndex, FracRect, ScreenMetrics, IReadOnlySet{string}, IReadOnlySet{string}?)"/>)
    /// still at its own size, and the centre of a large icon on a small cell is over another one.
    /// </summary>
    private static (FenceOn Fence, FenceGrid.Layout Layout, int Slot)? Under(FenceIndex fences, FracRect landing, ScreenMetrics screen, IReadOnlySet<string> moving, IReadOnlySet<string>? searched = null)
    {
        if (!screen.IsUsable || !landing.IsFinite)
        {
            return null;
        }

        var (cx, cy) = (landing.X + (landing.W / 2), landing.Y + (landing.H / 2));
        for (var f = fences.Fences.Count - 1; f >= 0; f--)
        {
            var on = fences.Fences[f];
            if (moving.Contains(on.Widget.Id) || on.Fence.RolledUp || on.Fence.Source == FenceSource.Search || searched?.Contains(on.Widget.Id) == true)
            {
                continue;
            }

            var cells = FenceCells.Of(on.Widget, on.Fence, screen).Clamped(on.Fence.Items.Count);
            var slot = OnCorner(cells, landing) is var corner and >= 0 ? corner : cells.SlotAt(cx, cy);
            if (slot < 0)
            {
                continue;
            }

            var staying = on.Fence.Items.Count(key => !(fences.Icon(key) is { } icon && moving.Contains(icon.Id)));
            var first = cells.First;
            var last = first + Math.Max(0, cells.Shown - 1);
            return (on, cells, Math.Clamp(Math.Min(slot, staying), first, last));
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
    /// fence's body, every desktop item's icon it carries is that fence's, the block in reading order from the place the held
    /// icon's cell stands for (<see cref="DropCell"/>), leaving any fence it was in, each on a cell of its own when the fence
    /// is laid, however many: one whose box was still outside the fence included ([S-16462]: a fence too small for them all
    /// takes them all and scrolls by rows to the rest). Dropped anywhere else, none is a fence's: each is a free icon where it
    /// stands ([S-16463]), and one whose centre stands on a fence (its box entered it before the pointer) steps to the nearest
    /// free cell, so no free icon is left under a fence. Never by an icon's own box (before 2026-11-23 each icon landed by
    /// its own centre, so one of several stayed outside: owner, "sometimes when one desktop icon enters first before the mouse
    /// entered it does not move one of the widgets inside"). An icon carried with its own fence stays in it; an own icon is
    /// never a fence's. [S-19953] A free icon takes the desktop's own box <paramref name="box"/> (an icon that left a fence of
    /// another item size, <see cref="TakeBox"/>). The caller lays the fences after (<see cref="Lay"/>). Returns how many icons changed fence, place in
    /// one, or stepped off a fence.
    /// </summary>
    public static int Land(ViewLayout layout, IReadOnlyCollection<string> moved, string? held, ScreenMetrics screen, (double W, double H) box, Func<ViewLayout, LayoutMetrics>? metricsOf = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moved);
        var set = new HashSet<string>(moved, StringComparer.Ordinal);
        var fences = FenceIndex.Of(layout);

        // The moving icons that land (both sources): not one its own moving fence carries.
        var icons = layout.Widgets
            .Where(w => set.Contains(w.Id) && w.Config is IDesktopItemConfig config
                && !(config.Item.Length > 0 && fences.Holding(config.Item) is { } holder && set.Contains(holder.Widget.Id)))
            .OrderBy(w => w.Rect.Y).ThenBy(w => w.Rect.X).ThenBy(w => w.Id, StringComparer.Ordinal)
            .ToList();
        if (icons.Count == 0)
        {
            return 0;
        }

        // [S-16461] The one decision: the held icon's landing (a card or a fence held: no fence takes the icons).
        var lead = held is null ? icons[0] : icons.Find(w => string.Equals(w.Id, held, StringComparison.Ordinal));
        var target = lead is null ? null : Under(fences, lead.Rect, screen, set);

        var keyed = icons.Where(w => ((IDesktopItemConfig)w.Config).Item.Length > 0).ToList();
        string KeyOf(WidgetInstance w) => ((IDesktopItemConfig)w.Config).Item;
        var before = Places(layout, keyed.Select(KeyOf));
        var rects = icons.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
        TakeOut(layout.View, keyed.Select(KeyOf));
        var inFence = new HashSet<string>(StringComparer.Ordinal);
        if (target is { } at)
        {
            // The block in reading order, the held icon on its cell where the fence's order allows it.
            var ahead = lead is null ? 0 : keyed.Count(w => icons.IndexOf(w) < icons.IndexOf(lead));
            var first = at.Layout.First;
            var items = at.Fence.Fence.Items;
            var start = Math.Clamp(Math.Max(first, at.Slot - ahead), 0, items.Count);
            items.InsertRange(start, keyed.Select(KeyOf));
            inFence.UnionWith(keyed.Select(w => w.Id));
        }

        // [S-19953] What is free now stands in the desktop's box, not in the box of a fence it left.
        TakeBox([.. keyed.Where(w => !inFence.Contains(w.Id))], box, screen);

        // [S-16463] A free icon never stays under a fence: one whose centre stands on a fence steps to the nearest free cell.
        foreach (var icon in icons.Where(w => !inFence.Contains(w.Id) && OnFence(fences, w.Rect, set)))
        {
            var room = layout.Widgets.Where(w => !ReferenceEquals(w, icon) && !inFence.Contains(w.Id)).Select(w => FenceCells.Standing(w, layout.Grid)).ToList();
            if (DesktopGrid.NearestFree((icon.Rect.W, icon.Rect.H), icon.Rect.X, icon.Rect.Y, room, screen) is { } free)
            {
                icon.Rect = free;
            }
        }

        var after = Places(layout, keyed.Select(KeyOf));

        // [S-19610] Membership is the view's: an icon that left its fence here is free on every other layout too, where it
        // stood on that fence's cell; there it takes a free spot by the arrival rule. One that went in is laid by the fence
        // there (the caller lays every layout's fences).
        var left = keyed.Where(w => before[KeyOf(w)].Fence is not null && after[KeyOf(w)].Fence is null).Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
        if (left.Count > 0)
        {
            foreach (var other in layout.View.Layouts.Where(l => !ReferenceEquals(l, layout)))
            {
                var there = LayoutScreens.WriteScreen(other, metricsOf);
                DesktopArrivals.StandFree(other, left, there, BoxOn(box, screen, there));
            }
        }

        return icons.Count(w => Changed(w) || !Lattice.Same(rects[w.Id], w.Rect));
        bool Changed(WidgetInstance w) => KeyOf(w).Length > 0 && before[KeyOf(w)] != after[KeyOf(w)];
    }

    /// <summary>
    /// [S-19953] <paramref name="icons"/>, free where they stand, in the desktop's icon box <paramref name="box"/>: one of
    /// another box (it left a fence with an item size of its own) keeps its corner and takes the desktop's size; several keep
    /// their arrangement at it (<see cref="DesktopGrid.Rescale"/>), so none covers another. An icon of that box is not touched.
    /// </summary>
    private static void TakeBox(IReadOnlyList<WidgetInstance> icons, (double W, double H) box, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !(box.W > 0) || !(box.H > 0))
        {
            return;
        }

        var (cols, rows) = GridGeometry.GridDims(screen);
        (int Across, int Down) CellsOf(double w, double h) => ((int)Math.Round(w * cols), (int)Math.Round(h * rows));
        var free = CellsOf(box.W, box.H);
        foreach (var same in icons.Where(w => CellsOf(w.Rect.W, w.Rect.H) != free).GroupBy(w => CellsOf(w.Rect.W, w.Rect.H)).ToList())
        {
            var from = same.ToList();
            IReadOnlyList<FracRect> sized = from.Count == 1
                ? [GridGeometry.Clamp(from[0].Rect with { W = box.W, H = box.H }, screen)]
                : DesktopGrid.Rescale([.. from.Select(w => w.Rect)], [], (from[0].Rect.W, from[0].Rect.H), box, screen);
            for (var i = 0; i < from.Count; i++)
            {
                from[i].Rect = sized[i];
            }
        }
    }

    /// <summary>The icon box <paramref name="box"/> of <paramref name="screen"/> on <paramref name="other"/>: as many whole grid cells there.</summary>
    private static (double W, double H) BoxOn((double W, double H) box, ScreenMetrics screen, ScreenMetrics other)
    {
        if (!screen.IsUsable || !other.IsUsable)
        {
            return box;
        }

        var (here, there) = (GridGeometry.GridDims(screen), GridGeometry.GridDims(other));
        return (Math.Round(box.W * here.Cols) / there.Cols, Math.Round(box.H * here.Rows) / there.Rows);
    }

    /// <summary>[S-16463] Whether <paramref name="rect"/>'s centre stands on a fence of <paramref name="fences"/> that does not move (its title bar or body).</summary>
    private static bool OnFence(FenceIndex fences, FracRect rect, IReadOnlySet<string> moving)
    {
        var (cx, cy) = (rect.X + (rect.W / 2), rect.Y + (rect.H / 2));
        return fences.Fences.Any(on => !moving.Contains(on.Widget.Id)
            && FenceCells.Standing(on.Widget, fences.Layout.Grid) is var r && cx > r.X && cx < r.Right && cy > r.Y && cy < r.Bottom);
    }

    /// <summary>Where each of <paramref name="keys"/> stands among <paramref name="layout"/>'s fences: the fence's id and the place, or none.</summary>
    private static Dictionary<string, (string? Fence, int At)> Places(ViewLayout layout, IEnumerable<string> keys)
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
                    places[key] = (on.Widget.Id, at);
                    break;
                }
            }
        }

        return places;
    }
}
