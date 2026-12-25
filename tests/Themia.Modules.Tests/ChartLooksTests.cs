using System.Text.Json;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-6752] Every graph kind's chart look: its defaults are its look until now, its repair, its copy and its sizing.</summary>
public sealed class ChartLooksTests
{
    /// <summary>
    /// What each graph kind drew before there was a choice: a new widget looks as it did, unasked. The weather graphs and
    /// the histories are their metrics' graphs now ([S-14713]), their looks their kinds' graphs' defaults (<c>MetricFitTests</c>).
    /// </summary>
    /// <remarks>
    /// [S-17706] The stock's and the rate's histories went into the Stocks widget's graph. [S-17720] The item base's
    /// graphs (the readings') start as the filled area they were before there was a choice.
    /// </remarks>
    private static readonly Dictionary<string, ChartType> Before = new(StringComparer.Ordinal)
    {
        ["stock"] = ChartType.Candles,
    };

    /// <summary>[S-22966] The graph kinds: every one but those above starts as bars; a single metric's graph is its trend's, its look checked with the metrics (<c>MetricFitTests</c>).</summary>
    private static IEnumerable<(string Kind, IChartLooks Looks)> Graphs()
        => ModuleRegistry.Widgets
            .Where(m => m is not Themia.Sdk.WinUI.MetricModule)
            .Select(m => (m.Descriptor.Id.Value, m.Descriptor.CreateDefault()))
            .Where(d => d.Item2 is IChartLooks)
            .Select(d => (d.Item1, (IChartLooks)d.Item2));

    [Fact]
    public void S6752_every_graph_kind_starts_in_its_look_until_now_and_simple()
    {
        Assert.Superset(Before.Keys.ToHashSet(), Graphs().Select(g => g.Kind).ToHashSet());
        foreach (var (kind, looks) in Graphs())
        {
            var first = Before.GetValueOrDefault(kind, ChartType.Bars);
            Assert.Equal(first, looks.Chart);
            Assert.Equal(first, looks.DefaultChart);
            Assert.Contains(looks.DefaultChart, looks.ChartTypes);
            Assert.Equal(ChartDetail.Simple, looks.Detail);
            Assert.Empty(ChartLooks.Repair(looks, kind));
        }
    }

    [Fact]
    public void S22966_every_graph_offers_the_bars_the_area_and_the_line_and_the_stock_candles()
    {
        // Owner, 2026-12-08: "there should also be different graph types for the graph versions of the base widget. like bar
        // graph, candlestick, filled area and the line one."
        // The stock stands on the meters' card ([S-17702]): bars, the area and candles.
        foreach (var (kind, looks) in Graphs())
        {
            Assert.Equal(kind == "stock" ? [ChartType.Candles, ChartType.Bars, ChartType.Area, ChartType.Line] : ChartLooks.Graphs, looks.ChartTypes);
        }
    }

    [Fact]
    public void S6752_a_type_not_offered_is_repaired_to_the_kinds_own_loudly()
    {
        var history = (IChartLooks)ModuleCatalog.Of(new WidgetId("stock")).CreateDefault();
        history.Chart = (ChartType)99;
        Assert.Single(ChartLooks.Repair(history, "stock"));
        Assert.Equal(history.DefaultChart, history.Chart);
    }

    [Fact]
    public void S6752_the_look_survives_a_copy_and_the_state_file()
    {
        foreach (var (kind, _) in Graphs())
        {
            var module = ModuleCatalog.Of(new WidgetId(kind));
            var config = module.CreateDefault();
            var looks = (IChartLooks)config;
            looks.Chart = ChartType.Line;
            looks.Detail = looks.OffersDetail ? ChartDetail.Detailed : ChartDetail.Simple;

            var copy = (IChartLooks)config.Clone();
            Assert.Equal((looks.Chart, looks.Detail), (copy.Chart, copy.Detail));

            var options = new JsonSerializerOptions { TypeInfoResolver = module.Json };
            var json = JsonSerializer.Serialize(config, module.ConfigType, options);
            Assert.Contains("\"Line\"", json, StringComparison.Ordinal);
            var back = (IChartLooks)JsonSerializer.Deserialize(json, module.ConfigType, options)!;
            Assert.Equal((looks.Chart, looks.Detail), (back.Chart, back.Detail));
        }
    }

    [Fact]
    public void S6751_a_detailed_graph_is_never_shorter_and_a_simple_one_keeps_its_sizing()
    {
        foreach (var (kind, _) in Graphs())
        {
            var module = ModuleCatalog.Of(new WidgetId(kind));
            var simple = module.Sizing(module.CreateDefault());
            var config = module.CreateDefault();
            ((IChartLooks)config).Detail = ChartDetail.Detailed;
            var detailed = module.Sizing(config);
            Assert.True(detailed.Min.Height >= simple.Min.Height, kind);
            Assert.Equal(simple.Min.Width, detailed.Min.Width);
        }
    }
}
