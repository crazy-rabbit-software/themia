using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19330] The stretched grid's guard (owner, 2026-12-13: "try to make it so that the widgets actually fill the space and
/// not just have an empty space on the bottom or anywhere else."): a view's grid (<c>area.Grid()</c>, <c>ItemGrids.Of(…)</c>)
/// carries how much longer its cells are across and down on a display of another shape ([S-19305]), and a length rounded to
/// its whole cells counts them on one axis: <c>grid.Across</c> or <c>grid.Down</c>. A view's grid handed with no axis to a
/// rounding that does not choose one (<c>Whole</c>, <c>Span</c>, <c>ItemSize.Optimal</c>, <c>Count</c>, <c>Reach</c>,
/// <c>Lay</c>) counts square cells and leaves the stretched room empty. The rules that take the whole grid choose the axis
/// themselves (<c>ItemSize.Rows</c>, <c>RowsOf</c>, <c>Cells</c>, <c>Wrapped</c>, <c>ItemLayout.Size</c>, <c>ItemBases.Size</c>).
/// Read line by line in every source a widget is laid out from: a file that does it is a finding (no list of exceptions).
/// </summary>
public sealed partial class StretchAxisGuardTests
{
    /// <summary>A view's grid as an expression: its area's (<c>_area.Grid(…)</c>) or the card's under an element.</summary>
    private const string ViewGrid = @"(?:\b_?[a-z]*[aA]rea\.Grid\([^()]*\)|\bItemGrids\.Of\([^()]*\))";

    /// <summary>A local bound to a view's grid: <c>var grid = _area.Grid(scale);</c>.</summary>
    [GeneratedRegex(@"\bvar\s+(\w+)\s*=\s*(?:" + ViewGrid + @"\s*;|[^;]*\?\s*" + ViewGrid + @"\s*:[^;]*;)")]
    private static partial Regex Bound();

    [GeneratedRegex(@"\bItemSize\.(?:Optimal|Count|Reach|Lay)\(")]
    private static partial Regex Rounding();

    /// <summary>The sources a widget's layout is counted in: every view source, the pure SDK's rules.</summary>
    private static IEnumerable<string> Sources()
        => RepoFiles.ViewSources()
            .Concat(RepoFiles.CSharp(RepoFiles.At("src", "Themia.Sdk")))
            .Concat(RepoFiles.CSharp(RepoFiles.At("src", "Themia.Sdk.WinUI", "Items")))
            .Concat(RepoFiles.CSharp(RepoFiles.At("src", "Themia.Sdk.WinUI", "Bases")))
            .Distinct();

    /// <summary>The lines of <paramref name="text"/> that round a view's grid with no axis.</summary>
    internal static IReadOnlyList<string> Offences(string text)
    {
        var names = Bound().Matches(text).Select(m => Regex.Escape(m.Groups[1].Value)).Distinct().ToList();
        var grid = names.Count == 0 ? ViewGrid : $@"(?:{ViewGrid}|\b(?:{string.Join('|', names)})\b)";

        // The grid with no axis after it, as a receiver of a rounding or an argument (followed by "," or ")").
        var receiver = new Regex(grid + @"\s*\.(?:Whole|Span)\(");
        var argument = new Regex(grid + @"(?!\s*\.)\s*[,)]");
        var found = new List<string>();
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            if (receiver.IsMatch(line) || (Rounding().IsMatch(line) && argument.IsMatch(line[Rounding().Match(line).Index..])))
            {
                found.Add($"{i + 1}: {line.Trim()}");
            }
        }

        return found;
    }

    [Fact]
    public void S19330_no_layout_rounds_a_views_grid_to_cells_without_an_axis()
    {
        var found = Sources()
            .SelectMany(file => Offences(File.ReadAllText(file)).Select(line => $"{RepoFiles.Relative(file)}:{line}"))
            .ToList();
        Assert.True(found.Count == 0, "count on grid.Across or grid.Down:\n" + string.Join('\n', found));
    }

    [Theory]
    [InlineData("var h = ItemSize.Optimal(28, _area.Grid(scale));", true)]
    [InlineData("var h = ItemSize.Optimal(28, _area.Grid(scale).Down);", false)]
    [InlineData("var grid = ItemGrids.Of(this);\nvar h = ItemSize.Optimal(28, grid);", true)]
    [InlineData("var grid = ItemGrids.Of(this);\nvar h = ItemSize.Optimal(28, grid.Across);", false)]
    [InlineData("var grid = _area.Grid();\nvar band = grid.Whole(40);", true)]
    [InlineData("var grid = _area.Grid();\nvar band = grid.Down.Whole(40);", false)]
    [InlineData("var grid = _area.Grid();\nvar rows = ItemSize.Rows(h, 1, grid);", false)]
    [InlineData("var grid = area.IsMeasured ? area.Grid() : ItemGrid.Default();\nvar n = ItemSize.Count(w, 80, grid, 1);", true)]
    [InlineData("var g = ItemGrid.Default();\nvar h = ItemSize.Optimal(28, g);", false)]
    public void S19330_the_guard_reads_an_axis_from_the_line(string text, bool offends)
        => Assert.Equal(offends, Offences(text).Count > 0);
}
