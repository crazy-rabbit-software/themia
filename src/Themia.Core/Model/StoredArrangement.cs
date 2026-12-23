using Themia.Core.Diagnostics;
using Themia.Core.Geometry;

namespace Themia.Core.Model;

/// <summary>
/// [S-19600] [S-19601] [S-19620] A layout of a view as the file holds it: the grid it belongs to, either a screen's
/// (<see cref="Grid"/>, <c>"grid"</c>) or a design's no display has bound yet (<see cref="Design"/>, <c>"design"</c>):
/// exactly one of the two; and a box for every widget of the view in drawing order, each naming its widget by id and
/// standing on whole cells of that grid. Read only to be bound to the view's widgets (<see cref="ViewState"/>'s read); the
/// live layout is a <see cref="Arrangement"/>.
/// </summary>
internal sealed class StoredArrangement
{
    private const string Scope = "store";

    /// <summary>[S-19620] The screen's grid the layout belongs to; null (left out) for a design.</summary>
    public StoredGrid? Grid { get; init; }

    /// <summary>[S-19620] The grid of a design no display has bound yet; null (left out) for a bound layout.</summary>
    public StoredGrid? Design { get; init; }

    /// <summary>A box for every widget of the view, in drawing order (the first drawn first).</summary>
    public List<StoredBox>? Boxes { get; init; } = [];

    /// <summary>
    /// [S-19601] <paramref name="layout"/> as the file holds it: each box whole cells of its grid. A box that is not (every
    /// rule that writes geometry puts it on the lines, so one is a bug) is logged as an error naming the widget, the
    /// layout and its DIPs, and written on its nearest lines.
    /// </summary>
    public static StoredArrangement Of(Arrangement layout)
    {
        var grid = new StoredGrid { Columns = layout.Grid.Cols, Rows = layout.Grid.Rows };
        var boxes = new List<StoredBox>(layout.Widgets.Count);
        foreach (var placed in layout.Widgets)
        {
            var (cells, whole) = GridBoxes.Cells(placed.Rect, layout.Grid);
            if (!whole)
            {
                var extent = layout.Extent;
                var r = placed.Rect;
                Log.Error(Scope, FormattableString.Invariant(
                    $"widget '{placed.Id}' of view '{layout.View.Name}' ({(layout.Bound ? "grid" : "design")} {layout.Grid.Cols} x {layout.Grid.Rows}) is off its layout's cells at {r.X * extent.Width:0.###},{r.Y * extent.Height:0.###} {r.W * extent.Width:0.###}x{r.H * extent.Height:0.###} DIPs; written on its nearest lines, cells {cells.X},{cells.Y} {cells.W}x{cells.H}"));
                if (System.Diagnostics.Debugger.IsAttached)
                {
                    System.Diagnostics.Debugger.Break();
                }
            }

            boxes.Add(new StoredBox { Id = placed.Id, Column = cells.X, Row = cells.Y, Columns = cells.W, Rows = cells.H });
        }

        return new() { Grid = layout.Bound ? grid : null, Design = layout.Bound ? null : grid, Boxes = boxes };
    }
}

/// <summary>[S-19620] A layout's grid in the file: its whole 10-DIP cells across and down.</summary>
internal sealed class StoredGrid
{
    public int Columns { get; init; }

    public int Rows { get; init; }
}

/// <summary>[S-19601] One widget's box in a stored layout: its widget's id and its whole cells of the layout's grid, from its top-left cell.</summary>
internal sealed class StoredBox
{
    public string? Id { get; init; }

    public int Column { get; init; }

    public int Row { get; init; }

    public int Columns { get; init; }

    public int Rows { get; init; }
}
