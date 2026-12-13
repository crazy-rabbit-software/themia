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
/// the widget's display in DIPs ([S-06b]: about 10, screen / columns), <see cref="Scale"/> the display's raster scale. A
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
    /// its items on one pitch, its display's width over its columns ([S-12830]), seldom exactly 10 (9.974 at 1536 wide): a
    /// row of 40 is 4.01 of those cells and takes four, not five. Only an item's optimal is counted so; the host's box is
    /// <see cref="GridCells"/>'s (float noise alone), and the items keep their size in whatever box it lays.
    /// </summary>
    public const double Slack = 0.02;

    /// <summary>
    /// [S-19305] How much longer a cell is across than <see cref="Pitch"/>: a view shown on a display of another shape than
    /// the screen it was made on keeps that screen's grid, stretched over the display, while its content keeps its shape
    /// (1: square cells, the screen it was made on).
    /// </summary>
    public double StretchAcross { get; init; } = 1;

    /// <summary>[S-19305] How much longer a cell is down than <see cref="Pitch"/> (<see cref="StretchAcross"/>).</summary>
    public double StretchDown { get; init; } = 1;

    /// <summary>
    /// [S-19305] The grid along the card's width: <see cref="Whole"/> counts whole cells there, each
    /// <see cref="StretchAcross"/> times the pitch. An item's width is counted on it.
    /// </summary>
    public ItemGrid Across => this with { AxisStretch = Usable(StretchAcross) };

    /// <summary>[S-19305] The grid down the card: <see cref="Whole"/> counts whole cells there. An item's height is counted on it.</summary>
    public ItemGrid Down => this with { AxisStretch = Usable(StretchDown) };

    /// <summary>The stretch of the axis chosen (<see cref="Across"/>, <see cref="Down"/>); 1 where none is.</summary>
    private double AxisStretch { get; init; } = 1;

    /// <summary>The fewest whole cells that hold <paramref name="length"/> (at least one), within <see cref="Slack"/>.</summary>
    public int Cells(double length)
        => !double.IsFinite(length) || length <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((length / Pitch) - Slack));

    /// <summary>
    /// <paramref name="length"/> rounded up to whole cells. [S-19305] On an axis (<see cref="Across"/>, <see cref="Down"/>)
    /// the cells are counted on the pitch and are as long as they stand there: a length is as many cells as on the screen
    /// the view was made on, each stretched with the grid.
    /// </summary>
    public double Whole(double length) => Cells(length) * Pitch * Usable(AxisStretch);

    /// <summary>
    /// [S-19324] <paramref name="cells"/> whole cells laid end to end (a gap of that many blocks), each as long as it stands
    /// on the axis chosen (<see cref="Across"/>, <see cref="Down"/>); the pitch's where none is.
    /// </summary>
    public double Span(int cells) => Math.Max(0, cells) * Pitch * Usable(AxisStretch);

    /// <summary>[S-19324] How much longer a cell is on the axis chosen than <see cref="Pitch"/> (1 where none is).</summary>
    public double Stretch => Usable(AxisStretch);

    /// <summary>
    /// [S-19334] Where an item's content of a fixed extent stands in an item <paramref name="length"/> long on the axis chosen
    /// (<see cref="Across"/>, <see cref="Down"/>; owner, 2026-12-13: "not just have an empty space on the bottom"): laid in the
    /// length the item had where the view was made (its length over the axis's stretch, at its own sizes) and centred in it, the
    /// room the stretch adds shared over and under it, as a list's row centres its content. On square cells the whole length
    /// from its start. A length that is not one: nothing.
    /// </summary>
    public (double Offset, double Length) Kept(double length)
    {
        if (!double.IsFinite(length) || length <= 0)
        {
            return (0, 0);
        }

        var laid = length / Usable(AxisStretch);
        return ((length - laid) / 2, laid);
    }

    private static double Usable(double stretch) => double.IsFinite(stretch) && stretch > 0 ? stretch : 1;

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
