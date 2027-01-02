using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-5520] What one reconcile changes, worked out before anything is mutated.</summary>
/// <param name="Renames">The renames that touch a widget or the known set: (old key, new key).</param>
/// <param name="Gone">The ids of the item widgets whose item is no longer listed, in every view.</param>
/// <param name="Arrivals">The listed items not known before, in <see cref="DesktopItemOrder"/>: each is to get a widget.</param>
/// <param name="Known">The known set once applied: the listing's keys.</param>
/// <param name="Missing">[S-24954] The listed items known already that no view has any more: each gets its icon back on one.</param>
/// <param name="FenceGone">[S-13003] The keys fences hold (after the renames) that the desktop no longer lists: they leave every fence.</param>
public sealed record DesktopPlan(
    IReadOnlyList<(string Old, string New)> Renames,
    IReadOnlySet<string> Gone,
    IReadOnlyList<DesktopItem> Arrivals,
    IReadOnlyList<string> Known,
    IReadOnlyList<DesktopItem> Missing,
    IReadOnlySet<string>? FenceGone = null)
{
    /// <summary>[S-13003] The fence entries to drop: none when the plan names none.</summary>
    public IReadOnlySet<string> FenceGoneKeys => FenceGone ?? new HashSet<string>(DesktopItemKeys.Comparer);

    /// <summary>Whether there is anything to do: a rename, a removal, an arrival, an item no view has, or a known set that is not the listing.</summary>
    public bool Changes(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Renames.Count > 0 || Gone.Count > 0 || FenceGoneKeys.Count > 0 || Arrivals.Count > 0 || Missing.Count > 0 || !Known.SequenceEqual(state.Desktop.Known, DesktopItemKeys.Comparer);
    }
}

public static partial class DesktopReconcile
{
    /// <summary>
    /// [S-5520] The reconcile of the state against a listing: (1) renames rewrite keys, (2) an item no
    /// longer listed loses its icon, (3) a listed item not known is an arrival, one known that no view
    /// has is missing ([S-24954]), (4) the known set becomes the listing. Pure: nothing in <paramref name="state"/> changes.
    /// [S-5597] <paramref name="expected"/>: items an undo is putting back from the Recycle Bin, not listed yet: their
    /// widgets (brought back by the undo where they stood) stay and they stay known, so they are no arrival when they come.
    /// [S-24956] <paramref name="returns"/>: the places of files gone a moment ago. A program that saves by renaming files about
    /// leaves the icon of the file it saves where it is: a file still there under its name was not renamed, and one that
    /// comes back under it is the one that went.
    /// </summary>
    public static DesktopPlan Plan(AppState state, IReadOnlyList<DesktopItem> listing, IReadOnlyList<(string Old, string New)> renames, IReadOnlySet<string>? expected = null, DesktopReturns? returns = null)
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
        var shown = ShownKeys(state);

        // (1) Only a rename onto a listed item counts: one that moved the item off the desktop is a removal.
        var applied = new List<(string Old, string New)>();
        var renamedTo = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        foreach (var (before, after) in renames)
        {
            // [S-24956] Nor one of a file that is there under its old name too, or onto one whose own icon stands or is waited for.
            if (DesktopItemKeys.Comparer.Equals(before, after) || !listed.ContainsKey(after) || listed.ContainsKey(before) || shown.Contains(after)
                || (returns?.Holds(after) == true && !DesktopItemKeys.Comparer.Equals(returns.RenamedTo(after), before)))
            {
                continue;
            }

            if (known.Contains(before) || shown.Contains(before))
            {
                Renamed(before, after);
            }
        }

        // [S-24956] A file back under its name, whose icon went on with what a program made of the old one: the icon is the file's.
        foreach (var key in listed.Keys.Where(key => !known.Contains(key) && !shown.Contains(key)))
        {
            if (returns?.RenamedTo(key) is { } now && shown.Contains(now))
            {
                Renamed(now, key);
            }
        }

        void Renamed(string before, string after)
        {
            applied.Add((before, after));
            renamedTo[before] = after;
            shown.Remove(before);
            shown.Add(after);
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
        var missing = DesktopItemOrder.Sort(listed.Values.Where(item => known.Contains(item.Key) && !shown.Contains(item.Key)));
        return new DesktopPlan(applied, gone, arrivals, [.. listed.Keys, .. waiting], missing, fenceGone);
    }

    /// <summary>The keys of every desktop item a view has.</summary>
    private static HashSet<string> ShownKeys(AppState state)
        => new(state.Views.SelectMany(DesktopViews.Shown), DesktopItemKeys.Comparer);

    /// <summary>
    /// [S-24954] What a change left with no view (the view its icons were on is gone, an undone step took one away), to be put
    /// on one in the same change: the listed items known already that no view has. An item not known yet is an arrival,
    /// which the read that brought it places ([S-5591]). Null while every item has its icon.
    /// </summary>
    public static DesktopPlan? Fill(AppState state, IReadOnlyList<DesktopItem> listing)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(listing);
        var known = new HashSet<string>(state.Desktop.Known, DesktopItemKeys.Comparer);
        var shown = ShownKeys(state);
        var missing = DesktopItemOrder.Sort(listing.Where(item => known.Contains(item.Key) && !shown.Contains(item.Key)));
        return missing.Count == 0 ? null : new DesktopPlan([], new HashSet<string>(StringComparer.Ordinal), [], state.Desktop.Known, missing);
    }

    /// <summary>
    /// [S-5520] [S-5521] [S-24950] Carry out <paramref name="plan"/> on <paramref name="state"/>: keys rewritten and gone widgets
    /// removed in every view; each arrival, and each item no view has, given one widget (<paramref name="create"/>) on one view, on
    /// its one arrangement ([S-19610], <see cref="DesktopArrivals"/>): a cell of that layout's widget grid
    /// (<see cref="DesktopGrid.Arrive(Occupancy, ValueTuple{double, double}, double?, double?, ScreenMetrics)"/>, [S-11876]: the icon's
    /// box, <paramref name="cellOf"/> the view in DIPs with the gap, in whole grid cells of the layout's display,
    /// <paramref name="screenOf"/>, or of its own grid's screen for a layout no display shows, overlapping no widget), [S-24801] on a
    /// full one at its last spot; the known set set. <paramref name="screen"/> (the primary display's) says a display is there at all,
    /// and lays it out all the same when no <paramref name="screenOf"/> is given. With no usable <paramref name="screen"/> (no display
    /// yet) the arrivals are left unknown, so the next reconcile places them.
    /// <para>
    /// Which view, the first that applies: (1) [S-5591] the landing spot's (<paramref name="spots"/>, by the arrival's position: a drop,
    /// a paste, New ›), centred on its point on the grid or at the free spot nearest to it, on that view's display; (2) where it
    /// was (<paramref name="returns"/>: an arrival that is a file back after a save, [S-24956]; <paramref name="homeOf"/>: a missing one,
    /// on the view that took a deleted one's place, [S-24954]); (3)
    /// [S-24952] the view <paramref name="main"/> (none: the active one), or the fence that takes it by its rules
    /// (<see cref="DesktopFences.Route(AppState, ViewState, DesktopItem)"/>). A spot whose view or display is gone falls through.
    /// </para>
    /// </summary>
    public static void Apply(
        AppState state,
        DesktopPlan plan,
        ScreenMetrics screen,
        Func<ViewState, SizeDip> cellOf,
        Func<DesktopItem, FracRect, WidgetInstance> create,
        IReadOnlyList<DesktopLandingSpot?>? spots = null,
        Func<Arrangement, ScreenMetrics?>? screenOf = null,
        string? main = null,
        Func<string, DesktopLandingSpot?>? homeOf = null,
        DesktopReturns? returns = null)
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

        // [S-13003] An item gone from the desktop leaves its fence.
        DesktopFences.Forget(state, plan.FenceGoneKeys);

        if (plan.Gone.Count > 0)
        {
            foreach (var view in state.Views)
            {
                view.RemoveAll(w => plan.Gone.Contains(w.Id));
            }
        }

        var unknown = new HashSet<string>(DesktopItemKeys.Comparer);

        // [S-11876] One room per view for the whole pass, so two arrivals never share a spot. A view is laid out on the screen
        // of the display that shows it (screenOf), one no display shows on the screen it was made on ([S-19605]); with no
        // screenOf at all, every view on the primary display's.
        var arrivals = new DesktopArrivals(cellOf, layout => screenOf is null
            ? screen
            : screenOf(layout) is { IsUsable: true } on ? on : ArrangementScreens.Own(layout));
        var shown = ShownKeys(state);
        WidgetInstance Icon(DesktopItem item, FracRect rect, DesktopLandingSpot? spot)
            => spot?.Widget is { } was && !state.Views.Exists(view => view.Find(was.Id) is not null) ? new WidgetInstance(was) { Rect = rect } : create(item, rect);

        // [S-13005] [S-13004] Into a fence, at its end or the place it had there. [S-13042] Its icon is made at the fence's corner;
        // the fence lays it on its cell in the same change.
        bool IntoFence(ViewState view, string fenceId, DesktopItem item, DesktopLandingSpot? spot)
        {
            if (DesktopFences.On(view.Arrangement).FirstOrDefault(on => string.Equals(on.Widget.Id, fenceId, StringComparison.Ordinal)) is not { Fence: { Source: not FenceSource.Search } fence } at)
            {
                return false;
            }

            var corner = DesktopGrid.IconSize(cellOf(view), ArrangementScreens.Own(view.Arrangement));
            view.Add(Icon(item, new FracRect(at.Widget.Rect.X, at.Widget.Rect.Y, corner.W, corner.H), spot));
            fence.Items.Insert(Math.Clamp(spot?.Index ?? int.MaxValue, 0, fence.Items.Count), item.Key);
            return true;
        }

        // On the free desktop: at the point, else at the first free spot.
        bool Land(ViewState view, DesktopItem item, DesktopLandingSpot? spot)
        {
            // [S-5591] A display that shows the view otherwise than the change works on it (another grid): at the first free spot.
            var there = spot is not null && (spot.Value.Grid is not { } grid || grid == view.Arrangement.Grid);
            return arrivals.Arrive(view, there ? spot!.Value.X : null, there ? spot!.Value.Y : null, rect => Icon(item, rect, spot)) is not null;
        }

        // [S-13004] Into the fence whose rules take it, else on the free desktop.
        bool Join(ViewState view, DesktopItem item, DesktopLandingSpot? spot)
            => (DesktopFences.Route(state, view, item) is { } routed && IntoFence(routed.View, routed.Fence, item, spot)) || Land(view, item, spot);

        // At a spot that says where: true once it stands.
        bool At(DesktopLandingSpot? at, DesktopItem item, bool needsDisplay)
        {
            if (at is not { } spot || state.FindView(spot.ViewId) is not { } view)
            {
                return false;
            }

            // [S-13005] A spot in a fence (a drop on it, a paste or New › there): into that fence.
            if (spot.Fence is { } fence && IntoFence(view, fence, item, spot))
            {
                return true;
            }

            return (!needsDisplay || screenOf is null || screenOf(view.Arrangement) is { IsUsable: true }) && (spot.Routed ? Join(view, item, spot) : Land(view, item, spot));
        }

        var onto = state.FindView(main) ?? state.ActiveView();
        foreach (var (item, spot, was) in plan.Arrivals.Select((item, i) => (item, spots is not null && i < spots.Count ? spots[i] : null, returns?.Of(state, item.Key)))
            .Concat(plan.Missing.Select(item => (item, (DesktopLandingSpot?)null, homeOf?.Invoke(item.Key)))))
        {
            // An undo brought its icon back before it counted as known.
            if (shown.Contains(item.Key))
            {
                continue;
            }

            if (At(spot, item, needsDisplay: true) || (screen.IsUsable && (At(was, item, needsDisplay: false) || Join(onto, item, null))))
            {
                shown.Add(item.Key);
            }
            else if (!screen.IsUsable)
            {
                unknown.Add(item.Key);
            }
        }

        state.Desktop.Known = [.. plan.Known.Where(key => !unknown.Contains(key))];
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
