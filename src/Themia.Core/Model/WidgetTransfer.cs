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
    /// layout <paramref name="layoutOf"/> gives (the one the landing display edits) — all in one go, so a move across views
    /// can neither duplicate a widget nor drop it, and a move back into its own view leaves exactly
    /// one of each.
    /// <para>
    /// A moved widget that still exists lands as <b>itself</b>: the live instance, with whatever its
    /// config became since the snapshot, takes the planned rect. Only an original deleted meanwhile
    /// is put back from the snapshot.
    /// </para>
    /// </summary>
    public static void ApplyPlacement(this AppState state, PastePlan plan, string targetViewId, Func<ViewState, ViewLayout> layoutOf)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(layoutOf);

        var removed = new List<WidgetInstance>();
        foreach (var id in plan.RemoveIds)
        {
            foreach (var view in state.Views)
            {
                // The live placement a move lands as: its view's one layout's (a move across views is stage 3's to spread).
                if (view.Layouts[0].Find(id) is not { } widget)
                {
                    continue;
                }

                view.Remove(widget.Id);
                removed.Add(widget);
                break;
            }
        }

        var target = layoutOf(state.FindView(targetViewId) ?? state.ActiveView());

        foreach (var planned in plan.Added)
        {
            var original = removed.Find(w => string.Equals(w.Id, planned.Id, StringComparison.Ordinal));
            if (original is not null)
            {
                removed.Remove(original);
                original.Rect = planned.Rect;
            }

            var landing = original ?? planned;
            if (!OneIconPerItem(target, landing))
            {
                target.View.Add(landing);
            }
        }

        foreach (var widget in removed)
        {
            if (!OneIconPerItem(target, widget))
            {
                target.View.Add(widget);
            }
        }
    }

    /// <summary>
    /// [S-13015] A desktop item's icon landing on a view that shows the item already (a copy pasted beside it, a move from
    /// another view): the view keeps one icon of it. Its free icon moves to where this one was put; one in a fence stays in
    /// its fence. Returns whether the landing widget is absorbed so (and is not to be added).
    /// </summary>
    private static bool OneIconPerItem(ViewLayout target, WidgetInstance landing)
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
