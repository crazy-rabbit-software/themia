using Themia.Core.Widgets;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-19620] A layout's grid and its boxes as whole cells of it: the one place a box becomes cells (<see cref="Cells"/>)
/// and is put on a grid's lines (<see cref="OnLines"/>). A layout's grid is whole 10-DIP cells of a screen
/// ([S-19621]); its boxes are fractions of that screen on its lines, stored as cells ([S-19601]).
/// </summary>
public static class LayoutGrids
{
    /// <summary>
    /// [S-19620] The most cells a grid has on an axis: 2048, a screen of 20480 DIPs, far past any display (an 8K panel at
    /// 100 % is 768 columns). A grid past it is no screen's, read as no grid.
    /// </summary>
    public const int MaxCells = 2048;

    /// <summary>[S-19620] Whether <paramref name="grid"/> is a screen's: at least one cell and at most <see cref="MaxCells"/> each way.</summary>
    public static bool IsSane(GridSpace grid)
        => grid.Cols is >= 1 and <= MaxCells && grid.Rows is >= 1 and <= MaxCells;

    /// <summary>[S-19620] The grid of a screen of <paramref name="screen"/>'s size: its whole cells ([S-19621]).</summary>
    public static GridSpace Of(Themia.Sdk.SizeDip screen) => GridGeometry.GridDims(new ScreenMetrics(screen.Width, screen.Height));

    /// <summary>
    /// [S-19620] <paramref name="box"/> on the lines of <paramref name="grid"/>: each edge on its nearest line, at least one
    /// cell each way. A box already on them is the same box.
    /// </summary>
    public static FracRect OnLines(FracRect box, GridSpace grid) => grid.Frac(Cells(box, grid).Box);

    /// <summary>
    /// [S-19601] <paramref name="box"/> as whole cells of <paramref name="grid"/> (each edge on its nearest line, at least one
    /// cell each way), and whether it was on them already (every edge within float noise of its line, the size a cell or more).
    /// </summary>
    public static (CellBox Box, bool Whole) Cells(FracRect box, GridSpace grid)
    {
        var (left, top) = (box.X * grid.Cols, box.Y * grid.Rows);
        var (right, bottom) = (box.Right * grid.Cols, box.Bottom * grid.Rows);
        var (x, y) = (GridSpace.Nearest(left), GridSpace.Nearest(top));
        var (r, b) = (GridSpace.Nearest(right), GridSpace.Nearest(bottom));
        var cells = new CellBox(x, y, Math.Max(1, r - x), Math.Max(1, b - y));
        var whole = On(left, x) && On(top, y) && On(right, r) && On(bottom, b) && r - x >= 1 && b - y >= 1;
        return (cells, whole);
    }

    private static bool On(double cells, int line) => Math.Abs(cells - line) <= 1e-6;
}
