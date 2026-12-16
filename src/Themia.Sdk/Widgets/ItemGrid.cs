namespace Themia.Core.Widgets;

/// <summary>
/// [S-11807] The host's count of whole cells along an axis: a length that is <c>cells</c> of an axis's cells (its length
/// over that axis's own pitch, the screen's DIPs along it over its lines) takes them rounded up, float noise forgiven, at
/// least one. What the host lays a widget's box in (<c>GridFit</c>) and what a picture of a fence lays its title bar and
/// icon boxes in (<c>FenceGrid.OnGrid</c>), so the picture is what the host lays. An item's optimal length inside a card is
/// counted by <see cref="ItemGrid.Cells"/> instead, on purpose (its slack); [S-14810] the items keep that size in any
/// box the host lays, the last cut by its foot.
/// </summary>
public static class GridCells
{
    /// <summary>How far past a whole number of cells a length may be and still count as it: float noise only.</summary>
    public const double Noise = 1e-6;

    /// <summary>The whole cells <paramref name="cells"/> of them take: rounded up, at least one.</summary>
    public static int Up(double cells)
        => double.IsFinite(cells) ? (int)Math.Max(1, Math.Ceiling(cells - Noise)) : 1;

    /// <summary>The whole cells <paramref name="cells"/> of them hold: rounded down, at least one.</summary>
    public static int Down(double cells)
        => double.IsFinite(cells) ? (int)Math.Max(1, Math.Floor(cells + Noise)) : 1;
}

/// <summary>
/// [S-12830] [S-14810] The desktop grid a widget's items lay on (owner, 2026-11-20: "the widget items should actually have
/// a fixed size"). <see cref="Cell"/> is the grid's drawn pitch on
/// the widget's display in the card's content units ([S-19622]: a cell is exactly 10 DIP on every display; the card's
/// content scale divides it, so 8 in a card drawn at 125 %), <see cref="Scale"/> the display's raster scale. A
/// repeated item's optimal length is its natural length in whole cells (<see cref="Whole"/>, a row of 28 three), its one
/// fixed size (<see cref="ItemSize"/>).
/// </summary>
public readonly record struct ItemGrid(double Cell, double Scale = 1)
{
    /// <summary>[S-06b] The cell's target, and the pitch a view uses before it knows its display's.</summary>
    public const double DefaultCell = 10;

    /// <summary>The default grid at <paramref name="scale"/>.</summary>
    public static ItemGrid Default(double scale = 1) => new(DefaultCell, scale);

    /// <summary>The pitch, a usable one (the default for a degenerate value).</summary>
    public double Pitch => double.IsFinite(Cell) && Cell > 0 ? Cell : DefaultCell;

    /// <summary>The raster scale, a usable one.</summary>
    public double Raster => double.IsFinite(Scale) && Scale > 0 ? Scale : 1;

    /// <summary>
    /// [S-14500] How far past a whole cell a length may reach and still count as that cell: a fiftieth of one. A view lays
    /// its items on one pitch, the desktop's 10-DIP cell over its card's content scale ([S-12830], [S-19622]), which need
    /// not divide an item's natural length evenly: a length a hair past whole cells takes those cells, not one more. Only
    /// an item's optimal is counted so; the host's box is
    /// <see cref="GridCells"/>'s (float noise alone), and the items keep their size in whatever box it lays.
    /// </summary>
    public const double Slack = 0.02;

    /// <summary>The fewest whole cells that hold <paramref name="length"/> (at least one), within <see cref="Slack"/>.</summary>
    public int Cells(double length)
        => !double.IsFinite(length) || length <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((length / Pitch) - Slack));

    /// <summary><paramref name="length"/> rounded up to whole cells. The cells are square: one pitch across and down ([S-19602]).</summary>
    public double Whole(double length) => Cells(length) * Pitch;

    /// <summary>Whether <paramref name="length"/> is a whole number of cells, within <paramref name="tolerance"/> DIP.</summary>
    public bool IsWhole(double length, double tolerance = 0.5)
    {
        if (!double.IsFinite(length) || length <= 0)
        {
            return false;
        }

        var cells = Math.Round(length / Pitch);
        return cells >= 1 && Math.Abs(length - (cells * Pitch)) <= tolerance;
    }
}
