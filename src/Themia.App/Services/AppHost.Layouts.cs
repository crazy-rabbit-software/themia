using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;

namespace Themia.App.Services;

/// <summary>
/// [S-19611] The Views page's commands on a view's layouts: Delete and Remake from, each one change (<see cref="Mutate"/>, one
/// undo step) after which the previews follow ([S-19603]); and what the page and the edit bar read of a display: the grid it
/// shows its view's layout of, and what that layout is called.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// [S-19601] The grid the display <paramref name="monitorId"/> shows its view's layout of (<see cref="SurfaceMetrics.Grid"/>);
    /// null where Themia has no live surface there or the surface's size is not known yet.
    /// </summary>
    internal GridSpace? DisplayGrid(string monitorId)
        => _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.Monitor.Id, monitorId, StringComparison.Ordinal)) is { } window
            && window.Surface is { Screen.IsUsable: true } surface
                ? surface.Grid
                : null;

    /// <summary>
    /// [S-19611] Delete <paramref name="viewId"/>'s layout of <paramref name="grid"/> (never its only one, <see cref="LayoutCommands.Delete"/>):
    /// one undo step, Ctrl+Z brings it back with its boxes and order. A display of that size shows a preview from then on.
    /// </summary>
    public void DeleteLayout(string viewId, GridSpace grid)
    {
        var deleted = false;
        Mutate(state => deleted = state.FindView(viewId) is { } view && LayoutCommands.Delete(view, grid), undo: UndoAction.Change);
        Log.Info(Scope, deleted
            ? $"view '{viewId}': the layout of {grid.Cols} x {grid.Rows} cells deleted"
            : $"view '{viewId}': no layout of {grid.Cols} x {grid.Rows} cells to delete, or its only one; nothing deleted");
    }

    /// <summary>
    /// [S-19611] Lay <paramref name="viewId"/>'s layout of <paramref name="grid"/> again as the fit from its layout of
    /// <paramref name="from"/> (<see cref="LayoutCommands.Remake"/>), on the metrics it is laid out on (<see cref="ArrangementMetricsOf"/>):
    /// one undo step.
    /// </summary>
    public void RemakeLayout(string viewId, GridSpace grid, GridSpace from)
    {
        var remade = false;
        Mutate(
            state => remade = state.FindView(viewId) is { } view && LayoutPreviews.Saved(view, grid) is { } layout
                && LayoutCommands.Remake(view, grid, from, ArrangementMetricsOf(layout), DeskCellDip),
            undo: UndoAction.Change);
        Log.Info(Scope, remade
            ? $"view '{viewId}': the layout of {grid.Cols} x {grid.Rows} cells remade from {from.Cols} x {from.Rows}"
            : $"view '{viewId}': no layouts of {grid.Cols} x {grid.Rows} and {from.Cols} x {from.Rows} cells to remake one from the other; nothing changed");
    }
}
