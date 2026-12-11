using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-17603] The readings' three item styles (owner, 2026-12-08: "i want a graph there as well. one design should be the graph
/// behind the widget and one design should be the graph underneath."; WR-18: "a widget should not change its layout with its
/// size"): Value, Graph behind and Graph below draw the same item rows, of the same size, at the card's top; behind them the
/// card is the item's own, under them a plot of 30 to 180 takes what the card has past the rows.
/// </summary>
public sealed class ReadingGraphStylesTests
{
    public static TheoryData<string, int> Kinds() => new() { { "cpu", 1 }, { "gpu", 1 }, { "memory", 1 }, { "disk", 1 }, { "diskRead", 1 }, { "diskWrite", 1 }, { "ping", 1 }, { "network", 1 }, { "networkDownload", 1 }, { "networkUpload", 1 } };

    private static (WidgetConfig Config, WidgetSizing Sizing) Styled(WidgetDescriptor kind, string name)
    {
        var config = kind.CreateDefault();
        var styled = (IStyled)config;
        styled.StyleValue = styled.Styles.Single(s => s.Name == name).Value;
        return (config, kind.Sizing(config));
    }

    /// <summary>[S-17702] The Stocks widget in each subject (its presets), one item: a stock and an exchange rate.</summary>
    public static TheoryData<string> Markets() => ["stock/stock", "stock/exchangeRate"];

    [Theory]
    [MemberData(nameof(Markets))]
    public void S17702_a_stock_and_a_rate_draw_the_readings_three_styles_as_memory_does(string key)
    {
        // Owner, 2026-12-08: "same graph design should be done for the stocks and exchange rates widget"; "in the end the stock
        // widget is just a base design with a different datasource": the same styles, sizes and plot as Memory's, to the DIP.
        Assert.True(WidgetPick.TryParse(key, out var pick));
        var memory = ModuleCatalog.Of(new WidgetId("memory"));
        var styles = ((IStyled)pick.CreateConfig()).Styles;
        // [S-18686] Memory's Value is the stock's Row, its choice of the item alone in the row item beside Thin row and Tile.
        Assert.Equal(["row", "thinRow", "tile", "graphBehind", "graphBelow"], styles.Select(s => s.Name));
        Assert.Equal(["Row", "Thin row", "Tile", "Graph behind", "Graph below"], styles.Select(s => s.Label.Text()));
        Assert.Equal(0, ((IStyled)pick.CreateConfig()).StyleValue);

        foreach (var (name, memorys) in new[] { ("row", "number"), ("graphBehind", "graphBehind"), ("graphBelow", "graphBelow") })
        {
            var config = pick.CreateConfig();
            var styled = (IStyled)config;
            styled.StyleValue = styled.Styles.Single(s => s.Name == name).Value;
            var sizing = pick.Descriptor.Sizing(config);
            var (_, reading) = Styled(memory, memorys);
            Assert.Equal((reading.Natural, reading.Room, reading.KeepsHeight), (sizing.Natural, sizing.Room, sizing.KeepsHeight));
            Assert.Equal((reading.Min.Height, reading.Max.Height), (sizing.Min.Height, sizing.Max.Height));

            // At its least, its natural and its most the item stands at the card's top at its one size (60); only the plot follows.
            foreach (var height in new[] { sizing.Min.Height, sizing.Natural.Height, sizing.Max.Height })
            {
                Assert.Equal((60.0, height - 60), ItemGraphs.Plot(ItemGraphAt.Under, 0, 1, 60, height));
                Assert.Equal((0.0, height), ItemGraphs.Plot(ItemGraphAt.Behind, 0, 1, 60, height));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S17603_a_readings_three_styles_draw_the_same_items_at_every_size(string id, int items)
    {
        var kind = ModuleCatalog.Of(new WidgetId(id));
        var styles = ((IStyled)kind.CreateDefault()).Styles;
        Assert.Equal(["number", "graphBehind", "graphBelow"], styles.Take(3).Select(s => s.Name));
        Assert.Equal(0, ((IStyled)kind.CreateDefault()).StyleValue);
        Assert.Equal(["Value", "Graph behind", "Graph below"], styles.Take(3).Select(s => s.Label.Text()));

        var (_, value) = Styled(kind, "number");
        var (_, behind) = Styled(kind, "graphBehind");
        var (_, below) = Styled(kind, "graphBelow");
        var rows = items * 60.0;

        // The item face: rows of 60, as tall as they are; behind them the same card.
        Assert.Equal((rows, rows), (value.Min.Height, value.Natural.Height));
        Assert.Equal((value.Min, value.Natural), (behind.Min, behind.Natural));

        // Under them a plot of 30, 60 (a new card), the widths the item's.
        Assert.Equal((value.Min.Width, value.Natural.Width), (below.Min.Width, below.Natural.Width));
        Assert.Equal((rows + 30, rows + 60), (below.Min.Height, below.Natural.Height));

        // At its least, its natural and its most the rows stand at the card's top at their one size, and the plot (behind:
        // each row's own box; under: the room past them) is all that follows the card.
        foreach (var height in new[] { below.Min.Height, below.Natural.Height, rows + ItemGraphs.UnderMost })
        {
            Assert.Equal((rows, height - rows), ItemGraphs.Plot(ItemGraphAt.Under, 0, items, 60, height));
        }

        for (var i = 0; i < items; i++)
        {
            Assert.Equal((i * 60.0, 60.0), ItemGraphs.Plot(ItemGraphAt.Behind, i, items, 60, rows));
        }
    }

    /// <summary>[S-17720] Every widget on the item base's graph: the readings and the Stocks widget.</summary>
    public static TheoryData<string> Graphed() => ["cpu", "gpu", "memory", "disk", "diskRead", "diskWrite", "ping", "network", "networkDownload", "networkUpload", "stock"];

    [Theory]
    [MemberData(nameof(Graphed))]
    public void S17720_a_graphed_item_offers_the_four_graph_types_the_filled_area_first_and_no_detail(string kind)
    {
        // Owner, 2026-12-08: "there should also be different graph types for the graph versions of the base widget. like bar
        // graph, candlestick, filled area and the line one."
        var descriptor = ModuleCatalog.Of(new WidgetId(kind));
        var config = descriptor.CreateDefault();
        var looks = Assert.IsAssignableFrom<IChartLooks>(config);
        Assert.Equal([ChartType.Area, ChartType.Line, ChartType.Bars, ChartType.Candles], looks.ChartTypes);
        Assert.Equal(ChartType.Area, looks.Chart);
        Assert.False(looks.OffersDetail);

        // The type is the config's own: a copy keeps it, and it changes no size.
        var natural = descriptor.Sizing(config).Natural;
        looks.Chart = ChartType.Candles;
        Assert.Equal(ChartType.Candles, ((IChartLooks)config.Clone()).Chart);
        Assert.Equal(natural, descriptor.Sizing(config).Natural);

        // A type that is none of them (a hand-edited file) is the filled area again, said.
        looks.Chart = (ChartType)99;
        Assert.NotEmpty(config.Repair());
        Assert.Equal(ChartType.Area, looks.Chart);
    }

    /// <summary>[S-18910] The readings on the gauge base: CPU, GPU and Memory.</summary>
    public static TheoryData<string> Gauged() => ["cpu", "gpu", "memory"];

    [Theory]
    [MemberData(nameof(Gauged))]
    public void S18910_a_gauge_reading_offers_its_gauge_with_the_graph_behind_sized_as_the_gauge(string id)
    {
        // Owner, 2026-12-11 (WR-76): "gauge base style should also have the option to have the graph behind".
        var kind = ModuleCatalog.Of(new WidgetId(id));
        var styles = ((IStyled)kind.CreateDefault()).Styles;
        Assert.Equal(["gauge", "gaugeGraphBehind"], styles.Skip(3).Select(s => s.Name));
        Assert.Equal("Gauge, graph behind", styles[^1].Label.Text());

        var (gauge, gaugeSizing) = Styled(kind, "gauge");
        var (behind, behindSizing) = Styled(kind, "gaugeGraphBehind");
        Assert.Equal(gaugeSizing, behindSizing);

        // Its graph's type is its setting while it draws the graph, as the row's graph styles'.
        Assert.False(((GraphedReadingConfig)gauge).DrawsGraph);
        Assert.True(((GraphedReadingConfig)behind).DrawsGraph);
    }
}
