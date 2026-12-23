using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13004] [S-13006] [S-13009] [S-13022] The fences' routing: the fence a new item arrives in by its rules, what a
/// collecting fence takes in and lets go, and items let go laid on the free desktop.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>
    /// [S-13004] [S-19610] The id of the fence of <paramref name="view"/> a new <paramref name="item"/> arrives in by its rules:
    /// the first, in the view's order (<see cref="Holders"/>: the same whatever layout comes first or how each draws them),
    /// whose rules it matches (<see cref="FenceRules.Matches"/>); null when none takes it. [S-13023] A search fence holds no
    /// desktop item: never.
    /// </summary>
    public static string? Route(ViewState view, DesktopItem item)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(item);
        foreach (var (id, fence) in Holders(view))
        {
            if (fence.Source != FenceSource.Search && FenceRules.Matches(fence.Rules, item))
            {
                return id;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-15666] What <see cref="Collect"/> reads of the state besides the listing, as one text: every fence of each view that
    /// has a collecting or a search fence (its id, source, rules and items, in the view's order). <see cref="Collect"/> run
    /// once leaves nothing for a second run to do: while the stamp and the listing are the ones it ran on, it is not run
    /// again (an item taken out by hand changes the items, so it comes back while it matches). Null when no view has such a
    /// fence (nothing to collect).
    /// </summary>
    public static string? CollectStamp(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        System.Text.StringBuilder? stamp = null;
        foreach (var view in state.Views)
        {
            var fences = Holders(view).ToList();
            if (!fences.Exists(on => on.Fence.Source != FenceSource.Held))
            {
                continue;
            }

            stamp ??= new System.Text.StringBuilder();
            stamp.Append(view.Id).Append('\u001e');
            foreach (var on in fences)
            {
                var rules = on.Fence.Rules;
                stamp.Append(on.Id).Append('\u001f').Append(on.Fence.Source).Append('\u001f')
                    .AppendJoin(',', rules?.Types ?? []).Append('\u001f')
                    .AppendJoin(',', rules?.Extensions ?? []).Append('\u001f')
                    .Append(rules?.NameContains).Append('\u001f')
                    .AppendJoin('\u001f', on.Fence.Items).Append('\u001e');
            }
        }

        return stamp?.ToString();
    }

    /// <summary>
    /// [S-13022] [S-13023] Every fence made to show what its source says, against the desktop's <paramref name="listing"/>: a
    /// collecting fence (<see cref="FenceSource.Desktop"/>) takes in every listed item its rules match that no fence before
    /// it on that view holds (from the free desktop and from other fences, <see cref="MoveIn"/>, at its end), and lets go of
    /// a listed item its rules no longer match; a search fence (<see cref="FenceSource.Search"/>) holds no desktop item and
    /// lets go of any it held. What was let go is returned by layout, for the free desktop (the caller lays it at free spots,
    /// <see cref="LetGo"/>); an item another fence of that view holds now is not in it. Nothing listed is never taken: an
    /// item not in the listing stays for the reconcile ([S-13003]).
    /// </summary>
    public static IReadOnlyList<(Arrangement Layout, IReadOnlyList<string> Keys)> Collect(AppState state, IReadOnlyList<DesktopItem> listing, Func<string, WidgetInstance?>? icon = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(listing);
        var listed = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
        foreach (var item in listing)
        {
            listed.TryAdd(item.Key, item);
        }

        var released = new List<(Arrangement, IReadOnlyList<string>)>();
        foreach (var layout in state.Views.SelectMany(v => v.Layouts))
        {
            var letGo = new List<string>();
            foreach (var on in On(layout).ToList())
            {
                switch (on.Fence.Source)
                {
                    case FenceSource.Search when on.Fence.Items.Count > 0:
                        letGo.AddRange(on.Fence.Items);
                        on.Fence.Items.Clear();
                        break;

                    case FenceSource.Desktop:
                        var stale = on.Fence.Items.Where(key => listed.TryGetValue(key, out var item) && !FenceRules.Matches(on.Fence.Rules, item)).ToList();
                        if (stale.Count > 0)
                        {
                            on.Fence.Items.RemoveAll(stale.Contains);
                            letGo.AddRange(stale);
                        }

                        // Held before this one on the view: by an earlier fence (the first in the view's order keeps it).
                        var earlier = new HashSet<string>(DesktopItemKeys.Comparer);
                        foreach (var before in On(layout).TakeWhile(other => !ReferenceEquals(other.Widget, on.Widget)))
                        {
                            earlier.UnionWith(before.Fence.Items);
                        }

                        var wanted = DesktopItemOrder.Sort(listed.Values.Where(item => FenceRules.Matches(on.Fence.Rules, item)
                            && !earlier.Contains(item.Key) && !on.Fence.Items.Contains(item.Key, DesktopItemKeys.Comparer)));
                        if (wanted.Count > 0)
                        {
                            MoveIn(layout, on.Widget.Id, [.. wanted.Select(item => item.Key)], on.Fence.Items.Count, icon);
                        }

                        break;
                }
            }

            var held = Held(layout.View);
            var free = letGo.Where(key => !held.Contains(key)).Distinct(DesktopItemKeys.Comparer).ToList();
            if (free.Count > 0)
            {
                released.Add((layout, free));
            }
        }

        return released;
    }

    /// <summary>
    /// [S-13006] [S-13009] Lay <paramref name="items"/> on the free desktop of <paramref name="layout"/> by the widget grid's
    /// arrival rule ([S-11876], [S-11887]): centred on (<paramref name="x"/>, <paramref name="y"/>) or the free spot nearest
    /// it, one after another, else (no point) at the first free spots in reading order; never on a widget or another icon.
    /// Returns the items that found no spot (they stay off the free desktop; Add widget lists them).
    /// </summary>
    public static IReadOnlyList<DesktopItem> LayFree(
        Arrangement layout,
        IReadOnlyList<DesktopItem> items,
        double? x,
        double? y,
        ScreenMetrics screen,
        (double Width, double Height) cellDip,
        Func<DesktopItem, FracRect, WidgetInstance> create,
        Func<Arrangement, ArrangementMetrics>? metricsOf = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(create);
        if (!screen.IsUsable)
        {
            return items;
        }

        var size = DesktopGrid.IconSize(new SizeDip(cellDip.Width, cellDip.Height), screen);
        var occupied = Occupancy.Of(DesktopGrid.Occupied(layout), screen);
        var unplaced = new List<DesktopItem>();
        var shown = new HashSet<string>(DesktopViews.Shown(layout.View), DesktopItemKeys.Comparer);
        // [S-19610] Laid here; every other layout of the view gives it its own arrival on its grid, on the screen metricsOf
        // gives it (the display's that shows it, else its own grid's screen, ArrangementScreens.WriteScreen).
        var arrivals = new DesktopArrivals(new SizeDip(cellDip.Width, cellDip.Height), l => ReferenceEquals(l, layout) ? screen : ArrangementScreens.WriteScreen(l, metricsOf));
        foreach (var item in items)
        {
            // [S-13015] One icon per item on a view: one shown already keeps its place.
            if (!shown.Add(item.Key))
            {
                continue;
            }

            if (DesktopGrid.Arrive(occupied, size, x, y, screen) is { } spot)
            {
                arrivals.Join(create(item, spot), layout);
            }
            else
            {
                unplaced.Add(item);
            }
        }

        return unplaced;
    }

    /// <summary>
    /// [S-13022] [S-13043] <paramref name="items"/> let go by the fences of <paramref name="layout"/>: they leave every fence and
    /// their icons are laid again on the free desktop (<see cref="LayFree"/>: at the point, else the first free spots), never
    /// left where a fence had them. Returns the items that found no spot (Add widget lists them).
    /// </summary>
    public static IReadOnlyList<DesktopItem> LetGo(
        Arrangement layout,
        IReadOnlyList<DesktopItem> items,
        double? x,
        double? y,
        ScreenMetrics screen,
        (double Width, double Height) cellDip,
        Func<DesktopItem, FracRect, WidgetInstance> create,
        Func<Arrangement, ArrangementMetrics>? metricsOf = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(items);
        var keys = new HashSet<string>(items.Select(i => i.Key), DesktopItemKeys.Comparer);
        TakeOut(layout.View, keys);
        layout.View.RemoveAll(w => w.Config is IDesktopItemConfig { Item.Length: > 0 } c && keys.Contains(c.Item));
        return LayFree(layout, items, x, y, screen, cellDip, create, metricsOf);
    }

    /// <summary>
    /// [S-13009] [S-19610] The fence <paramref name="fenceId"/> leaves <paramref name="view"/> (every layout) and puts its items
    /// back where it stood on each layout: the icons it showed there stay on their cells (free icons now, exactly where they
    /// were; [S-19953] from a fence of another item size than the desktop's, in the desktop's box at the free spot nearest their
    /// cell), the ones it did not show there (scrolled away, rolled up) take the free spots nearest its corner there, on the
    /// screen <paramref name="screenOf"/> gives the layout (<paramref name="cellDip"/>: an icon's cell), none on another. An
    /// icon taken away with the fence (deleted with it) stays away. Returns how many icons found no free spot on a layout and
    /// stay where they were there (overlapping, as widgets may); 0 when the view has no such fence.
    /// </summary>
    public static int PutBack(ViewState view, string fenceId, Func<Arrangement, ScreenMetrics> screenOf, SizeDip cellDip)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(screenOf);
        if (view.Find(fenceId) is not { } widget)
        {
            return 0;
        }

        var stood = view.Layouts.Select(l => (Layout: l, Box: l.Find(fenceId)!.Rect, Ground: FenceCells.GroundOf(l.Find(fenceId)!))).ToList();
        view.Remove(fenceId);
        if (widget.Config is not IHoldsDesktopItems held || held.Items.Count == 0)
        {
            return 0;
        }

        var left = 0;
        foreach (var (layout, fence, ground) in stood)
        {
            var screen = screenOf(layout);
            var size = DesktopGrid.IconSize(cellDip, screen);
            var icons = IconsByKey(layout);
            var cells = FenceCells.Of(fence, held, screen, ground).Clamped(held.Items.Count);

            // [S-19953] The desktop's box and the fence's are one: what it showed stays exactly there. Else each takes the
            // desktop's box near its cell, those it showed first.
            var alike = Lattice.Same(cells.CellWidth, size.W) && Lattice.Same(cells.CellHeight, size.H);
            bool Shown(int index) => !Themia.Sdk.Bases.Head.RollUps.IsUp(held) && screen.IsUsable && cells.Shows(index);
            var away = held.Items
                .Select((key, i) => (Key: key, Index: i))
                .Where(p => icons.ContainsKey(p.Key) && !(alike && Shown(p.Index)))
                .OrderBy(p => Shown(p.Index) ? 0 : 1)
                .Select(p => (Icon: icons[p.Key], At: Shown(p.Index) ? FenceCells.Cell(cells, p.Index) : fence))
                .ToList();
            if (away.Count == 0)
            {
                continue;
            }

            if (!screen.IsUsable)
            {
                left += away.Count;
                continue;
            }

            var room = Occupancy.Of(DesktopGrid.Occupied(layout, away.Select(p => p.Icon.Id).ToHashSet(StringComparer.Ordinal)), screen);
            foreach (var (icon, at) in away)
            {
                if (DesktopGrid.Arrive(room, size, at.X + (size.W / 2), at.Y + (size.H / 2), screen) is { } spot)
                {
                    icon.Rect = spot;
                }
                else
                {
                    icon.Rect = icon.Rect with { W = size.W, H = size.H };
                    room.Add(icon.Rect);
                    left++;
                }
            }
        }

        return left;
    }
}
