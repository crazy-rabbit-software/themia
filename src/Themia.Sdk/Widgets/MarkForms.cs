using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-20849] What a list of files is where its items do not fit with their names: their icons at 16, in cells of one row's side.
/// Under the title bar, alone in a narrow tall card, or in one line after the list's name; a folder and a fence ask here alike. Pure.
/// </summary>
public static class MarkForms
{
    /// <summary>The fewest icons a line or a column of them is worth: under it the list as one item says more.</summary>
    public const int Least = 4;

    /// <summary>The narrowest line that holds a list's name, three icons and its count.</summary>
    public const double StripLeast = 200;

    /// <summary>One icon's pitch in that line.</summary>
    public const double StripPitch = FamilySpace.S6;

    /// <summary>The lowest box a line of icons stands in.</summary>
    private const double Low = FamilyShape.Icon + (2 * FamilySpace.LeastInset);

    /// <summary>The icons under a title bar <paramref name="title"/> tall: a line of them, <paramref name="side"/> the side of a cell.</summary>
    public static FormNeed Titled(int detail, double title, double side) => OneSize.Need(detail, OneSize.BarLeast, title + side);

    /// <summary>The icons alone: a column of <see cref="Least"/>, and where the user has hidden the title bar (<paramref name="bare"/>) a line or a square of as many.</summary>
    public static IEnumerable<FormNeed> Alone(int detail, bool bare, double side)
    {
        yield return OneSize.Need(detail, Low, Least * side);
        if (bare)
        {
            yield return OneSize.Need(detail, Least * side, Low);
            yield return OneSize.Need(detail, Least / 2 * side, Least / 2 * side);
        }
    }

    /// <summary>The list's name, its icons and its count in one line.</summary>
    public static FormNeed Strip(int detail) => OneSize.Need(detail, StripLeast, Low);

    /// <summary>The cells in a box <paramref name="width"/> by <paramref name="height"/>: whole columns, one centred in a box narrower than two; one line fills a box lower than a cell.</summary>
    public static CellGrid Cells(double width, double height, double side, double scale)
    {
        var columns = Math.Max(1, (int)Math.Floor((width + LayoutMath.Tolerance) / side));
        var rows = Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / side));
        return new CellGrid(columns, rows, columns == 1 ? Math.Min(width, 2 * side) : side, Math.Min(side, Math.Max(1, height)), FamilyShape.Icon, Named: false) { Scale = scale };
    }

    /// <summary>How far the first cell stands from the box's edge: under a title bar its icon on the title's own edge, alone the columns centred.</summary>
    public static double Start(CellGrid cells, double width, bool titled)
        => titled ? Math.Max(0, FamilySpace.Inset - ((cells.Width - cells.Icon) / 2)) : Math.Max(0, Math.Floor((width - (cells.Columns * cells.Width)) / 2));
}
