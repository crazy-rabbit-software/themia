using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-20220] What a move of icons let go where it is now would give, for a move still held: nothing of it is stored.
/// </summary>
/// <param name="Target">The fence they land in; null: the free desktop.</param>
/// <param name="Rects">Where each moving icon and each icon of a fence the move changes stands, by widget id.</param>
/// <param name="Hidden">Those of them the fence does not show there.</param>
/// <param name="Landed">The moving icons the fence takes; the other moving icons are free.</param>
/// <param name="AtHead">[S-20461] Whether they land on its title bar, rolled up: at the end of its items.</param>
/// <param name="Free">[S-20904] Where letting go now puts the moving icons no fence takes, by widget id: as in <paramref name="Rects"/>, but beside a fence one stands on ([S-16463]).</param>
/// <param name="Counts">How many items each fence the move changes shows, by the fence's widget id.</param>
public sealed record FencePreview(
    FenceOn? Target,
    IReadOnlyDictionary<string, FracRect> Rects,
    IReadOnlySet<string> Hidden,
    IReadOnlySet<string> Landed,
    IReadOnlyDictionary<string, int> Counts,
    IReadOnlyDictionary<string, FracRect> Free,
    bool AtHead = false)
{
    /// <summary>[S-25127] Why it can't be let go here, in words: a fence would take a free one of them back at once. Null: it can.</summary>
    public string? Refused { get; init; }
}

/// <summary>[S-13041] [S-16461] [S-20220] Where a move of icons lands, decided and not written: the one rule of the drop and of what is shown before it.</summary>
public static partial class DesktopFences
{
    /// <summary>A landing decided: the icons that land in reading order, the fence that takes them, the new order of every fence it changes, the boxes of the free ones.</summary>
    private sealed record Landing(List<WidgetInstance> Icons, FenceOn? Target, FracRect Cell, Dictionary<string, List<string>> Items, Dictionary<string, FracRect> Free, bool AtHead);

    /// <summary>
    /// [S-24898] The fences that take nothing of a move of <paramref name="keys"/>, for <see cref="Preview"/>, <see cref="DropCell(FenceIndex, FracRect, ScreenMetrics, IReadOnlySet{string}, IReadOnlySet{string}?)"/>
    /// and <see cref="Land"/>: those <paramref name="searched"/>, and a collecting one whose rules do not match all of them (<see cref="FenceRules.Takes"/>).
    /// It would let go of them again after the drop, so it makes no room for them before it. What it holds already it keeps.
    /// </summary>
    public static IReadOnlySet<string>? Closed(FenceIndex fences, IEnumerable<string> keys, Func<string, DesktopItem> item, IReadOnlySet<string>? searched = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(item);
        List<DesktopItem>? items = null;
        HashSet<string>? closed = null;
        foreach (var on in fences.Fences.Where(on => on.Fence.Source == FenceSource.Desktop))
        {
            items ??= [.. keys.Select(item)];
            if (items.Exists(i => !FenceRules.Takes(on.Fence.Source, on.Fence.Rules, i) && !on.Fence.Items.Contains(i.Key, DesktopItemKeys.Comparer)))
            {
                (closed ??= new HashSet<string>(searched ?? new HashSet<string>(), StringComparer.Ordinal)).Add(on.Id);
            }
        }

        return closed ?? searched;
    }

    /// <summary>[S-21750] The key a fence holds <paramref name="icon"/> by: a desktop item's own, an own icon's.</summary>
    private static string KeyOf(WidgetInstance icon) => DesktopItemKeys.Of((IDesktopItemConfig)icon.Config);

    /// <summary>
    /// [S-13041] [S-16461] The landing of the widgets of <paramref name="landed"/> (widget id to the rect it was let go at), as
    /// <see cref="Land"/> says it; null where no icon lands. Reads the layout, writes nothing.
    /// </summary>
    /// <param name="tab">[S-25058] The tab the pointer is on (<see cref="FenceOn.Id"/>): it takes them, at the end of its items; null: what stands under them does.</param>
    /// <param name="clear">[S-16463] Whether a free icon steps off a fence it stands on: the drop's; a move still held keeps it under the pointer.</param>
    private static Landing? Decide(FenceIndex fences, IReadOnlyDictionary<string, FracRect> landed, string? held, ScreenMetrics screen, (double W, double H) box, IReadOnlySet<string>? searched, bool clear = true, (double X, double Y)? pointer = null, string? tab = null)
    {
        var layout = fences.Layout;
        var set = new HashSet<string>(landed.Keys, StringComparer.Ordinal);

        // The moving icons that land (both sources): not one its own moving fence carries.
        var icons = layout.Widgets
            .Where(w => set.Contains(w.Id) && w.Config is IDesktopItemConfig
                && !(fences.Holding(KeyOf(w)) is { } holder && set.Contains(holder.Widget.Id)))
            .OrderBy(w => landed[w.Id].Y).ThenBy(w => landed[w.Id].X).ThenBy(w => w.Id, StringComparer.Ordinal)
            .ToList();
        if (icons.Count == 0)
        {
            return null;
        }

        // [S-16461] The one decision: the held icon's landing (a card or a fence held: no fence takes the icons).
        var lead = held is null ? icons[0] : icons.Find(w => string.Equals(w.Id, held, StringComparison.Ordinal));
        var target = lead is null ? null : tab is null ? Under(fences, landed[lead.Id], screen, set, searched, pointer) : OnTab(fences, tab, set, searched);

        var keys = new HashSet<string>(icons.Select(KeyOf), DesktopItemKeys.Comparer);
        var items = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var on in fences.Fences.Where(on => on.Fence.Items.Exists(keys.Contains)))
        {
            items[on.Id] = [.. on.Fence.Items.Where(key => !keys.Contains(key))];
        }

        var free = icons;
        if (target is { } at)
        {
            // The block in reading order, the held icon on its cell where the fence's order allows it.
            var ahead = lead is null ? 0 : icons.IndexOf(lead);
            if (!items.TryGetValue(at.Fence.Id, out var into))
            {
                items[at.Fence.Id] = into = [.. at.Fence.Fence.Items];
            }

            into.InsertRange(at.AtHead ? into.Count : Math.Clamp(Math.Max(at.Layout.First, at.Slot - ahead), 0, into.Count), icons.Select(KeyOf));
            free = [];
        }

        // [S-19953] What is free now stands in the desktop's box, not in the box of a fence it left; an own icon no fence held
        // keeps the box of its own name lines.
        var boxes = free.ToDictionary(w => w.Id, w => landed[w.Id], StringComparer.Ordinal);
        TakeBox(boxes, [.. free.Where(w => !DesktopItemKeys.IsOwn(KeyOf(w)) || ((IDesktopItemConfig)w.Config).HeldLook is not null || fences.Holding(KeyOf(w)) is not null).Select(w => w.Id)], box, screen);

        // [S-16463] A free icon never stays under a fence: one whose centre stands on a fence steps to the nearest free cell.
        foreach (var icon in clear ? free.Where(w => OnFence(fences, boxes[w.Id], set)) : [])
        {
            var room = layout.Widgets.Where(w => !ReferenceEquals(w, icon) && (target is null || !icons.Contains(w)))
                .Select(w => FenceCells.Standing(boxes.TryGetValue(w.Id, out var now) ? now : landed.TryGetValue(w.Id, out now) ? now : w.Rect, w.Config, layout.Grid)).ToList();
            var from = boxes[icon.Id];
            if (DesktopGrid.NearestFree((from.W, from.H), from.X, from.Y, room, screen) is { } spot)
            {
                boxes[icon.Id] = spot;
            }
        }

        return new Landing(icons, target?.Fence, target is not { } cell ? default : cell.AtHead ? OverHead(cell.Fence, landed[lead!.Id], screen, pointer) : FenceCells.Cell(cell.Layout, cell.Slot), items, boxes, target?.AtHead == true);
    }

    /// <summary>
    /// [S-20461] [S-20463] Where the held icon at <paramref name="landing"/> is drawn over the title bar of the rolled-up fence
    /// <paramref name="on"/>: in the box of the icon alone (<see cref="DesktopLook.OnTitle"/>), on the grid's lines, with the part of it
    /// under the pointer (none: its middle) that the pointer holds the icon by, so a smaller box is never beside the pointer.
    /// </summary>
    private static FracRect OverHead(FenceOn on, FracRect landing, ScreenMetrics screen, (double X, double Y)? pointer)
    {
        var grid = GridGeometry.GridDims(screen);
        var (w, h) = DesktopGrid.IconSize(DesktopLook.OnTitle(on.Fence).Cell, screen);
        var (x, y) = pointer ?? (landing.X + (landing.W / 2), landing.Y + (landing.H / 2));
        var (across, down) = (Math.Clamp((x - landing.X) / landing.W, 0, 1), Math.Clamp((y - landing.Y) / landing.H, 0, 1));
        return new FracRect(Math.Round((x - (across * w)) * grid.Cols) / grid.Cols, Math.Round((y - (down * h)) * grid.Rows) / grid.Rows, w, h);
    }

    /// <summary>
    /// [S-20220] What letting go of the widgets of <paramref name="landed"/> (widget id to the rect the move has it at now) would
    /// give, by the drop's own decision and the fences' own lay: the fence that takes the icons with room made for them, a fence
    /// they left closed up. Null where the move carries no icon that lands. [S-20221] Nothing is written.
    /// </summary>
    /// <param name="pointer">[S-20461] Where the pointer holds it, as a fraction of the screen.</param>
    /// <param name="order">[S-13013] A fence's items as its standing sort orders them (what the host does with every change); null: as given.</param>
    public static FencePreview? Preview(FenceIndex fences, IReadOnlyDictionary<string, FracRect> landed, string? held, ScreenMetrics screen, (double W, double H) box,
        IReadOnlySet<string>? searched = null, Func<string, string, bool>? shows = null, Func<IHoldsDesktopItems, IReadOnlyList<string>, IReadOnlyList<string>>? order = null, (double X, double Y)? pointer = null, string? tab = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(landed);
        if (!screen.IsUsable || Decide(fences, landed, held, screen, box, searched, clear: false, pointer, tab) is not { } decided)
        {
            return null;
        }

        var rects = new Dictionary<string, FracRect>(decided.Free, StringComparer.Ordinal);
        var hidden = new HashSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var on in fences.Fences.Where(on => decided.Items.ContainsKey(on.Id)))
        {
            var items = (IReadOnlyList<string>)decided.Items[on.Id];
            items = order?.Invoke(on.Fence, items) ?? items;
            counts[on.Id] = shows is null ? items.Count : items.Count(key => shows(on.Id, key));
            foreach (var (key, rect, shown) in Stand(on, items, screen, shows))
            {
                if (fences.Icon(key) is not { } icon)
                {
                    continue;
                }

                rects[icon.Id] = rect;
                if (!shown)
                {
                    hidden.Add(icon.Id);
                }
            }
        }

        // The held icon never goes from under the pointer: where its place is one the fence scrolls to, it stands on the cell it is over,
        // [S-20461] over the title bar of a rolled-up fence where it is held, one open for now too.
        if (held is not null && (decided.AtHead || hidden.Contains(held)) && landed.ContainsKey(held))
        {
            hidden.Remove(held);
            rects[held] = decided.Cell;
        }

        var into = decided.Target is null ? [] : decided.Icons.Where(w => !decided.Free.ContainsKey(w.Id)).Select(w => w.Id);
        var moving = new HashSet<string>(landed.Keys, StringComparer.Ordinal);
        var free = decided.Free.Any(f => OnFence(fences, f.Value, moving)) ? Decide(fences, landed, held, screen, box, searched, clear: true, pointer, tab)!.Free : decided.Free;
        return new FencePreview(decided.Target, rects, hidden, into.ToHashSet(StringComparer.Ordinal), counts, free, decided.AtHead);
    }

    /// <summary>
    /// [S-24268] Where the icons of the fences in <paramref name="sized"/> (the fence's widget id to the box a resize still held shows it
    /// in) stand in that box, by the fences' own lay: what <see cref="Lay"/> stores once it is let go. Null with no fence among them.
    /// Nothing is written.
    /// </summary>
    public static FencePreview? Resized(FenceIndex fences, IReadOnlyDictionary<string, FracRect> sized, ScreenMetrics screen, Func<string, string, bool>? shows = null)
    {
        ArgumentNullException.ThrowIfNull(fences);
        ArgumentNullException.ThrowIfNull(sized);
        if (!screen.IsUsable || !fences.Fences.Any(on => sized.ContainsKey(on.Widget.Id)))
        {
            return null;
        }

        var rects = new Dictionary<string, FracRect>(StringComparer.Ordinal);
        var hidden = new HashSet<string>(StringComparer.Ordinal);
        foreach (var on in fences.Fences.Where(on => sized.ContainsKey(on.Widget.Id)))
        {
            foreach (var (key, rect, shown) in Stand(on, on.Fence.Items, screen, shows, FenceCells.Snap(FenceCells.Landed(on.Widget, sized[on.Widget.Id]), screen)))
            {
                if (fences.Icon(key) is not { } icon)
                {
                    continue;
                }

                rects[icon.Id] = rect;
                if (!shown)
                {
                    hidden.Add(icon.Id);
                }
            }
        }

        return new FencePreview(null, rects, hidden, new HashSet<string>(), new Dictionary<string, int>(), new Dictionary<string, FracRect>());
    }

    /// <summary>
    /// [S-24268] Whether an icon goes from <paramref name="was"/> to <paramref name="now"/> with its fence's edge, at once: another size, or
    /// the same place of a fence whose corner moved. Otherwise it goes to another place of it, and glides there.
    /// </summary>
    public static bool Carried(FracRect was, FracRect now, FracRect fenceWas, FracRect fenceNow)
        => !Lattice.Same(was with { X = 0, Y = 0 }, now with { X = 0, Y = 0 })
            || Lattice.Same(was with { X = was.X + fenceNow.X - fenceWas.X, Y = was.Y + fenceNow.Y - fenceWas.Y }, now);

    /// <summary>
    /// [S-19953] The icons <paramref name="ids"/> of <paramref name="boxes"/>, free where they stand, in the desktop's icon box
    /// <paramref name="box"/>: one of another box (it left a fence with an item size of its own) keeps its corner and takes the
    /// desktop's size; several keep their arrangement at it (<see cref="DesktopGrid.Rescale"/>), so none covers another. An icon
    /// of that box is not touched.
    /// </summary>
    private static void TakeBox(Dictionary<string, FracRect> boxes, IReadOnlyList<string> ids, (double W, double H) box, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !(box.W > 0) || !(box.H > 0))
        {
            return;
        }

        var (cols, rows) = GridGeometry.GridDims(screen);
        (int Across, int Down) CellsOf(double w, double h) => ((int)Math.Round(w * cols), (int)Math.Round(h * rows));
        var free = CellsOf(box.W, box.H);
        foreach (var same in ids.Where(id => CellsOf(boxes[id].W, boxes[id].H) != free).GroupBy(id => CellsOf(boxes[id].W, boxes[id].H)).ToList())
        {
            var from = same.ToList();
            IReadOnlyList<FracRect> sized = from.Count == 1
                ? [GridGeometry.Clamp(boxes[from[0]] with { W = box.W, H = box.H }, screen)]
                : DesktopGrid.Rescale([.. from.Select(id => boxes[id])], [], (boxes[from[0]].W, boxes[from[0]].H), box, screen);
            for (var i = 0; i < from.Count; i++)
            {
                boxes[from[i]] = sized[i];
            }
        }
    }

    /// <summary>
    /// [S-20224] The part of a List's row <paramref name="row"/> its move carries: as wide as a free icon
    /// (<paramref name="width"/>), on the grid's lines, round the place it was grabbed at (<paramref name="grabX"/>, a fraction of
    /// the screen as the row is). A row is as wide as its fence, so moved whole it stood a fence's width off the pointer as soon
    /// as it was an icon, and landed by a middle the pointer was nowhere near.
    /// </summary>
    public static FracRect Grip(FracRect row, double grabX, double width, ScreenMetrics screen)
    {
        if (!screen.IsUsable || !(width > 0) || width >= row.W)
        {
            return row;
        }

        var grid = GridGeometry.GridDims(screen);
        var left = Math.Round((grabX - (width / 2) - row.X) * grid.Cols) / grid.Cols;
        return row with { X = row.X + Math.Clamp(left, 0, row.W - width), W = width };
    }
}
