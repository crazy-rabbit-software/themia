using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-13041] [S-16461] [S-20220] Where a move of icons lands, decided and not written: the one rule of the drop and of what is shown before it.</summary>
public static partial class DesktopFences
{
    /// <summary>A landing decided: the icons that land in reading order, the fence that takes them, the new order of every fence it changes, the boxes of the free ones.</summary>
    private sealed record Landing(List<WidgetInstance> Icons, FenceOn? Target, FracRect Cell, Dictionary<string, List<string>> Items, Dictionary<string, FracRect> Free);

    private static string KeyOf(WidgetInstance icon) => ((IDesktopItemConfig)icon.Config).Item;

    /// <summary>
    /// [S-13041] [S-16461] The landing of the widgets of <paramref name="landed"/> (widget id to the rect it was let go at), as
    /// <see cref="Land"/> says it; null where no icon lands. Reads the layout, writes nothing.
    /// </summary>
    /// <param name="clear">[S-16463] Whether a free icon steps off a fence it stands on: the drop's; a move still held keeps it under the pointer.</param>
    private static Landing? Decide(FenceIndex fences, IReadOnlyDictionary<string, FracRect> landed, string? held, ScreenMetrics screen, (double W, double H) box, IReadOnlySet<string>? searched, bool clear = true)
    {
        var layout = fences.Layout;
        var set = new HashSet<string>(landed.Keys, StringComparer.Ordinal);

        // The moving icons that land (both sources): not one its own moving fence carries.
        var icons = layout.Widgets
            .Where(w => set.Contains(w.Id) && w.Config is IDesktopItemConfig config
                && !(config.Item.Length > 0 && fences.Holding(config.Item) is { } holder && set.Contains(holder.Widget.Id)))
            .OrderBy(w => landed[w.Id].Y).ThenBy(w => landed[w.Id].X).ThenBy(w => w.Id, StringComparer.Ordinal)
            .ToList();
        if (icons.Count == 0)
        {
            return null;
        }

        // [S-16461] The one decision: the held icon's landing (a card or a fence held: no fence takes the icons).
        var lead = held is null ? icons[0] : icons.Find(w => string.Equals(w.Id, held, StringComparison.Ordinal));
        var target = lead is null ? null : Under(fences, landed[lead.Id], screen, set, searched);

        var keyed = icons.Where(w => KeyOf(w).Length > 0).ToList();
        var keys = new HashSet<string>(keyed.Select(KeyOf), DesktopItemKeys.Comparer);
        var items = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var on in fences.Fences.Where(on => on.Fence.Items.Exists(keys.Contains)))
        {
            items[on.Widget.Id] = [.. on.Fence.Items.Where(key => !keys.Contains(key))];
        }

        var free = icons;
        if (target is { } at)
        {
            // The block in reading order, the held icon on its cell where the fence's order allows it.
            var ahead = lead is null ? 0 : keyed.Count(w => icons.IndexOf(w) < icons.IndexOf(lead));
            if (!items.TryGetValue(at.Fence.Widget.Id, out var into))
            {
                items[at.Fence.Widget.Id] = into = [.. at.Fence.Fence.Items];
            }

            into.InsertRange(Math.Clamp(Math.Max(at.Layout.First, at.Slot - ahead), 0, into.Count), keyed.Select(KeyOf));
            free = [.. icons.Except(keyed)];
        }

        // [S-19953] What is free now stands in the desktop's box, not in the box of a fence it left.
        var boxes = free.ToDictionary(w => w.Id, w => landed[w.Id], StringComparer.Ordinal);
        TakeBox(boxes, [.. free.Where(w => KeyOf(w).Length > 0).Select(w => w.Id)], box, screen);

        // [S-16463] A free icon never stays under a fence: one whose centre stands on a fence steps to the nearest free cell.
        foreach (var icon in clear ? free.Where(w => OnFence(fences, boxes[w.Id], set)) : [])
        {
            var room = layout.Widgets.Where(w => !ReferenceEquals(w, icon) && (target is null || !keyed.Contains(w)))
                .Select(w => FenceCells.Standing(boxes.TryGetValue(w.Id, out var now) ? now : landed.TryGetValue(w.Id, out now) ? now : w.Rect, w.Config, layout.Grid)).ToList();
            var from = boxes[icon.Id];
            if (DesktopGrid.NearestFree((from.W, from.H), from.X, from.Y, room, screen) is { } spot)
            {
                boxes[icon.Id] = spot;
            }
        }

        return new Landing(icons, target?.Fence, target is { } cell ? FenceCells.Cell(cell.Layout, cell.Slot) : default, items, boxes);
    }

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
}
