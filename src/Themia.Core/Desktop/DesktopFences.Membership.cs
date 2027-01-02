using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-13000] [S-13001] [S-13042] The fences' membership: which fence of a view holds which desktop item and its icon, items
/// moved into a fence or out of every fence, renamed or forgotten, and a loaded state's fences made whole.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>[S-13001] Every key a fence of <paramref name="view"/> holds.</summary>
    public static HashSet<string> Held(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var held = new HashSet<string>(DesktopItemKeys.Comparer);
        foreach (var (_, fence) in Holders(view))
        {
            held.UnionWith(fence.Items);
        }

        return held;
    }

    /// <summary>[S-13001] The fence of <paramref name="layout"/> that holds <paramref name="key"/>, or null.</summary>
    public static FenceOn? Holding(Arrangement layout, string key)
    {
        ArgumentNullException.ThrowIfNull(layout);
        foreach (var on in On(layout))
        {
            if (on.Fence.Items.Contains(key, DesktopItemKeys.Comparer))
            {
                return on;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-13041] [S-13047] The fence the widget <paramref name="widgetId"/> of <paramref name="layout"/> stands for to the desktop's
    /// own icons: that fence itself, or the fence that holds that icon (its cell); null for any other widget. A move or a drag of
    /// the desktop's icons over either lands on the fence's cells, never in a fenced icon as a drop target.
    /// </summary>
    public static FenceOn? FenceAt(Arrangement layout, string widgetId) => FenceIndex.Of(layout).FenceAt(widgetId);

    /// <summary>The fence widget <paramref name="fenceId"/> and the arrangement that places it, or null.</summary>
    public static (Arrangement Layout, FenceOn Fence)? Find(AppState state, string fenceId)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (var layout in state.Views.Select(v => v.Arrangement))
        {
            foreach (var widget in layout.Widgets)
            {
                if (string.Equals(widget.Id, fenceId, StringComparison.Ordinal) && widget.Config is IHoldsDesktopItems fence)
                {
                    return (layout, new FenceOn(widget, fence));
                }
            }
        }

        return null;
    }

    /// <summary>
    /// [S-13005] [S-13008] <paramref name="keys"/> go into the fence <paramref name="fenceId"/> of <paramref name="layout"/>
    /// before item <paramref name="index"/> of it (clamped; the order of <paramref name="keys"/> kept): each leaves the free
    /// desktop of that view and every other fence there, and one already in this fence moves to the new place. [S-13042]
    /// Its icon is its item widget on that view, kept (the fence lays it on its cell, <see cref="Lay"/>); one with no icon
    /// there gets one from <paramref name="icon"/> (none given: it is not held, as <see cref="Lay"/> would drop it; [S-21750] an own
    /// icon is its widget, so none is ever made for its key). Returns how many keys the
    /// fence holds that it did not hold before.
    /// </summary>
    public static int MoveIn(Arrangement layout, string fenceId, IReadOnlyList<string> keys, int index, Func<string, WidgetInstance?>? icon = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(keys);
        var target = On(layout).FirstOrDefault(on => string.Equals(on.Widget.Id, fenceId, StringComparison.Ordinal));
        if (target.Fence is null || target.Fence.Source == FenceSource.Search)
        {
            return 0;
        }

        var moving = keys.Where(DesktopItemKeys.IsValid).Distinct(DesktopItemKeys.Comparer).ToList();
        if (moving.Count == 0)
        {
            return 0;
        }

        var set = new HashSet<string>(moving, DesktopItemKeys.Comparer);
        var held = new HashSet<string>(target.Fence.Items, DesktopItemKeys.Comparer);

        // The place is counted among the items that stay, so a move inside the fence lands where it was pointed at.
        var items = target.Fence.Items;
        var at = Math.Clamp(index, 0, items.Count);
        var stays = items.Take(at).Count(key => !set.Contains(key));

        foreach (var on in On(layout))
        {
            on.Fence.Items.RemoveAll(set.Contains);
        }

        // [S-13042] Each item's own icon becomes the fence's; one with none on this view gets one, or stays out.
        var icons = IconsByKey(layout);
        foreach (var key in moving.ToList())
        {
            if (icons.ContainsKey(key))
            {
                continue;
            }

            if (!DesktopItemKeys.IsOwn(key) && icon?.Invoke(key) is { } made)
            {
                // Into the fence at its corner, laid on its cell by the fence.
                made.Rect = made.Rect with { X = target.Widget.Rect.X, Y = target.Widget.Rect.Y };
                layout.View.Add(made);
                icons[key] = made;
            }
            else
            {
                moving.Remove(key);
            }
        }

        target.Fence.Items.InsertRange(Math.Clamp(stays, 0, target.Fence.Items.Count), moving);
        return moving.Count(key => !held.Contains(key));
    }

    /// <summary>[S-13006] [S-13009] <paramref name="keys"/> leave every fence of <paramref name="view"/>. Returns the keys that left one.</summary>
    public static IReadOnlyList<string> TakeOut(ViewState view, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(keys);
        var set = new HashSet<string>(keys, DesktopItemKeys.Comparer);
        var left = new List<string>();
        foreach (var (_, fence) in Holders(view))
        {
            left.AddRange(fence.Items.Where(set.Contains));
            fence.Items.RemoveAll(set.Contains);
        }

        return left;
    }

    /// <summary>[S-13003] A rename heard from the shell: the key is rewritten in every fence that holds the old one, in place.</summary>
    public static int Rename(AppState state, string before, string after)
    {
        ArgumentNullException.ThrowIfNull(state);
        var count = 0;
        foreach (var (_, fence) in state.Views.SelectMany(Holders))
        {
            var items = fence.Items;
            for (var i = 0; i < items.Count; i++)
            {
                if (DesktopItemKeys.Comparer.Equals(items[i], before))
                {
                    items[i] = after;
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>[S-13003] Items gone from the desktop leave every fence. Returns how many entries went.</summary>
    public static int Forget(AppState state, IReadOnlySet<string> gone)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(gone);
        return gone.Count == 0 ? 0 : state.Views.SelectMany(Holders).Sum(on => on.Fence.Items.RemoveAll(gone.Contains));
    }

    /// <summary>Every key any fence of any view holds.</summary>
    public static IEnumerable<string> AllHeld(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Views.SelectMany(Holders).SelectMany(on => on.Fence.Items);
    }

    /// <summary>[S-13015] Each desktop icon of <paramref name="layout"/> by its key (the first, the one a view keeps); [S-21750] an own icon by its own.</summary>
    private static Dictionary<string, WidgetInstance> IconsByKey(Arrangement layout)
    {
        var icons = new Dictionary<string, WidgetInstance>(DesktopItemKeys.Comparer);
        foreach (var widget in layout.Widgets)
        {
            if (widget.Config is IDesktopItemConfig config)
            {
                icons.TryAdd(DesktopItemKeys.Of(config), widget);
            }
        }

        return icons;
    }

    /// <summary>[S-21751] The widget ids of the own icons the fences among <paramref name="ids"/> hold on <paramref name="layout"/>: what goes with a fence that is copied or cut.</summary>
    public static IEnumerable<string> OwnIconsOf(Arrangement layout, IReadOnlyCollection<string> ids)
        => Members(layout).Where(m => ids.Contains(m.Value.Fence.Widget.Id, StringComparer.Ordinal) && layout.Find(m.Key)?.Config is IDesktopItemConfig { Item.Length: 0 })
            .Select(m => m.Key);

    /// <summary>
    /// [S-24951] What leaves <paramref name="view"/> with <paramref name="widget"/> as it moves to another view: a fence's desktop items,
    /// each as its icon (its own icons are widgets the move names, [S-21751]). An icon that moves leaves the fence that held it,
    /// [S-25077] on every view where that fence stands on every view. [S-25081] Such a fence moves as the only one (<see cref="EveryView.Uproot"/>).
    /// </summary>
    public static IReadOnlyList<WidgetInstance> Carried(AppState state, ViewState view, ViewWidget widget)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(widget);
        if (widget.Config is IDesktopItemConfig moving)
        {
            var key = DesktopItemKeys.Of(moving);
            var shared = Holders(view).FirstOrDefault(on => on.Fence.Items.Contains(key, DesktopItemKeys.Comparer)).Fence is { } holder ? EveryView.IdOf(holder) : null;
            _ = TakeOut(view, [key]); // ignore: a free icon is in none
            foreach (var other in shared is null ? [] : state.Views.Where(v => !ReferenceEquals(v, view)))
            {
                DesktopViews.Leave(other, key);
            }
        }

        EveryView.Uproot(state, view, widget);

        if (widget.Config is not IHoldsDesktopItems fence)
        {
            return [];
        }

        var held = new HashSet<string>(fence.Items.Where(k => !DesktopItemKeys.IsOwn(k)), DesktopItemKeys.Comparer);
        var icons = view.Arrangement.Widgets.Where(w => w.Config is IDesktopItemConfig { Item: { Length: > 0 } item } && held.Contains(item)).ToList();
        foreach (var icon in icons)
        {
            _ = view.Remove(icon.Id); // ignore: it was found just now
        }

        return [.. icons.Select(icon => new WidgetInstance(icon.Widget) { Rect = icon.Rect })];
    }

    /// <summary>
    /// [S-21751] Widgets copied together (<paramref name="copies"/>: each config and its copy): a copied own icon has an id of
    /// its own, so a copied fence holds its icons by the copies' keys, in its order, and lets go of an own icon that was not
    /// copied with it (that one stays the first fence's). [S-24955] A desktop item has one icon, so it stays in the fence it is in and the
    /// copy lets go of it too, unless its icon is among <paramref name="copies"/>; <paramref name="moved"/>: the fence itself moves, or is
    /// only pictured, and holds what it held.
    /// </summary>
    public static void Rekey(IReadOnlyList<(WidgetConfig Was, WidgetConfig Made)> copies, bool moved = false)
    {
        ArgumentNullException.ThrowIfNull(copies);
        var items = new HashSet<string>(copies.Select(c => c.Made).OfType<IDesktopItemConfig>().Select(c => c.Item), DesktopItemKeys.Comparer);
        var keys = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        foreach (var (was, made) in copies)
        {
            if (was is IDesktopItemConfig { Item.Length: 0 } before && made is IDesktopItemConfig after)
            {
                keys.TryAdd(DesktopItemKeys.Of(before), DesktopItemKeys.Of(after));
            }
        }

        foreach (var fence in copies.Select(c => c.Made).OfType<IHoldsDesktopItems>())
        {
            fence.Items = [.. fence.Items.Select(key => DesktopItemKeys.IsOwn(key) ? keys.GetValueOrDefault(key) : moved || items.Contains(key) ? key : null).OfType<string>()];
        }
    }

    /// <summary>
    /// [S-13042] The icons of <paramref name="layout"/> its fences hold, by widget id: the fence and the item's place in its
    /// order. Every other item widget of the view is a free icon.
    /// </summary>
    public static IReadOnlyDictionary<string, (FenceOn Fence, int Index)> Members(Arrangement layout) => FenceIndex.Of(layout).Members;

    /// <summary>[S-13042] The free desktop icons of <paramref name="layout"/> (an own icon too): every item widget no fence holds.</summary>
    public static List<WidgetInstance> FreeIcons(Arrangement layout) => FenceIndex.Of(layout).FreeIcons();

    /// <summary>
    /// [S-13002] Load: every fence's items made whole and no item in two places of one view. In each fence an invalid key
    /// (<see cref="DesktopItemKeys.IsValid"/>) and a repeat go; an item in two fences of one view stays in the first (the
    /// view's order) and leaves the others. Its rules are repaired (<see cref="FenceRules.Repair"/>), a negative scroll is
    /// the top. Each repair is said. An item held with no icon on its view leaves its fence when it is laid
    /// (<see cref="Lay"/>, the one rule); items no longer on the desktop are the reconcile's ([S-13003]): load has no listing.
    /// </summary>
    public static IReadOnlyList<string> Repair(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var repairs = new List<string>();
        foreach (var view in state.Views)
        {
            var seen = new HashSet<string>(DesktopItemKeys.Comparer);
            foreach (var (id, fence) in Holders(view).ToList())
            {
                fence.Items ??= [];
                var kept = new List<string>(fence.Items.Count);
                var invalid = 0;
                var twice = 0;
                foreach (var key in fence.Items)
                {
                    if (!DesktopItemKeys.IsValid(key))
                    {
                        invalid++;
                    }
                    else if (!seen.Add(key))
                    {
                        twice++;
                    }
                    else
                    {
                        kept.Add(key);
                    }
                }

                if (invalid + twice > 0)
                {
                    fence.Items = kept;
                    repairs.Add($"fence '{id}' on view '{view.Id}' held {invalid} invalid and {twice} repeated item(s) (an item in two fences stays in the first); dropped");
                }

                if (fence.Rules is { } rules)
                {
                    repairs.AddRange(FenceRules.Repair(rules).Select(r => $"fence '{id}': {r}"));
                }

                if (fence.Scroll < 0)
                {
                    fence.Scroll = 0;
                    repairs.Add($"fence '{id}' had a negative scroll; it shows its top");
                }

                if (fence.Sort is { } sort && !Enum.IsDefined(sort))
                {
                    fence.Sort = null;
                    repairs.Add($"fence '{id}' had an unknown sort; it keeps its order");
                }
            }
        }

        return repairs;
    }
}
