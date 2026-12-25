using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-5520] What one reconcile changes, worked out before anything is mutated.</summary>
/// <param name="Renames">The renames that touch a widget or the known set: (old key, new key).</param>
/// <param name="Gone">The ids of the item widgets whose item is no longer listed, in every view.</param>
/// <param name="Arrivals">The listed items not known before, in <see cref="DesktopItemOrder"/>: each is to get a widget.</param>
/// <param name="Known">The known set once applied: the listing's keys.</param>
/// <param name="FenceGone">[S-13003] The keys fences hold (after the renames) that the desktop no longer lists: they leave every fence.</param>
public sealed record DesktopPlan(
    IReadOnlyList<(string Old, string New)> Renames,
    IReadOnlySet<string> Gone,
    IReadOnlyList<DesktopItem> Arrivals,
    IReadOnlyList<string> Known,
    IReadOnlySet<string>? FenceGone = null)
{
    /// <summary>[S-13003] The fence entries to drop: none when the plan names none.</summary>
    public IReadOnlySet<string> FenceGoneKeys => FenceGone ?? new HashSet<string>(DesktopItemKeys.Comparer);

    /// <summary>Nothing to do: no rename, no removal, no arrival, and the known set already is the listing.</summary>
    public bool Changes(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Renames.Count > 0 || Gone.Count > 0 || FenceGoneKeys.Count > 0 || Arrivals.Count > 0 || !Known.SequenceEqual(state.Desktop.Known, DesktopItemKeys.Comparer);
    }
}

public static partial class DesktopReconcile
{
    /// <summary>
    /// [S-5520] The reconcile of the state against a listing: (1) renames rewrite keys, (2) an item no
    /// longer listed loses its widgets in every view, (3) a listed item not known is an arrival, (4) the
    /// known set becomes the listing. Pure: nothing in <paramref name="state"/> changes.
    /// [S-5597] <paramref name="expected"/>: items an undo is putting back from the Recycle Bin, not listed yet: their
    /// widgets (brought back by the undo where they stood) stay and they stay known, so they are no arrival when they come.
    /// </summary>
    public static DesktopPlan Plan(AppState state, IReadOnlyList<DesktopItem> listing, IReadOnlyList<(string Old, string New)> renames, IReadOnlySet<string>? expected = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(renames);

        var listed = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
        foreach (var item in listing)
        {
            listed.TryAdd(item.Key, item);
        }

        var known = new HashSet<string>(state.Desktop.Known, DesktopItemKeys.Comparer);

        // (1) Only a rename onto a listed item counts: one that moved the item off the desktop is a removal.
        var applied = new List<(string Old, string New)>();
        var renamedTo = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        foreach (var (before, after) in renames)
        {
            if (DesktopItemKeys.Comparer.Equals(before, after) || !listed.ContainsKey(after))
            {
                continue;
            }

            var touches = known.Contains(before) || ItemWidgets(state).Any(w => DesktopItemKeys.Comparer.Equals(w.Config.Item, before))
                || DesktopFences.AllHeld(state).Contains(before, DesktopItemKeys.Comparer);
            if (!touches)
            {
                continue;
            }

            applied.Add((before, after));
            renamedTo[before] = after;
            if (known.Remove(before))
            {
                known.Add(after);
            }
        }

        // [S-23205] A change of case alone is a rename too. Windows reports it late or not at all, so it is read off the listing: the
        // key is written as the file now is.
        foreach (var key in ItemWidgets(state).Select(w => w.Config.Item).Concat(DesktopFences.AllHeld(state)).ToList())
        {
            if (!renamedTo.ContainsKey(key) && listed.TryGetValue(key, out var now) && !string.Equals(now.Key, key, StringComparison.Ordinal))
            {
                applied.Add((key, now.Key));
                renamedTo[key] = now.Key;
            }
        }

        // (2) Every view's item widgets, by the key they will have after the renames.
        var gone = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (widget, config) in ItemWidgets(state).Select(w => (w.Widget, w.Config)))
        {
            var key = renamedTo.TryGetValue(config.Item, out var renamed) ? renamed : config.Item;
            if (!listed.ContainsKey(key) && expected?.Contains(key) != true)
            {
                gone.Add(widget.Id);
            }
        }

        // [S-13003] Every fence's items, by the key they will have after the renames: the same rule as a widget's. [S-21752] An
        // own icon is in no listing: Windows never reports it gone.
        var fenceGone = new HashSet<string>(DesktopItemKeys.Comparer);
        foreach (var held in DesktopFences.AllHeld(state).Where(key => !DesktopItemKeys.IsOwn(key)))
        {
            var key = renamedTo.TryGetValue(held, out var renamed) ? renamed : held;
            if (!listed.ContainsKey(key) && expected?.Contains(key) != true)
            {
                fenceGone.Add(key);
            }
        }

        // (3) and (4).
        var arrivals = DesktopItemOrder.Sort(listed.Values.Where(item => !known.Contains(item.Key)));
        var waiting = expected?.Where(key => !listed.ContainsKey(key)) ?? [];
        return new DesktopPlan(applied, gone, arrivals, [.. listed.Keys, .. waiting], fenceGone);
    }

    /// <summary>
    /// [S-5520] [S-5521] [S-5526] Carry out <paramref name="plan"/> on <paramref name="state"/>: keys rewritten
    /// and gone widgets removed in every view; each arrival given a widget (<paramref name="create"/>) in every view
    /// that places new icons (<see cref="DesktopViews.Receives"/>), on its one arrangement ([S-19610],
    /// <see cref="DesktopArrivals"/>): at the first free spot of that layout's widget grid (<see cref="DesktopGrid.Arrive"/>,
    /// [S-11876]: the icon's box, <paramref name="cellDip"/> in DIPs with the gap, in whole grid cells of the layout's
    /// display, <paramref name="screenOf"/>, or of its own grid's screen for a layout no display shows, overlapping no
    /// widget; a full layout at the relative place of its cell on the first layout that had room); never on a view
    /// that leaves new icons off; the known set set. <paramref name="screen"/> (the primary display's) says a display is there at all, and
    /// lays it out all the same when no <paramref name="screenOf"/> is given. Returns the arrivals left unplaced on some view because it had no free spot (known now,
    /// reachable from Add widget). With no usable <paramref name="screen"/> (no display yet) the arrivals are left
    /// unknown, so the next reconcile places them.
    /// <para>
    /// [S-5591] [S-5526] An arrival with a landing spot (<paramref name="spots"/>, by the arrival's position:
    /// a drop, a paste, New ›) lands on that spot's view, centred on its point on the grid or at the free spot
    /// nearest to it, on that view's display (<paramref name="screenOf"/>), whatever the view does with new icons;
    /// every other view that places them gets it at its first free spot. A spot whose view or display is gone falls back to the rule above.
    /// </para>
    /// </summary>
    public static IReadOnlyList<DesktopItem> Apply(
        AppState state,
        DesktopPlan plan,
        ScreenMetrics screen,
        (double Width, double Height) cellDip,
        Func<DesktopItem, FracRect, WidgetInstance> create,
        IReadOnlyList<DesktopLandingSpot?>? spots = null,
        Func<Arrangement, ScreenMetrics?>? screenOf = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(create);

        foreach (var (before, after) in plan.Renames)
        {
            foreach (var (_, config) in ItemWidgets(state))
            {
                if (DesktopItemKeys.Comparer.Equals(config.Item, before))
                {
                    config.Item = after;
                }
            }

            // [S-13003] A fence keeps a renamed item in its place.
            DesktopFences.Rename(state, before, after);
        }

        // [S-13015] A rename onto a key a view shows already leaves that view one icon of it.
        if (plan.Renames.Count > 0)
        {
            foreach (var view in state.Views)
            {
                DesktopViews.Dedupe(view);
            }
        }

        // [S-13003] An item gone from the desktop leaves its fence.
        DesktopFences.Forget(state, plan.FenceGoneKeys);

        if (plan.Gone.Count > 0)
        {
            foreach (var view in state.Views)
            {
                view.RemoveAll(w => plan.Gone.Contains(w.Id));
            }
        }

        var unplaced = new List<DesktopItem>();
        var unknown = new HashSet<string>(DesktopItemKeys.Comparer);

        // [S-11876] One room per view for the whole pass, so two arrivals never share a spot. A view is laid out on the screen
        // of the display that shows it (screenOf), one no display shows on the screen it was made on ([S-19605]); with no
        // screenOf at all, every view on the primary display's.
        var arrivals = new DesktopArrivals(new SizeDip(cellDip.Width, cellDip.Height), layout => screenOf is null
            ? screen
            : screenOf(layout) is { IsUsable: true } on ? on : ArrangementScreens.Own(layout));
        var shown = new Dictionary<ViewState, HashSet<string>>(ReferenceEqualityComparer.Instance);
        HashSet<string> ShownOn(ViewState view)
        {
            if (!shown.TryGetValue(view, out var keys))
            {
                keys = new HashSet<string>(DesktopViews.Shown(view), DesktopItemKeys.Comparer);
                shown[view] = keys;
            }

            return keys;
        }

        // [S-13005] [S-13004] Into a fence of the view, at its end, unless the view shows the item already. [S-13042] Its icon
        // is made at the fence's corner; the fence lays it on its cell in the same change.
        void IntoFence(ViewState view, string fenceId, DesktopItem item)
        {
            if (!ShownOn(view).Add(item.Key))
            {
                return;
            }

            var fence = DesktopFences.On(view.Arrangement).First(on => string.Equals(on.Widget.Id, fenceId, StringComparison.Ordinal));
            var corner = DesktopGrid.IconSize(new SizeDip(cellDip.Width, cellDip.Height), ArrangementScreens.Own(view.Arrangement));
            view.Add(create(item, new FracRect(fence.Widget.Rect.X, fence.Widget.Rect.Y, corner.W, corner.H)));
            fence.Fence.Items.Add(item.Key);
        }

        // On the free desktop: at the drop, else at the first free spot.
        void Land(ViewState view, DesktopItem item, double? x, double? y)
        {
            if (ShownOn(view).Contains(item.Key))
            {
                return;
            }

            if (arrivals.Arrive(view, x, y, rect => create(item, rect)) is not null)
            {
                ShownOn(view).Add(item.Key);
            }
            else if (!unplaced.Contains(item))
            {
                unplaced.Add(item);
            }
        }

        for (var i = 0; i < plan.Arrivals.Count; i++)
        {
            var item = plan.Arrivals[i];

            // [S-5591] Its own spot first: the view of the display it was dropped on, at the drop point; a display that shows
            // the view otherwise than the change works on it (another grid), at the first free spot.
            // [S-13005] A spot in a fence (a drop on it, a paste or New › there): into that fence, whatever the view does with new icons.
            string? landedOn = null;
            if (spots is not null && i < spots.Count && spots[i] is { Fence: { } fenceId } fenced
                && state.FindView(fenced.ViewId) is { } fenceView
                && fenceView.Find(fenceId)?.Config is IHoldsDesktopItems)
            {
                landedOn = fenceView.Id;
                IntoFence(fenceView, fenceId, item);
            }
            else if (spots is not null && i < spots.Count && spots[i] is { } spot
                && state.FindView(spot.ViewId) is { } spotView
                && (screenOf is null || screenOf(spotView.Arrangement) is { IsUsable: true }))
            {
                landedOn = spotView.Id;
                if (!ShownOn(spotView).Contains(item.Key))
                {
                    var there = spot.Grid is not { } grid || grid == spotView.Arrangement.Grid;
                    Land(spotView, item, there ? spot.X : null, there ? spot.Y : null);
                }
            }

            if (!screen.IsUsable)
            {
                if (landedOn is null)
                {
                    unknown.Add(item.Key);
                }

                continue;
            }

            // [S-13004] Every other view: into the first of its fences whose rules take the item, whatever the view does with new icons;
            // [S-5526] else, on a view that places new icons, at its first free spot.
            foreach (var view in state.Views)
            {
                if (string.Equals(view.Id, landedOn, StringComparison.Ordinal))
                {
                    continue;
                }

                // [S-13004] [S-19610] A fence's rules are the view's: the first in the view's order takes it.
                if (DesktopFences.Route(view, item) is { } routed)
                {
                    IntoFence(view, routed, item);
                }
                else if (DesktopViews.Receives(view))
                {
                    Land(view, item, null, null);
                }
            }
        }

        state.Desktop.Known = [.. plan.Known.Where(key => !unknown.Contains(key))];
        return unplaced;
    }

    /// <summary>
    /// [S-5523] The listed items with no widget in <paramref name="view"/>, in <see cref="DesktopItemOrder"/>:
    /// what Add widget's "On the desktop" offers there.
    /// </summary>
    public static IReadOnlyList<DesktopItem> Unplaced(ViewState view, IReadOnlyList<DesktopItem> listing)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(listing);

        var placed = DesktopViews.Shown(view);
        return DesktopItemOrder.Sort(listing.Where(item => !placed.Contains(item.Key)));
    }

    /// <summary>[S-5520] The widgets of desktop items (a key), never an own icon's: the reconcile leaves those alone.</summary>
    private static IEnumerable<(ViewWidget Widget, IDesktopItemConfig Config)> ItemWidgets(AppState state)
    {
        foreach (var view in state.Views)
        {
            foreach (var widget in view.Widgets)
            {
                if (widget.Config is IDesktopItemConfig { Item.Length: > 0 } config)
                {
                    yield return (widget, config);
                }
            }
        }
    }
}
