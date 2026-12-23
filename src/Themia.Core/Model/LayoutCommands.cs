using Themia.Core.Geometry;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19611] What the Views page does to a view's saved layouts, each one change of the host's (one undo step): Delete takes
/// one out (a display of its size then shows a preview, [S-19603]; never a view's only layout), Remake lays one again as the
/// fit from another (<see cref="LayoutFit.Derive"/> on its own metrics). A layout is never deleted by anything else: the only
/// other ways a view's layouts lose one are an undo, a change taken back and the file's read, which build them whole.
/// </summary>
public static class LayoutCommands
{
    /// <summary>[S-19611] The view's saved layouts (a screen's, never a design) in the view's order: what its card lists.</summary>
    public static IReadOnlyList<Arrangement> Saved(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return [.. view.Layouts.Where(l => l.Bound)];
    }

    /// <summary>[S-19611] Whether <paramref name="layout"/> may be deleted: a saved layout of its view, not its only one.</summary>
    public static bool CanDelete(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return layout.Bound && layout.View.Layouts.Count > 1 && layout.View.Layouts.Contains(layout);
    }

    /// <summary>[S-19611] The layouts <paramref name="layout"/> may be remade from: its view's other saved layouts, in its order.</summary>
    public static IReadOnlyList<Arrangement> RemakeSources(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return layout.Bound ? [.. Saved(layout.View).Where(l => !ReferenceEquals(l, layout))] : [];
    }

    /// <summary>
    /// [S-19611] Delete <paramref name="view"/>'s layout of <paramref name="grid"/>: false (nothing changed) where it has none
    /// or it is the view's only one.
    /// </summary>
    public static bool Delete(ViewState view, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (LayoutPreviews.Saved(view, grid) is not { } layout || !CanDelete(layout))
        {
            return false;
        }

        view.RemoveLayout(layout);
        return true;
    }

    /// <summary>
    /// [S-19611] Lay <paramref name="view"/>'s layout of <paramref name="grid"/> again as the fit from its layout of
    /// <paramref name="from"/> (<see cref="LayoutFit.Derive"/>: its own placements, the source's drawing order, the fit's
    /// boxes) on <paramref name="metrics"/>, the metrics it is laid out on (<see cref="ArrangementScreens.Of"/>; ones not settled or
    /// of another grid give way to its own grid's screen, <see cref="ArrangementScreens.Unshown"/>). <paramref name="iconCell"/> is
    /// the desktop's icon cell in DIPs. False (nothing changed) where either is not a saved layout or they are one.
    /// </summary>
    public static bool Remake(ViewState view, GridSpace grid, GridSpace from, ArrangementMetrics metrics, SizeDip iconCell)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (grid == from || LayoutPreviews.Saved(view, grid) is not { } target || LayoutPreviews.Saved(view, from) is not { } source)
        {
            return false;
        }

        var on = metrics.Writable && GridGeometry.GridDims(metrics.Screen) == grid ? metrics : ArrangementScreens.Unshown(target);
        LayoutFit.Derive(source, target, on.Screen, on.Scale, iconCell);
        return true;
    }
}
