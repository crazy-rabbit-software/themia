using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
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
    [InlineData(ItemStyle.Table)]
    public void S20795_cells_and_table_rows_stand_whole(ItemStyle style)
    {
        var shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.End], []);
        for (var side = 120.0; side < 420; side += 7)
        {
            var lay = ItemLayout.Lay(style, 40, side, side, WidgetGround.Card, shape, ItemCells.Base with { AcrossWidth = 60 }, Grid);
            Assert.All(lay.Boxes, b => Assert.True(
                style == ItemStyle.RowList ? b.X + b.Width <= side + (Grid.Pitch * ItemGrid.Slack) + 1 : b.Y + b.Height <= side + (Grid.Pitch * ItemGrid.Slack) + 1));
        }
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
        double[] bottoms = [30, 60, 90, 120];
        Assert.Equal(height is 100 or 92 or 68 ? Math.Floor(height / 30) * 30 : height, KitChecks.ViewEnd(bottoms, height));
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

    [Fact]
    public void S20793_the_next_task_is_a_due_one_first()
    {
        var today = new DateOnly(2026, 9, 1);
        TaskItem[] tasks = [new("a", "l", "Done", true), new("b", "l", "Some day", false), new("c", "l", "Today", false, DueRaw: "2026-09-01")];
        Assert.Equal("c", TaskRules.Next(tasks, today, TimeZoneInfo.Utc)?.Id);
        Assert.Equal("b", TaskRules.Next(tasks[..2], today, TimeZoneInfo.Utc)?.Id);
        Assert.Null(TaskRules.Next(tasks[..1], today, TimeZoneInfo.Utc));
    }
}
