using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-24490] [S-24495] Desktop items placed on a view where a drop or a paste says, no file touched: one the view does not show
/// gets its icon there, one it shows has its icon moved there. Into a fence or free by the desktop's one landing
/// (<see cref="DesktopFences.Land"/>), each on a free spot of the icon grid by the arrivals' rule (<see cref="DesktopGrid"/>).
/// </summary>
public static class DesktopPlacing
{
    /// <summary>
    /// Place the items <paramref name="keys"/> on <paramref name="layout"/>, beside each other in their order. Returns how
    /// many it did not show before.
    /// </summary>
    /// <param name="at">Where they were let go, as a fraction of <paramref name="screen"/>; null for a paste that names no place:
    /// what the view shows stays where it is and the rest takes the first free spots; with a <paramref name="fence"/>, all it does not
    /// hold go to its end.</param>
    /// <param name="fence">The fence they were let go on (its widget id); null for the free desktop.</param>
    /// <param name="box">The desktop's icon box on <paramref name="screen"/>.</param>
    /// <param name="icon">A new icon of an item; null where none can be made.</param>
    /// <param name="searched">[S-18810] The fences whose search holds words: what is dropped on one goes to its end.</param>
    public static int Place(Arrangement layout, IReadOnlyList<string> keys, (double X, double Y)? at, string? fence, ScreenMetrics screen, (double W, double H) box,
        Func<string, WidgetInstance?> icon, IReadOnlySet<string>? searched = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(icon);
        if (!screen.IsUsable)
        {
            return 0;
        }

        var shown = DesktopViews.Shown(layout.View);
        var asked = keys.Where(DesktopItemKeys.IsValid).Distinct(DesktopItemKeys.Comparer).ToList();
        var added = asked.Count(key => !shown.Contains(key));
        if (at is null)
        {
            asked.RemoveAll(key => fence is null ? shown.Contains(key) : DesktopFences.Holding(layout, key)?.Widget.Id == fence);
        }

        if (fence is not null && at is null)
        {
            _ = DesktopFences.MoveIn(layout, fence, asked, int.MaxValue, icon); // ignore: how many are new is counted above
            return added;
        }

        var placed = new List<WidgetInstance>(asked.Count);
        foreach (var key in asked)
        {
            if ((layout.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, key)) ?? Made(key)) is { } widget)
            {
                placed.Add(widget);
            }
        }

        if (placed.Count == 0)
        {
            return 0;
        }

        var ids = placed.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);

        // The box under the pointer, on the grid: where the first of them is held.
        FracRect? held = at is { } p
            ? DesktopGrid.Drop([new FracRect(0, 0, box.W, box.H)], 0, p.X - (box.W / 2), p.Y - (box.H / 2), screen)[0]
            : null;
        if (fence is not null && held is { } over)
        {
            // Read in order from the cell under the pointer; the fence lays each on a cell of its own.
            var cell = DesktopFences.DropCell(FenceIndex.Of(layout), over, screen, ids, searched);
            var block = IconBlocks.Block(placed.Count, box);
            for (var i = 0; i < placed.Count; i++)
            {
                placed[i].Rect = new FracRect(cell.X + block[i].X, cell.Y + block[i].Y, box.W, box.H);
            }
        }
        else
        {
            var room = DesktopGrid.Occupied(layout, ids);
            foreach (var widget in placed)
            {
                // With no free spot left it stands where it was dropped, over what is there.
                var spot = DesktopGrid.Arrive(room, box, at?.X, at?.Y, screen, IconCells.Of(layout, screen)) ?? held ?? new FracRect(0, 0, box.W, box.H);
                widget.Rect = spot;
            }
        }

        _ = DesktopFences.Land(layout, ids, placed[0].Id, screen, box, searched, at); // ignore: how many changed their fence

        // A fence takes what is let go anywhere on it, its title bar included.
        if (fence is not null)
        {
            var outside = placed.Select(w => ((IDesktopItemConfig)w.Config).Item)
                .Where(key => DesktopFences.Holding(layout, key)?.Widget.Id != fence).ToList();
            _ = DesktopFences.MoveIn(layout, fence, outside, int.MaxValue, icon); // ignore: as above
        }

        return added;

        WidgetInstance? Made(string key)
        {
            if (icon(key) is not { } made)
            {
                added--;
                return null;
            }

            layout.View.Add(made);
            return made;
        }
    }
}
