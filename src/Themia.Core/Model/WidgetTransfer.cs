using Themia.Core.Geometry;

namespace Themia.Core.Model;

/// <summary>
/// Moving widgets between views — by pasting, or by dragging onto another display.
/// <para>
/// These live here, on the state, rather than in the window that triggers them: they are the only
/// operations that touch <b>two</b> views at once, so getting them wrong duplicates or loses a
/// widget. Keeping them next to the model means they can be tested without a display attached.
/// </para>
/// </summary>
public static class WidgetTransfer
{
    /// <summary>
    /// Whether a drag that ended over another display should move the widget there.
    /// <para>
    /// Only when the destination shows a <i>different</i> view: when both displays show the same
    /// view the widget already appears on both, so "moving" it would be a no-op that nonetheless
    /// rewrote its position against the wrong screen.
    /// </para>
    /// </summary>
    public static bool ShouldHandOff(bool droppedOnThisDisplay, string sourceViewId, string? targetViewId)
        => !droppedOnThisDisplay
            && targetViewId is not null
            && !string.Equals(targetViewId, sourceViewId, StringComparison.Ordinal);

    /// <summary>
    /// [S-75]/[S-1586] Land a placement: for a move, take the originals out of whatever view they are
    /// in, then add the planned widgets to the target view (the active one when it is gone), at their planned rects in its
    /// layout <paramref name="layoutOf"/> gives (the one the landing display edits; null: nothing lands, [S-854]) — all in one go, so a move across views
    /// can neither duplicate a widget nor drop it, and a move back into its own view leaves exactly
    /// one of each.
    /// <para>
    /// A moved widget that still exists lands as <b>itself</b>: the live instance, with whatever its
    /// config became since the snapshot, takes the planned rect. Only an original deleted meanwhile
    /// is put back from the snapshot.
    /// </para>
    /// <para>
    /// [S-19606] The widgets that join the target view are placed on its other layouts by the spread, as one block
    /// (<see cref="ViewState.Add(IReadOnlyList{WidgetInstance}, Arrangement, Func{Arrangement, ArrangementMetrics}, Func{Arrangement, (double X, double Y)?}?)"/>,
    /// on the metrics <paramref name="metricsOf"/> gives each): copies pasted into their originals' view at the originals
    /// there, the paste's offset from them in cells kept; anything else at its relative place. A move inside one view
    /// moves on the layout it lands on alone: the view's other layouts keep their boxes. [S-19607] A move out of a view
    /// leaves every layout of it.
    /// </para>
    /// </summary>
    public static void ApplyPlacement(this AppState state, PastePlan plan, string targetViewId, Func<ViewState, Arrangement?> layoutOf, Func<Arrangement, ArrangementMetrics> metricsOf)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(layoutOf);
        ArgumentNullException.ThrowIfNull(metricsOf);

        // [S-19604] The layout the landing display edits, resolved first (a preview saved by the landing); none: nothing lands.
        if (layoutOf(state.FindView(targetViewId) ?? state.ActiveView()) is not { } target)
        {
            return;
        }

        var into = target.View;

        var removed = new List<WidgetInstance>();
        var stays = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in plan.RemoveIds)
        {
            // A move inside the target view: the widget stays in it, moved on the layout it lands on below.
            if (target.Find(id) is not null)
            {
                stays.Add(id);
                continue;
            }

            foreach (var view in state.Views)
            {
                // The live widget a move lands as (its config as it is now), placed anew on the target: it leaves every
                // layout of its view, and its box there is the one the plan gives it.
                if (view.Find(id) is not { } widget)
                {
                    continue;
                }

                view.Remove(widget.Id);
                removed.Add(new WidgetInstance(widget));
                break;
            }
        }

        var joining = new List<WidgetInstance>();
        foreach (var planned in plan.Added)
        {
            if (stays.Contains(planned.Id))
            {
                // Moved where it lands and drawn over the rest there, as a widget that lands is ([S-13012]: a rolled-up fence
                // keeps its open height).
                var moved = target.Find(planned.Id)!;
                moved.Rect = Desktop.FenceCells.Landed(moved, planned.Rect);
                _ = target.BringToFront(planned.Id); // ignore: false only means it was in front already
                continue;
            }

            var original = removed.Find(w => string.Equals(w.Id, planned.Id, StringComparison.Ordinal));
            if (original is not null)
            {
                removed.Remove(original);
                original.Rect = planned.Rect;
            }

            var landing = original ?? planned;
            if (!OneIconPerItem(target, landing))
            {
                joining.Add(landing);
            }
        }

        into.Add(joining, target, metricsOf, AtOriginals(target, joining, plan.CopiedFrom));

        foreach (var widget in removed)
        {
            if (!OneIconPerItem(target, widget))
            {
                into.Add(widget, target, metricsOf);
            }
        }
    }

    /// <summary>
    /// [S-19606] Where copies pasted into their originals' view go on its other layouts: the block's corner at the originals'
    /// corner there, moved by as many cells as the paste stands from them on <paramref name="pasted"/>. Null (each at its
    /// relative place) when none of their originals is in the view.
    /// </summary>
    private static Func<Arrangement, (double X, double Y)?>? AtOriginals(Arrangement pasted, IReadOnlyList<WidgetInstance> copies, IReadOnlyDictionary<string, string> copiedFrom)
    {
        var originals = copies.Select(w => copiedFrom.TryGetValue(w.Id, out var from) ? from : null)
            .OfType<string>()
            .Where(id => pasted.Find(id) is not null)
            .ToList();
        if (originals.Count == 0)
        {
            return null;
        }

        var grid = pasted.Grid;
        var paste = BlockGeometry.Bounds([.. copies.Select(w => w.Rect)]);
        var were = BlockGeometry.Bounds([.. originals.Select(id => pasted.Find(id)!.Rect)]);
        var (dx, dy) = (grid.Col(paste.X) - grid.Col(were.X), grid.Row(paste.Y) - grid.Row(were.Y));
        return layout =>
        {
            var there = BlockGeometry.Bounds([.. originals.Select(id => layout.Find(id)!.Rect)]);
            return (layout.Grid.X(layout.Grid.Col(there.X) + dx), layout.Grid.Y(layout.Grid.Row(there.Y) + dy));
        };
    }

    /// <summary>
    /// [S-13015] A desktop item's icon landing on a view that shows the item already (a copy pasted beside it, a move from
    /// another view): the view keeps one icon of it. Its free icon moves to where this one was put; one in a fence stays in
    /// its fence. Returns whether the landing widget is absorbed so (and is not to be added).
    /// </summary>
    private static bool OneIconPerItem(Arrangement target, WidgetInstance landing)
    {
        if (landing.Config is not IDesktopItemConfig { Item.Length: > 0 } config || !Desktop.DesktopViews.ShowsItem(target.View, config.Item))
        {
            return false;
        }

        if (target.Widgets.FirstOrDefault(w => w.Config is IDesktopItemConfig { Item.Length: > 0 } c && Sdk.DesktopItemKeys.Comparer.Equals(c.Item, config.Item)) is { } free)
        {
            free.Rect = landing.Rect;
        }

        return true;
    }

    /// <summary>
    /// The ids a move would take out of the state: each one that still exists in some view.
    /// </summary>
    public static HashSet<string> RemovalBlock(AppState state, IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ids);

        return new HashSet<string>(ids.Where(id => state.Views.Exists(v => v.Find(id) is not null)), StringComparer.Ordinal);
    }
}
