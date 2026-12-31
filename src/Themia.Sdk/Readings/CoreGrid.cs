using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-24834] Where each processor's own graph stands: a grid that fills the field, every cell as large as the next, chosen so that the cells are as
/// near twice as wide as high as the field lets them be, and with no hole in the last row where such a grid has room. Pure.
/// </summary>
public static class CoreGrid
{
    /// <summary>The least a history says something in; under it each processor has one bar of its load now.</summary>
    public const double LeastWidth = FamilySpace.S4 + FamilySpace.S2, LeastHeight = FamilySpace.S3;

    private const double Gap = FamilySpace.S2;

    /// <summary>A cell a processor, row by row, on whole DIPs; empty where <paramref name="count"/> graphs have no room.</summary>
    public static IReadOnlyList<GraphBox> Of(int count, double width, double height)
    {
        var (best, score) = (0, 0.0);
        var (even, evenScore) = (0, 0.0);
        for (var columns = 1; columns <= count; columns++)
        {
            var rows = Rows(count, columns);
            var (wide, high) = (Cell(width, columns), Cell(height, rows));
            if (wide < LeastWidth || high < LeastHeight)
            {
                continue;
            }

            // A row that is not full wastes what its empty cells take.
            var fits = Math.Min(wide / 2, high) * count / (columns * rows);
            if (fits > score)
            {
                (best, score) = (columns, fits);
            }

            if (columns * rows == count && fits > evenScore)
            {
                (even, evenScore) = (columns, fits);
            }
        }

        // A full grid, unless its cells are far worse shaped.
        best = evenScore > score * 0.6 ? even : best;
        if (best == 0)
        {
            return [];
        }

        var lines = Rows(count, best);
        var cells = new GraphBox[count];
        for (var i = 0; i < count; i++)
        {
            var (left, right) = Side(i % best, best, width);
            var (top, bottom) = Side(i / best, lines, height);
            cells[i] = new(left, top, right - left, bottom - top);
        }

        return cells;
    }

    private static int Rows(int count, int columns) => (count + columns - 1) / columns;

    private static double Cell(double length, int cells) => Math.Floor((length + Gap) / cells) - Gap;

    private static (double From, double To) Side(int index, int cells, double length)
        => (Math.Round(index * (length + Gap) / cells), Math.Round((index + 1) * (length + Gap) / cells) - Gap);
}
