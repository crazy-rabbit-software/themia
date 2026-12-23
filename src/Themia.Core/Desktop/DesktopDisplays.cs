using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-5560] The layout a connected display shows now, with that display's metrics (DIPs and work area).</summary>
public readonly record struct DesktopShownView(Arrangement Layout, ScreenMetrics Screen)
{
    /// <summary>The view the display shows.</summary>
    public string ViewId => Layout.View.Id;
}

/// <summary>
/// [S-5560] [S-19610] A stand-in item widget to lay into the primary display's view: the layout that display shows, the item
/// and its cell there.
/// </summary>
public readonly record struct DesktopFallbackAdd(Arrangement Layout, DesktopItem Item, FracRect Rect)
{
    /// <summary>The view it is laid into.</summary>
    public string ViewId => Layout.View.Id;
}

/// <summary>
/// [S-5560]..[S-5562] What the displays as they are now change in the item widgets, worked out before
/// anything is mutated: stand-ins to lay in for a display unplugged, stand-ins to take away for one
/// back, item widgets to move off a work area that shrank, and the stand-in records once applied.
/// </summary>
public sealed record DesktopDisplayPlan(
    IReadOnlyList<DesktopFallbackAdd> Adds,
    IReadOnlySet<string> Removes,
    IReadOnlyList<(WidgetInstance Widget, FracRect Rect)> Moves,
    IReadOnlyList<DesktopFallback> Kept)
{
    /// <summary>Nothing to do: no widget laid in, taken away or moved, and no record dropped.</summary>
    public bool Changes(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Adds.Count > 0 || Removes.Count > 0 || Moves.Count > 0 || Kept.Count != (state.Desktop.Fallbacks?.Count ?? 0);
    }
}

/// <summary>
/// [S-5560]..[S-5562] The desktop's items across displays that come and go and work areas that change,
/// as pure rules. A view belongs to the displays that show it ([S-18], [S-19]); an item placed only in
/// the view of a display that is unplugged would be on no screen, so it gets a stand-in in the
/// primary display's view while that display is away, and the stand-in goes when the view shows the
/// item again. The view itself is never touched: its item widgets keep their cells for its return.
/// </summary>
public static class DesktopDisplays
{
    /// <summary>
    /// [S-5560] [S-5561] [S-5562] The plan for the displays now.
    /// <paramref name="connected"/> are the ids of every connected display (switched off for Themia or
    /// not); <paramref name="shown"/> the views the live surfaces show; <paramref name="primary"/> the
    /// primary display's (null while it has no surface); <paramref name="listing"/> the desktop's items
    /// as last read; <paramref name="cellDip"/> the item widget's cell.
    /// <list type="number">
    /// <item>A stand-in that is gone, shows another item now or was moved off its cell is the user's
    /// own from then on (its record goes, the widget stays); one whose item another shown view shows
    /// again (its display is back) is taken away.</item>
    /// <item>The views of displays not connected (their stored assignments, [S-18]) that no live surface
    /// shows are stranded: each listed item placed there and in no shown view gets a stand-in in the
    /// primary display's view at the first free spot of the widget grid ([S-11876]), in the stranded view's own order (down
    /// each column, then the next).</item>
    /// <item>In every shown view, the icons are settled (<see cref="DesktopGrid.Settle"/>, [S-11887]): an icon
    /// no longer whole inside its display's work area (the taskbar moved, grew or stopped hiding), not at the
    /// icon's box, or overlapping an icon before it is laid by the one collision rule round the valid ones, so
    /// no icon is lost under the taskbar and none overlaps another; a valid layout (a work area that grows)
    /// moves nothing.</item>
    /// </list>
    /// Pure: nothing in <paramref name="state"/> changes.
    /// </summary>
    public static DesktopDisplayPlan Plan(
        AppState state,
        IReadOnlyCollection<string> connected,
        IReadOnlyList<DesktopShownView> shown,
        DesktopShownView? primary,
        IReadOnlyList<DesktopItem> listing,
        (double Width, double Height) cellDip)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(connected);
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(listing);

        var shownIds = new HashSet<string>(shown.Select(s => s.ViewId), StringComparer.Ordinal);
        var removes = new HashSet<string>(StringComparer.Ordinal);
        var kept = new List<DesktopFallback>();

        // (1) The records first: a stand-in whose item is back in a shown view goes.
        foreach (var record in state.Desktop.Fallbacks ?? [])
        {
            // [S-19610] A record's cell is the layout's it was given on (its grid names it): moved off it there, the stand-in is
            // the user's own; the view's other layouts placed it by the arrival rule and are not compared.
            var widget = LayoutOf(state, record)?.Find(record.Widget);
            if (widget?.Config is not IDesktopItemConfig config || !DesktopItemKeys.Comparer.Equals(config.Item, record.Item) || !Lattice.Same(widget.Rect, record.Rect))
            {
                continue;
            }

            var back = shown.Any(s => !string.Equals(s.ViewId, record.View, StringComparison.Ordinal)
                && Holds(state.FindView(s.ViewId), record.Item, except: null));
            if (back)
            {
                removes.Add(record.Widget);
                continue;
            }

            kept.Add(record);
        }

        // (2) Stranded views: their items, shown nowhere, get stand-ins on the primary display.
        var adds = new List<DesktopFallbackAdd>();
        // [S-5526] Never on a primary view that shows no desktop icons.
        if (primary is { Screen.IsUsable: true } main && state.FindView(main.ViewId) is { } target && DesktopViews.Holds(target))
        {
            var listed = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
            foreach (var item in listing)
            {
                listed.TryAdd(item.Key, item);
            }

            var connectedIds = new HashSet<string>(connected, StringComparer.Ordinal);
            var stranded = state.MonitorViews
                .Where(pair => !connectedIds.Contains(pair.Key) && !shownIds.Contains(pair.Value))
                .Select(pair => pair.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .Select(state.FindView)
                .OfType<ViewState>();

            var size = DesktopGrid.IconSize(new SizeDip(cellDip.Width, cellDip.Height), main.Screen);
            var occupied = DesktopGrid.Occupied(main.Layout, removes);
            var added = new HashSet<string>(DesktopItemKeys.Comparer);
            foreach (var view in stranded)
            {
                // In the stranded view's order on its first saved layout: which of its layouts its display showed is not kept.
                foreach (var widget in view.FirstLayout.Widgets.OrderBy(w => Math.Round(w.Rect.X, 6)).ThenBy(w => Math.Round(w.Rect.Y, 6)))
                {
                    if (widget.Config is not IDesktopItemConfig { Item: { Length: > 0 } key }
                        || !listed.TryGetValue(key, out var item)
                        || added.Contains(key)
                        || shown.Any(s => Holds(state.FindView(s.ViewId), key, except: removes)))
                    {
                        continue;
                    }

                    if (DesktopGrid.Arrive(occupied, size, null, null, main.Screen) is not { } free)
                    {
                        continue;
                    }

                    adds.Add(new DesktopFallbackAdd(main.Layout, item, free));
                    added.Add(key);
                }
            }
        }

        // (3) The work area: an item widget the taskbar now covers moves to a free cell inside it.
        var moves = new List<(WidgetInstance, FracRect)>();
        var fitted = new HashSet<Arrangement>(ReferenceEqualityComparer.Instance);
        foreach (var view in shown.Where(s => s.Screen.IsUsable))
        {
            // [S-19602] Each layout shown once; a display showing a preview has nothing to settle: the preview is the fit's,
            // never stored.
            if (state.FindView(view.ViewId) is not { } held || !held.Layouts.Contains(view.Layout) || !fitted.Add(view.Layout))
            {
                continue;
            }

            // [S-11887] The view's icons settled by the one rule: valid ones stay, an icon outside the work area,
            // of another box or on another icon is laid round them, the widgets and the stand-ins just laid in.
            var size = DesktopGrid.IconSize(new SizeDip(cellDip.Width, cellDip.Height), view.Screen);
            // [S-13042] A fence's icons are its own to lay: the settle moves the free ones.
            var icons = DesktopFences.FreeIcons(view.Layout).Where(w => !removes.Contains(w.Id)).ToList();
            var others = view.Layout.Widgets.Where(w => !removes.Contains(w.Id) && w.Config is not IDesktopItemConfig).Select(w => w.Rect).ToList();
            others.AddRange(adds.Where(a => ReferenceEquals(a.Layout, view.Layout)).Select(a => a.Rect));
            var settled = DesktopGrid.Settle([.. icons.Select(w => w.Rect)], others, size, view.Screen);
            for (var i = 0; i < icons.Count; i++)
            {
                // No room inside: it stays where it was rather than cover another.
                if (settled[i] is { } rect)
                {
                    moves.Add((icons[i], rect));
                }
            }
        }

        return new DesktopDisplayPlan(adds, removes, moves, kept);
    }

    /// <summary>
    /// [S-5560]..[S-5562] Carry out <paramref name="plan"/>: stand-ins taken away, widgets moved, new
    /// stand-ins made by <paramref name="create"/> and recorded with their cells.
    /// </summary>
    public static void Apply(AppState state, DesktopDisplayPlan plan, (double Width, double Height) cellDip, Func<DesktopItem, FracRect, WidgetInstance> create, Func<Arrangement, ArrangementMetrics>? metricsOf = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(create);

        if (plan.Removes.Count > 0)
        {
            foreach (var view in state.Views)
            {
                view.RemoveAll(w => plan.Removes.Contains(w.Id));
            }
        }

        // The moves are of the shown layouts' icons, each on its own layout.
        foreach (var (widget, rect) in plan.Moves)
        {
            if (plan.Removes.Contains(widget.Id))
            {
                continue;
            }

            widget.Rect = rect;

            // A stand-in moved by the system on the layout of its record keeps its record, at its new cell.
            if (plan.Kept.FirstOrDefault(r => r.Widget == widget.Id) is { } record && ReferenceEquals(LayoutOf(state, record)?.Find(widget.Id), widget))
            {
                record.Rect = rect;
            }
        }

        // [S-19610] A stand-in gets a cell on every layout of its view: the primary's at the plan's cell, the others by the
        // arrival rule on the screens metricsOf gives them (the displays' that show them, else their own grids').
        var arrivals = DesktopArrivals.On(new SizeDip(cellDip.Width, cellDip.Height), metricsOf ?? ArrangementScreens.Unshown);

        var records = new List<DesktopFallback>(plan.Kept);
        foreach (var add in plan.Adds)
        {
            // [S-13015] One icon per item on a view: never a stand-in for one the view shows already.
            if (state.FindView(add.ViewId) is not { } view || !view.Layouts.Contains(add.Layout) || DesktopViews.ShowsItem(view, add.Item.Key))
            {
                continue;
            }

            var widget = create(add.Item, add.Rect);
            arrivals.Join(widget, add.Layout);
            records.Add(new DesktopFallback { Widget = widget.Id, View = view.Id, Columns = add.Layout.Grid.Cols, Rows = add.Layout.Grid.Rows, Item = add.Item.Key, Rect = add.Rect });
        }

        state.Desktop.Fallbacks = records.Count > 0 ? records : null;
    }

    /// <summary>
    /// [S-5560] [S-19610] Keep the stand-in records whole at load: one with an empty id, view or key, a cell that is no finite
    /// rect, or a layout its view does not have (by its grid), is dropped loudly; an empty list is no list.
    /// </summary>
    public static IReadOnlyList<string> RepairFallbacks(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Desktop?.Fallbacks is not { } records)
        {
            return [];
        }

        var kept = records.Where(r => r is not null
            && !string.IsNullOrWhiteSpace(r.Widget) && !string.IsNullOrWhiteSpace(r.View) && DesktopItemKeys.IsValid(r.Item)
            && double.IsFinite(r.Rect.X) && double.IsFinite(r.Rect.Y) && double.IsFinite(r.Rect.W) && double.IsFinite(r.Rect.H)
            && r.Rect.W > 0 && r.Rect.H > 0 && LayoutOf(state, r) is not null).ToList();
        var dropped = records.Count - kept.Count;
        state.Desktop.Fallbacks = kept.Count > 0 ? kept : null;
        return dropped > 0 ? [$"{dropped} desktop stand-in record(s) were incomplete or of a layout their view does not have; dropped"] : [];
    }

    /// <summary>[S-19610] The layout <paramref name="record"/> was given on: the one of its view on its grid, or null.</summary>
    private static Arrangement? LayoutOf(AppState state, DesktopFallback record)
        => state.FindView(record.View)?.Layouts.FirstOrDefault(l => l.Grid.Cols == record.Columns && l.Grid.Rows == record.Rows);

    private static bool Holds(ViewState? view, string key, IReadOnlySet<string>? except)
        => view is not null && view.Widgets.Any(w => (except is null || !except.Contains(w.Id))
            && w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(c.Item, key));
}
