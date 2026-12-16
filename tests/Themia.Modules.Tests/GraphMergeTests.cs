using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-14713] A placed widget of a removed graph kind (owner, 2026-11-21: "i think it would be good if we merge all the
/// different graph types into the general metric widget") is replaced in place on load by the single metric that stands in
/// for it, its graph shown, its settings kept: through the one kind-replacement path (<see cref="KindMerges"/>), before the
/// typed read.
/// </summary>
public sealed class GraphMergeTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json"));

    /// <summary>The every-kind fixture with widget <c>w00</c> given <paramref name="config"/>.</summary>
    private static ParseResult Load(string config)
    {
        var root = JsonNode.Parse(Fixture())!.AsObject();
        var widgets = root["views"]![0]!["widgets"]!.AsArray();
        var widget = widgets.Single(w => (string?)w!["id"] == "w00")!;
        var box = root["views"]![0]!["layouts"]![0]!["boxes"]!.AsArray().Single(b => (string?)b!["id"] == "w00")!;
        // [S-19601] Cells of the fixture's grid of 1000 x 1000: a quarter across, half down.
        box["column"] = 250;
        box["row"] = 500;
        widget["config"] = JsonNode.Parse(config);
        return StateDocument.Parse(root.ToJsonString());
    }

    private static WidgetInstance Merged(ParseResult result)
    {
        Assert.Equal(ParseRefusal.None, result.Refusal);
        return Assert.Single(result.State!.Views[0].OnlyLayout().Widgets, w => w.Id == "w00");
    }

    [Fact]
    public void S14713_a_weather_graph_becomes_its_metric_in_its_spot_in_its_graph_style_its_place_its_look_and_its_window()
    {
        var result = Load("""{ "kind": "windGraph", "latitude": 47.37, "longitude": 8.54, "locationName": "Zurich", "hours": 48, "chart": "Area", "detail": "Detailed", "showGusts": false }""");
        var widget = Merged(result);

        Assert.Equal("weatherWind", widget.Kind.Value);
        Assert.Equal((0.25, 0.5), (widget.X, widget.Y));
        var config = Assert.IsAssignableFrom<IMetricGraph>(widget.Config);
        Assert.Equal(MetricStyle.GraphBelow, config.Style);
        Assert.Equal((ChartType.Area, ChartDetail.Simple, 48), (config.Chart, config.Detail, MetricGraphs.EffectiveSpan(config)));
        Assert.Equal((47.37, 8.54), (((WeatherConfig)widget.Config).Latitude, ((WeatherConfig)widget.Config).Longitude));

        // One line for the replacement; what the metric does not have (the gusts' line, [S-19401] a detail: an item's graph is
        // Simple) is the load's to drop, loudly.
        Assert.Single(result.Repairs, r => r.StartsWith("replaced windGraph 'w00'", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("showGusts", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("'detail'", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("temperatureGraph", "weatherTemperature")]
    [InlineData("humidityGraph", "weatherHumidity")]
    [InlineData("pressureGraph", "weatherPressure")]
    [InlineData("uvGraph", "weatherUv")]
    [InlineData("rainGraph", "weatherPrecipitation")]
    [InlineData("pingHistory", "pingAverage")]
    [InlineData("airQualityGraph", "airIndex")]
    public void S14713_every_graph_kind_has_the_metric_that_stands_in_for_it(string graph, string metric)
    {
        var widget = Merged(Load($$"""{ "kind": "{{graph}}" }"""));

        Assert.Equal(metric, widget.Kind.Value);
        Assert.Equal(MetricStyle.GraphBelow, ((IMetricStyle)widget.Config).Style);
        Assert.Contains(ModuleCatalog.Of(new WidgetId(metric)).Merges, m => m.Kind == graph);
    }

    [Fact]
    public void S14713_a_history_s_span_and_host_are_its_metric_s_and_the_air_graph_s_measure_picks_its_metric()
    {
        var ping = Merged(Load("""{ "kind": "pingHistory", "host": "example.org", "graphSpanSeconds": 1800, "chart": "Line" }"""));
        var config = (IMetricGraph)ping.Config;
        Assert.Equal(("pingAverage", 1800, ChartType.Line), (ping.Kind.Value, MetricGraphs.EffectiveSpan(config), config.Chart));
        Assert.Equal("example.org", ((IPingHost)ping.Config).Host);

        // The span a history had by default is its metric's default: stored as none.
        Assert.Equal(0, ((IMetricGraph)Merged(Load("""{ "kind": "pingHistory", "graphSpanSeconds": 900 }""")).Config).Span);

        Assert.Equal("airPm10", Merged(Load("""{ "kind": "airQualityGraph", "measure": "Pm10", "hours": 96 }""")).Kind.Value);
        Assert.Equal("airOzone", Merged(Load("""{ "kind": "airQualityGraph", "measure": "ozone" }""")).Kind.Value);
        Assert.Equal("airIndex", Merged(Load("""{ "kind": "airQualityGraph", "measure": "NitrogenDioxide" }""")).Kind.Value);
        Assert.Equal(96, MetricGraphs.EffectiveSpan((IMetricGraph)Merged(Load("""{ "kind": "airQualityGraph", "measure": "Pm25", "hours": 96 }""")).Config));
    }

    [Fact]
    public void S14713_no_graph_kind_is_left()
    {
        // [S-17706] The stock's and the rate's histories too: the Stocks widget's graph styles draw them.
        string[] gone = ["temperatureGraph", "rainGraph", "humidityGraph", "pressureGraph", "windGraph", "uvGraph", "airQualityGraph",
            "cpuHistory", "memoryHistory", "gpuHistory", "diskHistory", "networkHistory", "batteryHistory", "pingHistory", "stockHistory", "exchangeHistory"];
        Assert.All(gone, id => Assert.False(ModuleCatalog.TryGet(new WidgetId(id), out _), id));

        // Every merge names a removed kind, once ([S-16230]: a fold of a widget's parts is not a graph's merge).
        // [S-16964] The old meeting widgets' stands-in are no graph's.
        var merges = ModuleCatalog.Widgets.SelectMany(w => w.Merges.Where(m => m.Fold is null && m.Kind is not ("nextMeeting" or "upNext")).Select(m => (m.Kind, m.When))).ToList();
        Assert.False(ModuleCatalog.TryGet(new WidgetId("removableDrives"), out _));
        Assert.All(merges, m => Assert.Contains(m.Kind, gone));
        Assert.Equal(merges.Count, merges.Distinct().Count());
    }
}
