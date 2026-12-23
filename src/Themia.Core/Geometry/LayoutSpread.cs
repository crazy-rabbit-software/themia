using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19606] A widget added on one layout of a view is placed on every other layout of it (WR-95: "it should place it
/// everywhere, just approximate"). For a block of widgets just placed on one layout (a widget, a ready-made group, a paste
/// of several), the boxes it gets on another layout <c>L</c>:
/// <list type="number">
/// <item>the same relative place (the block's corner as a fraction of the layout it was placed on, on <c>L</c>'s nearest
/// lines), or the corner the caller names (a paste into its originals' view: at the originals there, the paste's offset
/// kept), and the same size in cells (a cell is 10 DIP on every layout, [S-19621]: the count carries, the fraction does not);</item>
/// <item>fitted to each kind's sizing on <c>L</c>'s metrics (<see cref="ArrangementScreens"/>) at the widget scale of a display that
/// shows it, as one block (<see cref="GridFit.Layout"/>: touching widgets still touch); a desktop icon keeps its cells, its
/// box being the desktop grid's ([S-11887]);</item>
/// <item>landed as a placement lands a block (<see cref="BlockGeometry.PlaceAt"/>, <see cref="BlockGeometry.Land"/>): on
/// the lines, in reach, clear of the taskbars of the displays that show <c>L</c> ([S-855]);</item>
/// <item>where that overlaps a widget of <c>L</c>: the block moved whole to the nearest free room
/// (<see cref="DesktopGrid.NearestFree(ValueTuple{double, double}, double, double, IReadOnlyList{FracRect}, ScreenMetrics)"/>);
/// with none, it stays at its place, overlapping (widgets may overlap).</item>
/// </list>
/// Deterministic, pure (nothing is written), every box whole cells of <c>L</c> ([S-19620]).
/// </summary>
public static class LayoutSpread
{
    private const string Scope = "layouts";

    /// <summary>
    /// The boxes the widgets of <paramref name="block"/> (their <see cref="WidgetInstance.Rect"/>: boxes on a layout of
    /// <paramref name="from"/>) take on <paramref name="to"/>, in their order, laid out on <paramref name="on"/> (a layout's
    /// metrics; ones that may not write geometry yet stand aside for <paramref name="to"/>'s own grid's screen). With
    /// <paramref name="corner"/> (fractions of <paramref name="to"/>) the block's corner goes there instead of its relative place.
    /// </summary>
    public static IReadOnlyList<FracRect> Boxes(IReadOnlyList<WidgetInstance> block, GridSpace from, Arrangement to, ArrangementMetrics on, (double X, double Y)? corner = null)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(to);
        if (block.Count == 0)
        {
            return [];
        }

        var grid = to.Grid;
        var metrics = Usable(to, on);
        var screen = metrics.Screen;

        // 1. The block's corner at its relative place (or the one named), each member at its offset and size in cells.
        var cells = block.Select(w => GridBoxes.Cells(w.Rect, from).Box).ToList();
        var (left, top) = (cells.Min(c => c.X), cells.Min(c => c.Y));
        var (x, y) = corner ?? (from.X(left), from.Y(top));
        var (col, row) = (grid.Col(x), grid.Row(y));
        var boxes = cells.Select(c => grid.Frac(new CellBox(col + c.X - left, row + c.Y - top, c.W, c.H))).ToList();

        // 2. Each held to its kind's sizing there, as one block.
        var limits = block.Select(w => Limits(w, screen, metrics.Scale)).ToList();
        var fitted = GridFit.Layout(boxes, limits, screen);

        // 3. Landed as a placed block: on the lines, in reach, clear of the taskbars.
        var bounds = BlockGeometry.Bounds(fitted);
        var delta = BlockGeometry.PlaceAt(fitted, bounds, bounds.X + (bounds.W / 2), bounds.Y + (bounds.H / 2), screen);
        var landed = fitted.Select(r => BlockGeometry.Land(r, delta, screen)).ToList();

        // 4. Clear of the layout's widgets where there is room: the nearest, the block whole.
        var occupied = DesktopGrid.Occupied(to);
        if (landed.Exists(r => !DesktopGrid.Free(r, occupied)))
        {
            var box = BlockGeometry.Bounds(landed);
            if (DesktopGrid.NearestFree((box.W, box.H), box.X, box.Y, occupied, screen) is { } free)
            {
                var (dx, dy) = (free.X - box.X, free.Y - box.Y);
                landed = [.. landed.Select(r => r with { X = r.X + dx, Y = r.Y + dy })];
            }
        }

        // [S-19620] Whole cells of the layout: float noise of the sums above taken off, so a box equals itself on every read.
        return [.. landed.Select(r => GridBoxes.OnLines(r, grid))];
    }

    /// <summary>
    /// The metrics a spread lays out on for <paramref name="to"/>: <paramref name="on"/> where they may write geometry and are
    /// of its grid, else its own grid's screen ([S-854]: a display not settled yet writes nothing by its metrics).
    /// </summary>
    private static ArrangementMetrics Usable(Arrangement to, ArrangementMetrics on)
    {
        if (!on.Writable)
        {
            return ArrangementScreens.Unshown(to);
        }

        if (GridGeometry.GridDims(on.Screen) != to.Grid)
        {
            Log.Warn(Scope, $"view '{to.View.Id}': the metrics given for its layout of {to.Grid.Cols} x {to.Grid.Rows} cells are of another grid ({on.Screen.Width} x {on.Screen.Height} DIPs); spread on its own grid's screen");
            return ArrangementScreens.Unshown(to);
        }

        return on;
    }

    /// <summary>
    /// A widget's sizing on <paramref name="screen"/> at <paramref name="scale"/>, the display's; none for a desktop icon (its
    /// box is the desktop grid's cell, carried in cells) and for a kind this build does not have.
    /// </summary>
    private static SizeLimits? Limits(WidgetInstance widget, ScreenMetrics screen, double scale)
        => widget.Config is null or IDesktopItemConfig || !ModuleCatalog.TryGet(widget.Config.Kind, out _)
            ? null
            : SizeFit.Limits(widget, screen, WidgetScale.For(widget, scale));
}
