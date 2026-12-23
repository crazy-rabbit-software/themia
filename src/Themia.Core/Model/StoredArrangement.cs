using Themia.Core.Diagnostics;
using Themia.Core.Geometry;

namespace Themia.Core.Model;

/// <summary>
/// [S-20890] A view's arrangement as the file holds it: the grid it was made on (<c>"grid"</c>), how much of it was
/// visible (<c>"area"</c>), and a box for every widget of the view in drawing order, each naming its widget by id and standing
/// on whole cells of that grid. Read only to be bound to the view's widgets (<see cref="ViewState"/>'s read); the live one is
/// an <see cref="Arrangement"/>.
/// </summary>
internal sealed class StoredArrangement
{
    private const string Scope = "store";

    /// <summary>[S-20890] The grid the boxes are whole cells of.</summary>
    public StoredGrid? Grid { get; init; }

    /// <summary>[S-20890] How much of <see cref="Grid"/> was visible; null (left out) where that is not known yet ([S-20901]).</summary>
    public StoredGrid? Area { get; init; }

    /// <summary>A box for every widget of the view, in drawing order (the first drawn first).</summary>
    public List<StoredBox>? Boxes { get; init; } = [];

    /// <summary>
    /// [S-20890] <paramref name="made"/> as the file holds it: each box whole cells of its grid. A box that is not (every
    /// rule that writes geometry puts it on the lines, so one is a bug) is logged as an error naming the widget, the
    /// grid and its DIPs, and written on its nearest lines.
    /// </summary>
    public static StoredArrangement Of(Arrangement made)
    {
        var boxes = new List<StoredBox>(made.Widgets.Count);
        foreach (var placed in made.Widgets)
        {
            var (cells, whole) = GridBoxes.Cells(placed.Rect, made.Grid);
            if (!whole)
            {
                var extent = made.Extent;
                var r = placed.Rect;
                Log.Error(Scope, FormattableString.Invariant(
                    $"widget '{placed.Id}' of view '{made.View.Name}' (grid {made.Grid.Cols} x {made.Grid.Rows}) is off its cells at {r.X * extent.Width:0.###},{r.Y * extent.Height:0.###} {r.W * extent.Width:0.###}x{r.H * extent.Height:0.###} DIPs; written on its nearest lines, cells {cells.X},{cells.Y} {cells.W}x{cells.H}"));
                if (System.Diagnostics.Debugger.IsAttached)
                {
                    System.Diagnostics.Debugger.Break();
                }
            }

            boxes.Add(new StoredBox { Id = placed.Id, Column = cells.X, Row = cells.Y, Columns = cells.W, Rows = cells.H });
        }

        return new()
        {
            Grid = new StoredGrid { Columns = made.Grid.Cols, Rows = made.Grid.Rows },
            Area = made.KnownArea is { } area ? new StoredGrid { Columns = area.Cols, Rows = area.Rows } : null,
            Boxes = boxes,
        };
    }
}

/// <summary>[S-19620] A grid in the file: its whole 10-DIP cells across and down.</summary>
internal sealed class StoredGrid
{
    public int Columns { get; init; }

    public int Rows { get; init; }
}

/// <summary>[S-20890] One widget's box in a stored arrangement: its widget's id and its whole cells of the grid, from its top-left cell.</summary>
internal sealed class StoredBox
{
    public string? Id { get; init; }

    public int Column { get; init; }

    public int Row { get; init; }

    public int Columns { get; init; }

    public int Rows { get; init; }
}
