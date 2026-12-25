using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21615] Lists whose items stand under headings and have quiet lines between them.</summary>
public class ItemStackTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    /// <summary>Three groups: two items, three with a quiet line after the second, one.</summary>
    private static readonly Item[] Items =
    [
        new("a", "a") { Heading = new ItemHeading("Today") }, new("b", "b"),
        new("c", "c") { Heading = new ItemHeading("Tomorrow", "Thu, Dec 24", "3 events") }, new("d", "d") { After = "45m free" }, new("e", "e"),
        new("f", "f") { Heading = new ItemHeading("Friday") },
    ];

    private static ItemLay Lay(double width, double height, int first = 0, ItemStyle style = ItemStyle.DenseList, bool titles = false)
        => ItemLayout.Grouped(style, Items, width, height, WidgetGround.Card, ItemShape.Device, Grid, first, titles);

    [Fact]
    public void S21615_a_headings_date_and_its_end_stand_whole_or_not_at_all_the_end_leaving_first()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.54 : 0.5)), step => step.LineHeight * 0.75);
        foreach (var heading in new[] { new ItemHeading("Wednesday", "Wednesday, September 30", "12 events · 11h 15m"), new ItemHeading("Tomorrow", "Thu, Dec 24", "3 events"), new ItemHeading("Outlook", End: "4"), new ItemHeading("Outlook", End: "4") { Lead = new ItemLead("", Key: "mail") } })
        {
            var (lead, unit, end) = (false, false, false);
            for (var room = 76.0; room <= 376; room++)
            {
                var says = heading.Says(room, measure);

                // Once there it stays as the card grows; the end never without the date; what stands fits beside the words.
                Assert.False((lead && !says.Lead) || (unit && !says.Unit) || (end && !says.End));
                Assert.True(!says.End || says.Unit || heading.Unit.Length == 0);
                var needs = (says.Lead ? 24 : 0) + measure.Wide(heading.Text, FamilyType.BodyStrong) + (says.Unit ? measure.Wide(heading.Behind, FamilyType.Caption) : 0) + (says.End ? 12 + measure.Wide(heading.End, FamilyType.Caption) : 0);
                Assert.True((!says.Unit && !says.End) || needs <= room);

                // An icon from 160 wide, 136 inside the insets, as the items' own.
                Assert.Equal(heading.Lead is not null && room >= 136, says.Lead);
                (lead, unit, end) = says;
            }

            Assert.True(end);
        }
    }

    [Fact]
    public void S23341_the_line_of_now_stands_over_its_item_and_leaves_a_card_that_has_no_room_for_both()
    {
        Item[] items = [new("a", "a"), new("b", "b") { After = "1h free" }, new("c", "c") { Now = "10:42 AM" }, new("d", "d")];
        var lay = ItemLayout.Grouped(ItemStyle.DenseList, items, 300, 1000, WidgetGround.Card, ItemShape.Device, Grid);
        Assert.Equal([(ItemStackKind.Quiet, 1, 80.0, 20.0), (ItemStackKind.Now, 2, 100.0, 20.0)], lay.Between.Select(l => (l.Kind, l.Index, l.Y, l.Height)));
        Assert.Equal([0, 40, 120, 160], lay.Boxes.Select(b => b.Y));

        var stack = lay.Stack!;
        Assert.Equal(ItemStackKind.Now, stack.Lines[stack.TopOf(2, viewport: 60)].Kind);
        Assert.Equal(stack.LineOf(2), stack.TopOf(2, viewport: 59));
        Assert.True(ItemStack.Needed([new("c", "c") { Now = "10:42 AM" }]));
    }

    [Fact]
    public void S21615_a_heading_is_30_a_quiet_line_20_and_every_item_the_lists_one_height()
    {
        var lay = Lay(300, 1000);
        Assert.Equal([30, 30, 20, 30], lay.Between.Select(l => l.Height));
        Assert.All(lay.Boxes, b => Assert.Equal(40, b.Height));

        // They touch, in order.
        var edges = lay.Boxes.Select(b => (b.Y, b.Height)).Concat(lay.Between.Select(l => (l.Y, l.Height))).OrderBy(e => e.Y).ToList();
        Assert.Equal(0, edges[0].Y);
        for (var i = 1; i < edges.Count; i++)
        {
            Assert.Equal(edges[i - 1].Y + edges[i - 1].Height, edges[i].Y);
        }

        Assert.Equal(0, lay.LastFirst);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void S21615_every_turn_shows_more_until_the_last_item_stands_whole_at_the_foot(double raster)
    {
        for (var height = 60; height <= 340; height += 10)
        {
            var grid = Grid with { Scale = raster };
            var last = ItemLayout.Grouped(ItemStyle.DenseList, Items, 300, height, WidgetGround.Card, ItemShape.Device, grid, 99);
            Assert.Equal(last.LastFirst, last.First);
            Assert.Equal(Items.Length - 1, last.Boxes[^1].Index);
            Assert.True(last.Boxes[^1].Bottom <= height + 0.51, $"{height}: {last.Boxes[^1].Bottom}");
        }
    }

    [Fact]
    public void S21615_an_item_revealed_stands_whole_and_from_over_it_with_its_heading()
    {
        for (var height = 80; height <= 200; height += 10)
        {
            for (var from = 0; from <= Lay(300, height).LastFirst; from++)
            {
                for (var index = 0; index < Items.Length; index++)
                {
                    var stack = Lay(300, height).Stack!;
                    var lay = Lay(300, height, stack.Reveal(index, from, height));
                    var box = Assert.Single(lay.Boxes, b => b.Index == index);
                    Assert.True(box.Bottom <= height, $"{height} from {from} to {index}");
                }
            }
        }

        // Up to the first of a group: its heading comes with it.
        Assert.Equal(0, Lay(300, 100).Stack!.Reveal(0, 5, 100));
        Assert.Equal(ItemStackKind.Heading, Lay(300, 100, Lay(300, 100).Stack!.Reveal(2, 9, 100)).Between[0].Kind);
    }

    [Fact]
    public void S21615_in_columns_a_heading_spans_the_card_and_begins_a_line()
    {
        var lay = Lay(600, 1000);
        Assert.Equal(2, lay.Columns);
        Assert.Equal(lay.Boxes[0].Y, lay.Boxes[1].Y);
        Assert.Equal(lay.Boxes[2].Y, lay.Boxes[3].Y);
        Assert.True(lay.Boxes[4].Y > lay.Boxes[3].Bottom);

        // Down keeps the column, or the line's last; a heading is passed over.
        Assert.Equal(3, lay.Stack!.Beside(1, 1));
        Assert.Equal(4, lay.Stack.Beside(3, 1));
        Assert.Equal(5, lay.Stack.Beside(4, 1));
        Assert.Equal(5, lay.Stack.Beside(5, 1));
        Assert.Equal(0, lay.Stack.Beside(2, -1));
    }

    [Fact]
    public void S21615_no_heading_stands_alone_at_the_foot()
        => Assert.Equal("Today", Items[Assert.Single(Lay(300, 140).Between).Index].Heading!.Text);

    [Fact]
    public void S21615_a_tables_rows_stand_whole_under_their_headings()
    {
        var lay = Lay(300, 130, style: ItemStyle.Table, titles: true);
        Assert.Equal(30, lay.Header);
        Assert.Equal([60.0, 90.0], lay.Boxes.Select(b => b.Y));
    }

    [Fact]
    public void S21619_a_control_row_is_an_item_30_tall_alone_on_its_line_in_every_size()
    {
        Item[] items = [new("a", "a"), new("b", "b"), new("c", "c"), Item.ControlRow("more", "1 more"), new("d", "d")];
        Assert.True(ItemStack.Needed(items));
        foreach (var (style, tall) in new[] { (ItemStyle.ColumnList, 30.0), (ItemStyle.DenseList, 40), (ItemStyle.List, 60) })
        {
            var lay = ItemLayout.Grouped(style, items, 600, 1000, WidgetGround.Card, ItemShape.Device, Grid);
            Assert.Equal([tall, tall, tall, 30, tall], lay.Boxes.Select(b => b.Height));
            Assert.Equal((0.0, 600.0, 2 * tall), (lay.Boxes[3].X, lay.Boxes[3].Width, lay.Boxes[3].Y));

            // The arrows reach it as any item, and go past it.
            Assert.Equal(3, lay.Stack!.Beside(2, 1));
            Assert.Equal(4, lay.Stack.Beside(3, 1));
            Assert.Equal(3, lay.Stack.Beside(4, -1));
        }

        // Its words start where the items' texts do, one line whatever the size.
        var more = ItemRows.Lay(items[3], items[3].Lines!, ItemDensity.Compact, 300, 30, new ItemMeasure((t, s) => Math.Ceiling(t.Length * s.FontSize * 0.5), s => s.LineHeight * 0.75), from: 52);
        Assert.Equal((52.0, 5.0), (Assert.Single(more.Pieces).Box.X, more.Pieces[0].Box.Y));
    }

    [Fact]
    public void S21615_no_divider_stands_right_under_a_heading()
    {
        var lay = Lay(300, 1000);
        Assert.Equal([1, 3], lay.Boxes.Where(b => RowDividers.Over(b, lay, WidgetGround.Card)).Select(b => b.Index));
    }
}
