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
    /// [S-24953] The fence a new <paramref name="item"/> arrives in by its rules, on whichever view: one of the view it appears in
    /// (<paramref name="first"/>), else the first of another view, in the views' order, whose rules name it. A fence of all items
    /// ([S-24808]) is its own view's alone: it would take every file from the view the user has open.
    /// </summary>
    public static (ViewState View, string Fence)? Route(AppState state, ViewState first, DesktopItem item)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (Route(first, item) is { } here)
        {
            return (first, here);
        }

        foreach (var view in state.Views.Where(view => !ReferenceEquals(view, first)))
        {
            foreach (var (id, fence) in Holders(view))
            {
                if (fence.Source != FenceSource.Search && Names(fence, item))
                {
                    return (view, id);
                }
            }
        }

        return null;
    }

    /// <summary>[S-24953] Whether <paramref name="fence"/>'s rules take <paramref name="item"/> from another view: by what it is, never because they take all.</summary>
    private static bool Names(IHoldsDesktopItems fence, DesktopItem item) => !fence.Rules.Everything && FenceRules.Matches(fence.Rules, item);

    /// <summary>
    /// [S-15666] What <see cref="Collect"/> reads of the state besides the listing, as one text: every fence of each view that
    /// has a collecting or a search fence (its id, source, rules and items, in the view's order). <see cref="Collect"/> run
    /// once leaves nothing for a second run to do: while the stamp and the listing are the ones it ran on, it is not run
    /// again. Null when no view has such a
    /// fence (nothing to collect).
    /// </summary>
    public static string? CollectStamp(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.Views.SelectMany(Holders).Any(on => on.Fence.Source != FenceSource.Held))
        {
            return null;
        }

        var stamp = new System.Text.StringBuilder();
        foreach (var view in state.Views)
        {
            var fences = Holders(view).ToList();
            stamp.Append(view.Id).Append('\u001e');
            foreach (var on in fences)
            {
                var rules = on.Fence.Rules;
                stamp.Append(on.Id).Append('\u001f').Append(on.Fence.Source).Append('\u001f')
                    .AppendJoin(',', rules?.Types ?? []).Append('\u001f')
                    .AppendJoin(',', rules?.Extensions ?? []).Append('\u001f')
                    .Append(rules?.NameContains).Append('\u001f')
                    .Append(rules?.Everything).Append('\u001f')
                    .AppendJoin('\u001f', on.Fence.Items).Append('\u001e');
            }

            // [S-24953] A fence of all items takes what joins its view.
            if (fences.Exists(on => on.Fence is { Source: FenceSource.Desktop, Rules.Everything: true }))
            {
                stamp.AppendJoin('\u001f', DesktopViews.Shown(view).Order(StringComparer.Ordinal)).Append('\u001e');
            }
        }

        return stamp.ToString();
    }

    /// <summary>
    /// [S-13022] [S-13023] Every fence made to show what its source says, against the desktop's <paramref name="listing"/>: a
    /// collecting fence (<see cref="FenceSource.Desktop"/>) takes in every listed item its rules match that no other fence of
    /// that view holds (<see cref="MoveIn"/>, at its end; [S-25126] one the user put into another fence stays there), and lets go of
    /// a listed item its rules no longer match; a search fence (<see cref="FenceSource.Search"/>) holds no desktop item and
    /// lets go of any it held. [S-24953] From another view it takes the free icons its rules name (<see cref="Names"/>), never one a fence
    /// there holds: an icon is its fence's, so of two collecting fences on two views the one that has it keeps it, and of two that
    /// both want a free one the first takes it, in the views' order. What was let go is returned by layout, for the free desktop (the caller lays it at free spots,
    /// <see cref="LetGo"/>); an item another fence holds now is not in it. Nothing listed is never taken: an
    /// item not in the listing stays for the reconcile ([S-13003]). [S-24898] An own icon (a contact, a drive) is on no listing: <paramref name="own"/>
    /// says what it is to the rules, and a collecting fence lets go of it too where they do not match it.
    /// </summary>
    public static IReadOnlyList<(Arrangement Layout, IReadOnlyList<string> Keys)> Collect(
        AppState state,
        IReadOnlyList<DesktopItem> listing,
        Func<string, WidgetInstance?>? icon = null,
        Func<string, DesktopItem>? own = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(listing);
        var listed = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
        foreach (var item in listing)
        {
            listed.TryAdd(item.Key, item);
        }

        DesktopItem? Known(string key) => listed.TryGetValue(key, out var item) ? item : DesktopItemKeys.IsOwn(key) ? own?.Invoke(key) : null;

        // Let go first, on every view: what one fence has no more another may take.
        var letGo = new List<(Arrangement Layout, List<string> Keys)>();
        foreach (var layout in state.Views.Select(v => v.Arrangement))
        {
            var gone = new List<string>();
            foreach (var (_, fence) in On(layout))
            {
                var stale = fence.Source switch
                {
                    FenceSource.Search => [.. fence.Items],
                    FenceSource.Desktop => fence.Items.Where(key => Known(key) is { } item && !Collects(fence, item)).ToList(),
                    _ => [],
                };
                fence.Items.RemoveAll(stale.Contains);
                gone.AddRange(stale);
            }

            letGo.Add((layout, gone));
        }

        foreach (var layout in state.Views.Select(v => v.Arrangement))
        {
            var here = DesktopViews.Shown(layout.View);
            foreach (var on in On(layout).Where(on => on.Fence.Source == FenceSource.Desktop).ToList())
            {
                // [S-25126] [S-24953] Free items alone: what a fence holds, on this view or another, is that fence's.
                var taken = new HashSet<string>(AllHeld(state), DesktopItemKeys.Comparer);
                var wanted = DesktopItemOrder.Sort(listed.Values.Where(item => !taken.Contains(item.Key)
                    && (here.Contains(item.Key) ? Collects(on.Fence, item) : Names(on.Fence, item))));
                if (wanted.Count > 0)
                {
                    MoveIn(layout, on.Widget.Id, [.. wanted.Select(item => item.Key)], on.Fence.Items.Count, icon);
                }
            }
        }

        var held = new HashSet<string>(AllHeld(state), DesktopItemKeys.Comparer);
        return [.. letGo.Select(l => (l.Layout, (IReadOnlyList<string>)[.. l.Keys.Where(key => !held.Contains(key)).Distinct(DesktopItemKeys.Comparer)])).Where(l => l.Item2.Count > 0)];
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
        Func<DesktopItem, FracRect, WidgetInstance> create)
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
        foreach (var item in items)
        {
            // [S-13015] One icon per item on a view: one shown already keeps its place.
            if (!shown.Add(item.Key))
            {
                continue;
            }

            if (DesktopGrid.Arrive(occupied, size, x, y, screen, IconCells.Of(layout, screen)) is { } spot)
            {
                layout.View.Add(create(item, spot));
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
        Func<DesktopItem, FracRect, WidgetInstance> create)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(items);
        var keys = new HashSet<string>(items.Select(i => i.Key), DesktopItemKeys.Comparer);
        TakeOut(layout.View, keys);
        layout.View.RemoveAll(w => w.Config is IDesktopItemConfig { Item.Length: > 0 } c && keys.Contains(c.Item));

        // [S-21753] An own icon is its widget: it moves, and stays where it was when nothing is free.
        var icons = IconsByKey(layout);
        _ = StandFree(layout, [.. items.Where(i => DesktopItemKeys.IsOwn(i.Key) && icons.ContainsKey(i.Key)).Select(i => (icons[i.Key], x, y))],
            DesktopGrid.IconSize(new SizeDip(cellDip.Width, cellDip.Height), screen), screen); // ignore: an icon with no free spot stays shown, over another
        return LayFree(layout, [.. items.Where(i => !DesktopItemKeys.IsOwn(i.Key))], x, y, screen, cellDip, create);
    }

    /// <summary>
    /// [S-13009] The fence <paramref name="fenceId"/> leaves <paramref name="view"/> and puts its items back where it stood: the
    /// icons it showed stay on their cells (free icons now, exactly where they were; [S-19953] from a fence of another item size
    /// than the desktop's, in the desktop's box at the free spot nearest their cell), the ones it did not show (scrolled away,
    /// rolled up) take the free spots nearest its corner, on <paramref name="screen"/>, none on another
    /// (<paramref name="cellDip"/>: an icon's cell). An icon taken away with the fence (deleted with it) stays away. Returns how
    /// many icons found no free spot and stay where they were (overlapping, as widgets may); 0 when the view has no such fence.
    /// </summary>
    public static int PutBack(ViewState view, string fenceId, ScreenMetrics screen, SizeDip cellDip)
    {
        ArgumentNullException.ThrowIfNull(view);
        var layout = view.Arrangement;
        if (layout.Find(fenceId) is not { } widget)
        {
            return 0;
        }

        var (fence, ground) = (widget.Rect, FenceCells.GroundOf(widget));
        view.Remove(fenceId);
        if (widget.Config is not IHoldsDesktopItems held || held.Items.Count == 0)
        {
            return 0;
        }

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
            .Select(p => (p.Icon, (double?)(p.At.X + (size.W / 2)), (double?)(p.At.Y + (size.H / 2))))
            .ToList();
        return StandFree(layout, away, size, screen);
    }

    /// <summary>
    /// [S-13009] [S-21753] The icons of <paramref name="away"/>, no fence's any more, on the free desktop of <paramref name="layout"/>:
    /// each in the desktop's box <paramref name="size"/> at the free spot nearest its point (none: the first in reading order), one after
    /// another. Returns how many found none and stay where they were, in that box.
    /// </summary>
    private static int StandFree(Arrangement layout, IReadOnlyList<(WidgetInstance Icon, double? X, double? Y)> away, (double W, double H) size, ScreenMetrics screen)
    {
        if (away.Count == 0 || !screen.IsUsable)
        {
            return away.Count;
        }

        var left = 0;
        var room = Occupancy.Of(DesktopGrid.Occupied(layout, away.Select(p => p.Icon.Id).ToHashSet(StringComparer.Ordinal)), screen);
        foreach (var (icon, x, y) in away)
        {
            if (DesktopGrid.Arrive(room, size, x, y, screen, IconCells.Of(layout, screen)) is { } spot)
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

        return left;
    }
}
