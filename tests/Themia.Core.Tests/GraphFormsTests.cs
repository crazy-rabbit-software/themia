using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20740] [S-20741] How an item and its graph share a card, from the least size to the largest and at every shape.</summary>
public sealed class GraphFormsTests
{
    private static readonly RowParts Cpu = new()
    {
        Lead = 36, Glyph = 28, Title = 30, Subtitle = 95, End = 47, EndHeight = 24, EndText = 16, Reading = true, Number = 28, Bar = 60, Line = 36,
    };

    /// <summary>Held shares: a long value with its price and change in its line.</summary>
    private static readonly RowParts Stock = Cpu with { Bar = 0, Title = 37, Subtitle = 90, End = 98, Number = 66 };

    /// <summary>A name longer than the card, an arrow, no second line.</summary>
    private static readonly RowParts Long = Cpu with { Bar = 0, Title = 260, Subtitle = 0, End = 80, Arrow = 24, Number = 20 };

    /// <summary>Two rates in the second line.</summary>
    private static readonly RowParts Network = Cpu with { Bar = 0, Title = 52, Subtitle = 190, End = 80, Number = 30 };

    public static TheoryData<string> Kinds => ["cpu", "stock", "network", "long"];

    private static RowParts Of(string kind) => kind switch { "cpu" => Cpu, "stock" => Stock, "network" => Network, _ => Long };

    private static readonly double[] Lengths = [20, 30, 40, 50, 60, 70, 80, 100, 110, 120, 160, 200, 240, 300, 400, 600, 800, 1600, 3840];

    private static int Detail(RowParts parts, GraphFit fit) => RowForms.Need(parts, RowForms.Fit(parts, fit.Item.Width, fit.Item.Height).Form)!.Value.Detail;

    [Fact]
    public void S20740_at_the_natural_size_the_item_is_the_row_it_is_alone_and_the_plot_the_rest()
    {
        var under = GraphForms.Fit(Cpu, ItemGraphAt.Under, 300, 120);
        Assert.Equal(new GraphFit(GraphForm.Under, new(0, 0, 300, 60), new(0, 60, 300, 60)), under);
        Assert.Equal((RowForm.Full, 1.0), (RowForms.Fit(Cpu, 300, 60).Form, RowForms.Fit(Cpu, 300, 60).Scale));

        var card = new GraphBox(0, 0, 300, 60);
        Assert.Equal(new GraphFit(GraphForm.Behind, card, card), GraphForms.Fit(Cpu, ItemGraphAt.Behind, 300, 60));
    }

    [Theory]
    [InlineData(20, 20, GraphForm.Alone)]
    [InlineData(200, 20, GraphForm.Alone)]
    [InlineData(600, 20, GraphForm.Beside)]
    [InlineData(240, 60, GraphForm.Alone)]
    [InlineData(300, 60, GraphForm.Alone)]
    [InlineData(400, 60, GraphForm.Beside)]
    [InlineData(270, 70, GraphForm.Under)]
    [InlineData(20, 80, GraphForm.Under)]
    [InlineData(30, 400, GraphForm.Under)]
    [InlineData(344, 120, GraphForm.Under)]
    [InlineData(800, 200, GraphForm.Beside)]
    [InlineData(800, 800, GraphForm.Under)]
    public void S20740_a_plot_stands_under_its_item_beside_it_in_a_flat_card_and_nowhere_too_small_to_read(double width, double height, GraphForm form)
        => Assert.Equal(form, GraphForms.Fit(Cpu, ItemGraphAt.Under, width, height).Form);

    [Theory]
    [InlineData(20, 20, false)]
    [InlineData(80, 20, false)]
    [InlineData(600, 20, true)]
    [InlineData(20, 80, true)]
    [InlineData(60, 60, true)]
    [InlineData(800, 800, true)]
    public void S20740_a_plot_behind_leaves_the_least_cards_to_the_figure(double width, double height, bool plot)
        => Assert.Equal(plot ? GraphForm.Behind : GraphForm.Alone, GraphForms.Fit(Cpu, ItemGraphAt.Behind, width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20740_the_two_boxes_fill_the_card_the_plot_never_under_its_least_nor_the_smaller_half_of_a_large_card(string kind)
    {
        var parts = Of(kind);
        foreach (var width in Lengths)
        {
            foreach (var height in Lengths)
            {
                var (form, item, plot) = GraphForms.Fit(parts, ItemGraphAt.Under, width, height);
                var at = $"{width}x{height} {form} {item} {plot}";
                Assert.True(item.X == 0 && item.Width <= width && item.Height <= height, at);
                switch (form)
                {
                    case GraphForm.Under:
                        Assert.True(plot.Height >= GraphForms.PlotLeast && plot.Width == width, at);
                        Assert.Equal(height, item.Height + plot.Height, 6);
                        Assert.True(item.Y == 0 && (height < 120 || plot.Height >= item.Height), at);
                        break;
                    case GraphForm.Beside:
                        Assert.True(plot.Width >= (width >= 600 ? width * 0.4 : GraphForms.PlotLeastWide) && plot.Height == height, at);
                        Assert.Equal(width, item.Width + plot.Width, 6);
                        break;
                    default:
                        Assert.Equal((width, height), (item.Width, item.Height));
                        break;
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20740_a_larger_card_never_loses_its_plot_nor_a_part_of_its_item(string kind)
    {
        var parts = Of(kind);
        foreach (var at in new[] { ItemGraphAt.Under, ItemGraphAt.Behind })
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 400; height += 10)
                {
                    var small = GraphForms.Fit(parts, at, width, height);
                    foreach (var large in new[] { GraphForms.Fit(parts, at, width + 10, height), GraphForms.Fit(parts, at, width, height + 10) })
                    {
                        Assert.True(small.Form == GraphForm.Alone || large.Form != GraphForm.Alone, $"{width}x{height} {at}: {small} {large}");
                        Assert.True(Detail(parts, large) >= Detail(parts, small), $"{width}x{height} {at}: {small} {large}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(240, 120)]
    [InlineData(300, 100)]
    [InlineData(300, 120)]
    [InlineData(400, 200)]
    [InlineData(400, 400)]
    [InlineData(800, 800)]
    [InlineData(1600, 1600)]
    public void S20743_heads_in_boxes_of_one_size_are_of_one_size_and_never_a_headline(double width, double height)
    {
        foreach (var at in new[] { ItemGraphAt.Under, ItemGraphAt.Behind })
        {
            var heads = new[] { Cpu, Stock, Network }.Select(p => (Parts: p, GraphForms.Fit(p, at, width, height).Item)).ToList();
            Assert.Single(heads.Select(h => h.Item).Distinct());
            var fits = heads.Select(h => RowForms.Fit(h.Parts, h.Item.Width, h.Item.Height)).ToList();
            Assert.All(fits, f => Assert.Equal(RowForm.Full, f.Form));
            Assert.Single(fits.Select(f => Math.Round(f.Scale, 3)).Distinct());
            Assert.InRange(fits[0].Scale, 1, GraphForms.ItemMost);
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20743_a_wider_card_never_writes_smaller_over_its_plot(string kind)
    {
        var parts = Of(kind);
        foreach (var height in new double[] { 100, 120, 200, 300, 400 })
        {
            var last = 0.0;
            for (var width = 240.0; width <= 1600; width += 10)
            {
                var fit = GraphForms.Fit(parts, ItemGraphAt.Under, width, height);
                var row = RowForms.Fit(parts, fit.Item.Width, fit.Item.Height);
                if (!row.Across)
                {
                    continue;
                }

                Assert.True(row.Scale >= last - 0.001, $"{width}x{height}: {row} after {last}");
                last = row.Scale;
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20743_a_card_growing_in_its_shape_never_goes_from_row_to_stack_to_row(string kind)
    {
        var parts = Of(kind);
        foreach (var at in new[] { ItemGraphAt.Under, ItemGraphAt.Behind })
        {
            foreach (var shape in new[] { 0.25, 0.5, 1, 1.5, 2, 3, 4 })
            {
                var stacked = false;
                var turned = false;
                var rowed = false;
                for (var height = 20.0; height <= 800; height += 10)
                {
                    var fit = GraphForms.Fit(parts, at, height * shape, height);
                    var row = RowForms.Fit(parts, fit.Item.Width, fit.Item.Height);
                    if (row.Form == RowForm.Full)
                    {
                        turned |= rowed && stacked;
                        (rowed, stacked) = (true, false);
                    }
                    else if (row.Stacked)
                    {
                        stacked = true;
                    }
                }

                Assert.False(turned, $"{kind} {at} {shape}");
            }
        }
    }

    [Fact]
    public void S20741_columns_keep_a_gap_on_a_narrow_plot()
    {
        double[] minute = [.. Enumerable.Range(0, 60).Select(i => i / 60.0)];
        var narrow = ItemGraphs.Model(new ItemGraph(minute, Slots: 60, Added: 60, Type: ChartType.Bars), 120);
        Assert.InRange(narrow.Series.Count, 20, 30);
        Assert.True(ChartPlot.ColumnWidth(narrow, 120) <= 120.0 / narrow.Slots * 0.6 + 0.001);
        Assert.Equal(60, ItemGraphs.Model(new ItemGraph(minute, Slots: 60, Added: 60), 120).Series.Count);

        // A new card's columns are what they were.
        Assert.Equal(60, ItemGraphs.Model(new ItemGraph(minute, Slots: 60, Added: 60, Type: ChartType.Bars), 300).Series.Count);
    }
}
