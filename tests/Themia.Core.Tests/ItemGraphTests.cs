using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17601] [S-17602] The item base's graphs: their sizes, their boxes and the chart each draws.</summary>
public sealed class ItemGraphTests
{
    private static readonly WidgetSizing Face = ItemLayout.Face(ItemShape.Device, 100, ItemLayout.ReadingWidth);

    [Fact]
    public void S17602_a_graph_behind_keeps_the_items_sizing_and_one_under_adds_a_plot()
    {
        Assert.Equal(Face, ItemGraphs.Sizing(Face, ItemGraphAt.Behind));

        var under = ItemGraphs.Sizing(Face, ItemGraphAt.Under);
        Assert.Equal((Face.Min.Width, Face.Natural.Width, Face.Max.Width), (under.Min.Width, under.Natural.Width, under.Max.Width));
        Assert.Equal((90.0, 120.0, 240.0), (under.Min.Height, under.Natural.Height, under.Max.Height));
        Assert.Equal(StretchRoom.Picture, under.Room);
        Assert.False(under.KeepsHeight);

        // Whole grid cells: a plot's least, natural and most.
        Assert.All(new[] { ItemGraphs.UnderLeast, ItemGraphs.UnderNatural, ItemGraphs.UnderMost }, h => Assert.Equal(0, h % 10));

        // Two items (the network's): the plot under both.
        var two = ItemGraphs.Sizing(ItemLayout.Face(ItemShape.Device, 100, ItemLayout.ReadingWidth, count: 2), ItemGraphAt.Under);
        Assert.Equal((150.0, 180.0), (two.Min.Height, two.Natural.Height));
    }

    [Fact]
    public void S17601_a_graphs_box_behind_is_its_items_row_and_under_the_room_past_the_rows()
    {
        Assert.Equal((0.0, 60.0), ItemGraphs.Plot(ItemGraphAt.Behind, 0, 1, 60, 60));
        Assert.Equal((0.0, 60.0), ItemGraphs.Plot(ItemGraphAt.Behind, 0, 2, 60, 120));
        Assert.Equal((60.0, 60.0), ItemGraphs.Plot(ItemGraphAt.Behind, 1, 2, 60, 120));

        // The last item's reaches the card's foot.
        Assert.Equal((60.0, 64.0), ItemGraphs.Plot(ItemGraphAt.Behind, 1, 2, 60, 124));

        Assert.Equal((60.0, 60.0), ItemGraphs.Plot(ItemGraphAt.Under, 0, 1, 60, 120));
        Assert.Equal((120.0, 180.0), ItemGraphs.Plot(ItemGraphAt.Under, 0, 2, 60, 300));

        // A card cut shorter than the rows has no plot, never a negative one.
        Assert.Equal((50.0, 0.0), ItemGraphs.Plot(ItemGraphAt.Under, 0, 1, 60, 50));
    }

    [Fact]
    public void S17601_a_graph_is_its_series_on_the_chart_newest_at_the_right_edge()
    {
        // Nothing yet, or one value: the plot at its baseline (WR-10), its range as stated.
        var empty = ItemGraphs.Model(ItemGraph.Empty, 300);
        Assert.Empty(empty.Series);
        Assert.Equal((0.0, 1.0), (empty.Low, empty.High));
        Assert.Empty(ItemGraphs.Model(new ItemGraph([0.5]), 300).Series);

        // A share on 0..1, the newest at the right edge, a history still filling its 60 slots standing at the right.
        var share = ItemGraphs.Model(new ItemGraph([0.2, 0.4, 0.6], Slots: 60, Added: 3), 300);
        Assert.Equal(ChartType.Area, share.Type);
        Assert.Equal([0.2, 0.4, 0.6], share.Series.Select(s => s.Value));
        Assert.Equal(300 - 1, share.Series[^1].X, 3);
        Assert.True(share.Series[0].X > 250, "three of sixty slots stand at the right end");

        // A gap is left out.
        Assert.Equal(2, ItemGraphs.Model(new ItemGraph([0.2, double.NaN, 0.6]), 300).Series.Count);
    }

    [Fact]
    public void S17601_a_graphs_scale_is_fixed_a_rates_peak_or_a_prices_own_range()
    {
        var rate = ItemGraphs.Model(new ItemGraph([10, 40, 20], [5, 60, 1], 0, 30, ItemGraphScale.Peak), 300);
        Assert.Equal((0.0, 60.0), (rate.Low, rate.High));
        Assert.Equal(3, rate.Second.Count);

        // The floor holds a quiet rate low.
        Assert.Equal(100, ItemGraphs.Model(new ItemGraph([1, 2, 3], null, 0, 100, ItemGraphScale.Peak), 300).High);

        var price = ItemGraphs.Model(new ItemGraph([101.5, 99, 104], Scale: ItemGraphScale.Values), 300);
        Assert.Equal((99.0, 104.0), (price.Low, price.High));

        var fixedShare = ItemGraphs.Model(new ItemGraph([0.1, 0.2]), 300);
        Assert.Equal((0.0, 1.0), (fixedShare.Low, fixedShare.High));
    }

    [Fact]
    public void S17601_a_span_longer_than_the_plots_slots_folds_its_rates_by_their_peak()
    {
        // 600 values on a plot of 100 DIPs: two DIPs a slot at least, so neighbours fold; a rate keeps its peak.
        var values = Enumerable.Range(0, 600).Select(i => i == 599 ? 1000.0 : 1.0).ToArray();
        var model = ItemGraphs.Model(new ItemGraph(values, null, 0, 1, ItemGraphScale.Peak, Slots: 600, Added: 600), 100);
        Assert.True(model.Series.Count <= 50, $"{model.Series.Count} slots on 100 DIPs");
        Assert.Equal(1000, model.Series.Max(s => s.Value));
    }
}
