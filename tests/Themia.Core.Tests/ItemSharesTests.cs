using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22700]..[S-22709] The list types that draw what an item measures (WR-193).</summary>
public sealed class ItemSharesTests
{
    public static TheoryData<ItemStyle> Styles => [ItemStyle.Cells, ItemStyle.Lines, ItemStyle.Standing, ItemStyle.Columns, ItemStyle.ChartRows, ItemStyle.ChartColumns];

    private static readonly ItemLead Icon = new("\uE962");

    private static Item Device(string name, int percent) => new("d", name)
    {
        Lead = Icon,
        Bar = new ItemBar(percent / 100.0),
        End = ItemEnd.Reading(percent.ToString(System.Globalization.CultureInfo.InvariantCulture), "%"),
        Facts = [new ItemFact("↓ 3.4 MB/s  ↑ 286 KB/s") { Uncut = true }, new ItemFact("↓ 3.4 MB/s")],
    };

    private static ItemRowLay Lay(Item item, ItemStyle style, double width, double height)
        => ItemShares.Lay(item, style, width, height, FamilySpace.InsetAt(width), FamilySpace.InsetAt(width), ListWalk.Measure, names: 100);

    [Fact]
    public void S22702_items_side_by_side_are_equally_wide_one_inset_from_the_card_and_their_boxes_touch()
    {
        foreach (var style in new[] { ItemStyle.Cells, ItemStyle.Columns, ItemStyle.ChartColumns })
        {
            for (var width = 110.0; width <= 800; width += 10)
            {
                var across = ItemShares.Fit(style, width, 5);
                Assert.InRange(across, 1, 5);
                var slots = Enumerable.Range(0, across).Select(i => ItemShares.Slot(style, i, across, width, 0, 1)).ToList();
                Assert.Equal((0.0, width), (slots[0].X, slots[^1].X + slots[^1].Width));
                Assert.Equal((FamilySpace.InsetAt(width), FamilySpace.InsetAt(width)), (slots[0].Start, Math.Round(slots[^1].End, 6)));
                Assert.All(slots, s => Assert.Equal(slots[0].Width - slots[0].Start - slots[0].End, s.Width - s.Start - s.End, 6));
                Assert.All(slots.Zip(slots.Skip(1)), p => Assert.Equal(p.First.X + p.First.Width, p.Second.X, 6));
            }
        }

        // On every scale of a display the boxes touch to the pixel.
        foreach (var (style, raster) in from s in new[] { ItemStyle.Cells, ItemStyle.Columns } from r in new[] { 1, 1.25, 1.5, 1.75, 2, 2.5 } select (s, r))
        {
            for (var width = 100.0; width <= 800; width += 10)
            {
                for (var across = 2; across <= ItemShares.Fit(style, width, 12); across++)
                {
                    var slots = Enumerable.Range(0, across).Select(i => ItemShares.Slot(style, i, across, width, 0, raster)).ToList();
                    Assert.All(slots.Zip(slots.Skip(1)), p => Assert.Equal(p.First.X + p.First.Width, p.Second.X, 6));
                }
            }
        }

        Assert.Equal((2, 3), (ItemShares.Fit(ItemStyle.Cells, 200, 6), ItemShares.Fit(ItemStyle.Cells, 300, 6)));
        Assert.Equal((4, 6), (ItemShares.Fit(ItemStyle.Columns, 200, 6), ItemShares.Fit(ItemStyle.Columns, 300, 6)));
    }

    /// <summary>Before, "Surface Slim Pen 2" in a card 399 or 400 wide at 150 % was measured and arranged in turns until the layout failed.</summary>
    [Fact]
    public void S22716_an_item_is_measured_in_the_box_it_was_arranged_in_where_only_the_rounding_differs()
    {
        Assert.True(ItemShares.Settled(102, 70, 102.66666412353516, 70));
        Assert.True(ItemShares.Settled(110, 70, 111.33333587646484, 70)); // cut by two panels, a pixel each
        Assert.False(ItemShares.Settled(102, 70, 0, 0));
        Assert.False(ItemShares.Settled(102, 70, 112, 70));
        Assert.False(ItemShares.Settled(102, 70, 102, 60));
    }

    /// <summary>An item out of its list's box is measured in none: a bar less than nothing high threw in the layout.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void S22703_in_no_room_at_all_no_part_is_less_than_nothing(ItemStyle style)
    {
        foreach (var width in new[] { 0.0, 3, 20, 60, 300 })
        {
            for (var height = 0.0; height <= 60; height++)
            {
                var lay = Lay(Device("Keychron K3", 46), style, width, height);
                Assert.All(lay.Pieces.Select(p => p.Box).Concat(new[] { lay.Lead, lay.Bar, lay.Plot }.OfType<GraphBox>()), b => Assert.True(b.Width >= 0 && b.Height >= 0, $"{style} {width}x{height}: {b}"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S22703_no_part_lies_over_another_or_leaves_the_item(ItemStyle style)
    {
        foreach (var percent in new[] { 3, 46, 100 })
        {
            foreach (var name in new[] { "K", "Xbox Wireless Controller of the living room" })
            {
                for (var width = style == ItemStyle.Columns ? 60.0 : ItemShares.Shares(style) ? 106 : 160; width <= 800; width += 10)
                {
                    foreach (var height in ItemShares.Tall(style) is > 0 and var tall ? new[] { tall } : [64, 100, 200])
                    {
                        var lay = Lay(Device(name, percent), style, width, height);
                        var boxes = lay.Pieces.Select(p => p.Box).Concat(new[] { lay.Lead, lay.Bar, lay.Plot }.OfType<GraphBox>()).Where(b => b.Width > 1 && b.Height > 0).ToList();
                        Assert.All(boxes, b => Assert.True(b.X >= 0 && b.Y >= -0.01 && b.X + b.Width <= width + 1.01 && b.Y + b.Height <= height + 0.01, $"{style} {width}x{height} {name} {percent}: {b} leaves it"));
                        for (var i = 0; i < boxes.Count; i++)
                        {
                            for (var j = i + 1; j < boxes.Count; j++)
                            {
                                var (a, b) = (boxes[i], boxes[j]);
                                var over = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X) > 1.01 && Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y) > 1.01;
                                Assert.False(over, $"{style} {width}x{height} {name} {percent}: {a} over {b}");
                            }
                        }
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S22703_WR189_another_figure_moves_neither_the_name_nor_the_bar(ItemStyle style)
    {
        for (var width = 160.0; width <= 800; width += 10)
        {
            string Still(int percent)
            {
                var lay = Lay(Device("Keychron K3", percent), style, width, ItemShares.Tall(style) is > 0 and var tall ? tall : 100);
                return string.Join(" ", lay.Pieces.Where(p => p.At == ItemPieceAt.Name).Select(p => p.Box)) + lay.Bar + lay.Plot;
            }

            Assert.Equal(Still(18), Still(64));
            Assert.Equal(Still(64), Still(100));
        }
    }

    [Fact]
    public void S22704_the_bars_are_thick_and_a_column_is_as_high_as_the_card()
    {
        Assert.Equal(ItemShares.CellBar, Lay(Device("K", 46), ItemStyle.Cells, 120, 70).Bar!.Value.Height);
        Assert.Equal(ItemShares.LineBar, Lay(Device("K", 46), ItemStyle.Lines, 300, 28).Bar!.Value.Height);
        Assert.Equal(ItemShares.StandBar, Lay(Device("K", 46), ItemStyle.Standing, 300, 44).Bar!.Value.Width);
        Assert.True(Lay(Device("K", 46), ItemStyle.Columns, 60, 200).Bar!.Value.Height > 140);

        // A narrow line has no room for a bar worth the name.
        Assert.Null(Lay(Device("K", 46), ItemStyle.Lines, 200, 28).Bar);
    }

    [Fact]
    public void S22705_a_graph_inside_an_item_reaches_its_boxs_sides()
    {
        double[] values = [.. Enumerable.Range(1, 60).Select(v => (double)v)];
        var graph = new ItemGraph(values, Slots: 60, Added: 60, Scale: ItemGraphScale.Peak, Type: ChartType.Bars);
        double First(ItemGraph g) => ItemGraphs.Model(g, 126).Series[0].X;
        Assert.True(First(graph with { Flush = true }) < First(graph));
    }

    [Fact]
    public void S22709_the_bar_that_fills_from_below_is_the_bar_styles_box_measured_upwards()
    {
        var facts = new MeterFacts("Keychron K3", new MeterWord("46", "%")) { Share = 0.46 };
        MeterArch Arch(MeterStyle style) => Assert.Single(MeterLayout.Fit(facts, new MeterRoom(300, 230, 30, Style: style), static (t, _) => t.Length * 7).Parts.OfType<MeterArch>());
        var (bar, rise) = (Arch(MeterStyle.Bar), Arch(MeterStyle.Rise));
        Assert.Equal((bar.Box, false, true), (rise.Box, bar.Upright, rise.Upright));
        Assert.Equal((bar.Box.Width, bar.Box.Height), (MeterArches.Length(bar), MeterArches.Length(rise)));
    }
}
