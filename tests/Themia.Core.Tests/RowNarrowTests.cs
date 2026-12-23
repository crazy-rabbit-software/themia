using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20794] [S-20795] What a list keeps in a narrow or low card: its rows' parts, a table's columns, whole cells only.</summary>
public sealed class RowNarrowTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    /// <summary>A mail row, a process row (a value over its bar) and a mixer row (a slider, a button).</summary>
    private static readonly RowWidths Mail = new(24, 40, 40);

    private static readonly RowWidths Process = new(36, 72, 48);

    private static readonly RowWidths Channel = new(36, 40, 40, Controls: 36, Slider: 80);

    [Theory]
    [InlineData(300, RowKeep.All)]
    [InlineData(136, RowKeep.All)]
    [InlineData(134, RowKeep.Name)]
    [InlineData(96, RowKeep.Name)]
    [InlineData(94, RowKeep.Mark)]
    [InlineData(20, RowKeep.Mark)]
    public void S20794_the_end_leaves_then_the_name(double width, RowKeep keep) => Assert.Equal(keep, RowNarrow.Fit(width, Mail));

    [Theory]
    [InlineData(180, RowKeep.All)]
    [InlineData(160, RowKeep.Slim)]
    [InlineData(120, RowKeep.Name)]
    [InlineData(60, RowKeep.Mark)]
    public void S20794_a_values_bar_leaves_before_the_value(double width, RowKeep keep) => Assert.Equal(keep, RowNarrow.Fit(width, Process));

    [Theory]
    [InlineData(300, RowKeep.All)]
    [InlineData(200, RowKeep.Slim)]
    [InlineData(170, RowKeep.Plain)]
    [InlineData(120, RowKeep.Name)]
    public void S20794_the_slider_leaves_then_the_buttons(double width, RowKeep keep) => Assert.Equal(keep, RowNarrow.Fit(width, Channel));

    [Fact]
    public void S20794_growing_never_takes_away()
    {
        foreach (var row in new[] { Mail, Process, Channel, new RowWidths(0, 40, 40), new RowWidths(16, 0, 0) })
        {
            var last = RowKeep.Mark;
            for (var width = 20.0; width <= 400; width++)
            {
                var keep = RowNarrow.Fit(width, row);
                Assert.True(keep <= last, $"{row} at {width}");
                last = keep;
            }
        }
    }

    [Fact]
    public void S20794_without_a_lead_the_name_is_the_last() => Assert.Equal(RowKeep.Name, RowNarrow.Fit(20, new RowWidths(0, 60, 60)));

    private static readonly (ItemPart, double)[] Full =
        [(ItemPart.Lead, 0), (ItemPart.Title, 80), (ItemPart.Subtitle, 90), (ItemPart.Bar, 0), (ItemPart.End, 50), (ItemPart.Note, 60)];

    private static ItemPart[] Kept(double inner, bool even = false) => [.. ItemTable.Kept(Full, inner, even).Select(p => p.Part)];

    [Fact]
    public void S20795_a_table_drops_its_columns_in_one_order()
    {
        Assert.Equal(6, Kept(400).Length);
        Assert.DoesNotContain(ItemPart.Note, Kept(230));
        Assert.Equal([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End], Kept(200));
        Assert.Equal([ItemPart.Lead, ItemPart.Title, ItemPart.End], Kept(130));
        Assert.Equal([ItemPart.Lead, ItemPart.Title], Kept(80));
        Assert.Equal([ItemPart.Lead], Kept(16));
        // Even shares of 136 are too narrow for a wide end: the name and the end stay, fitted.
        (ItemPart, double)[] device = [(ItemPart.Lead, 0), (ItemPart.Title, 100), (ItemPart.Subtitle, 60), (ItemPart.End, 58)];
        Assert.Equal([ItemPart.Lead, ItemPart.Title, ItemPart.End], ItemTable.Fit(device, 136, even: true).Select(c => c.Part));
        Assert.Equal([new ItemColumn(ItemPart.Lead, 10, 16)], ItemTable.Columns([(ItemPart.Lead, 0)], 36, even: true));
        var last = 0;
        for (var inner = 16.0; inner < 500; inner++)
        {
            foreach (var even in new[] { false, true })
            {
                Assert.NotEmpty(Kept(inner, even: even));
            }

            var now = Kept(inner).Length;
            Assert.True(now >= last);
            last = now;
        }
    }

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
