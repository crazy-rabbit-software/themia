using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20794] [S-20795] What a list keeps in a narrow or low card: whole cells only, no sliver of a row.</summary>
public sealed class RowNarrowTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.RowList)]
    public void S20795_the_last_cell_is_cut_at_its_full_size_and_a_sliver_of_one_is_not_drawn(ItemStyle style)
    {
        var shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.End], []);
        for (var side = 120.0; side < 420; side += 7)
        {
            var lay = ItemLayout.Lay(style, 40, side, side, WidgetGround.Card, shape, ItemCells.Base with { AcrossWidth = 60 }, Grid);
            (double From, double Long) Along(ItemPlace b) => style == ItemStyle.RowList ? (b.X, b.Width) : (b.Y, b.Height);
            Assert.All(lay.Boxes, b => Assert.Equal(Along(lay.Boxes[0]).Long, Along(b).Long, 1.0));
            Assert.All(lay.Boxes, b => Assert.False(ItemSize.IsSliver(side - Along(b).From, Along(b).Long)));

            // Nothing the card could show is left out: what is free behind the last line is a third of a line at most.
            var (from, length) = Along(lay.Boxes[^1]);
            Assert.InRange(side - from - length, -length, (length / 3) + 1);
        }
    }

    [Theory]
    [InlineData(150, 2)]
    [InlineData(145, 2)]
    [InlineData(130, 1)]
    [InlineData(100, 1)]
    public void S20795_a_grid_one_and_a_half_rows_high_draws_two_rows(double height, int rows)
    {
        var shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title], []);
        var cells = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: false);
        foreach (var ground in new[] { WidgetGround.Card, WidgetGround.Transparent })
        {
            var lay = ItemLayout.Lay(ItemStyle.Grid, 20, 240, height, ground, shape, cells, Grid);
            Assert.Equal(rows, lay.Boxes.Select(b => b.Y).Distinct().Count());
            Assert.All(lay.Boxes, b => Assert.Equal(100, b.Height));
        }

        // Across, as many of a horizontal list's 80 wide items as its width reaches.
        Assert.Equal(3, ItemLayout.Lay(ItemStyle.RowList, 20, 200, 100, WidgetGround.Card, shape, cells, Grid).Boxes.Count);
        Assert.Equal(2, ItemLayout.Lay(ItemStyle.RowList, 20, 185, 100, WidgetGround.Card, shape, cells, Grid).Boxes.Count);
    }

    [Theory]
    [InlineData(100, 3)]
    [InlineData(102, 4)]
    [InlineData(92, 3)]
    [InlineData(68, 2)]
    [InlineData(20, 1)]
    public void S20795_no_sliver_of_a_row_at_a_lists_foot(double height, int rows)
    {
        var shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.End], []);
        Assert.Equal(rows, ItemLayout.Lay(ItemStyle.ColumnList, 9, 300, height, WidgetGround.Card, shape, ItemCells.Base, Grid).Boxes.Count);
        Assert.Equal(rows, ItemLayout.Lay(ItemStyle.Table, 9, 300, height, WidgetGround.Card, shape, ItemCells.Base, Grid).Boxes.Count);
        double[] bottoms = [30, 60, 90, 120];
        Assert.Equal(height is 100 or 92 or 68 ? Math.Floor(height / 30) * 30 : height, KitChecks.ViewEnd(bottoms, height));
    }

    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.RowList)]
    public void S21604_a_cell_is_never_wider_than_its_card_nor_higher_than_a_card_of_one_line(ItemStyle style)
    {
        var shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title], []);
        var cells = new ItemCells { Icon = new ItemIconCell(DesktopIconSize.Large, DesktopIconLayout.Beside) };
        foreach (var (width, height) in new[] { (120.0, 200.0), (200, 70), (240, 300), (600, 60) })
        {
            var box = ItemLayout.Lay(style, 9, width, height, WidgetGround.Card, shape, cells, Grid).Boxes[0];
            Assert.True(box.Width <= width && box.Height <= height, $"{box} in {width}x{height}");
        }
    }

    [Theory]
    [InlineData(10, "Add a task")]
    [InlineData(9, "Add")]
    [InlineData(2, "")]
    public void S20794_the_add_rows_words_are_never_cut(int letters, string said)
        => Assert.Equal(said, KitChecks.AddWords("Add a task", "Add", text => text.Length <= letters));

    [Fact]
    public void S20795_a_tables_titles_leave_to_its_row()
    {
        var shape = ItemShape.Of([ItemPart.Title, ItemPart.End], []);
        Assert.Equal(0, ItemLayout.Lay(ItemStyle.Table, 5, 300, 40, WidgetGround.Card, shape, ItemCells.Base, Grid, titles: true).Header);
        Assert.True(ItemLayout.Lay(ItemStyle.Table, 5, 300, 60, WidgetGround.Card, shape, ItemCells.Base, Grid, titles: true).Header > 0);
    }
}
