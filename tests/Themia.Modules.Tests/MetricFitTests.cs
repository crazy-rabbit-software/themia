using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-14703]..[S-14707] [S-19400]..[S-19403] Every single metric's kind: its styles and its sizing (its base's own), its graph's
/// chart look (owner, 2026-11-20: "for the trendline you should also be able to set its style") on its page under its Trend
/// line while its style is a graph, kept by a copy and the state file and repaired loudly; and what a click on it opens (owner: "they should open the datasource when clicked /
/// page that shows that metric"), declared on every kind but those with no source.
/// </summary>
public sealed class MetricFitTests
{
    /// <summary>[S-14706] The kinds with no source to open: the sun's and the moon's times (their own widgets open nothing either).</summary>
    private static readonly HashSet<string> OpenNothing = new(StringComparer.Ordinal)
    {
        "sunrise", "sunset", "daylight", "solarNoon", "dawn", "dusk", "moonrise", "moonset", "nextFullMoon", "nextNewMoon",
    };

    private static IReadOnlyList<MetricModule> Metrics() => [.. ModuleRegistry.Widgets.OfType<MetricModule>()];

    private static WidgetMenuLines Menu() => new(() => { });

    [Fact]
    public void S14706_every_metric_kind_opens_its_source_or_is_one_with_none()
    {
        Assert.NotEmpty(Metrics());
        foreach (var module in Metrics())
        {
            var kind = module.Kind;
            Assert.Equal(!OpenNothing.Contains(kind.Id), kind.Opens is not null);
        }

        // Every name listed is a metric kind: the list never outlives the kinds it names.
        Assert.Subset(Metrics().Select(m => m.Kind.Id).ToHashSet(StringComparer.Ordinal), OpenNothing);
    }

    [Fact]
    public void S14706_a_system_metric_opens_what_its_family_s_meter_opens_and_a_place_s_metric_its_place_s_forecast()
    {
        var taskManager = System.IO.Path.Combine(Environment.SystemDirectory, "Taskmgr.exe");
        foreach (var module in Metrics().Where(m => m.Kind.Opens is not null))
        {
            var kind = module.Kind;
            var config = kind.Create();
            var target = kind.Opens!.Target(config)?.Value;
            var id = kind.Id;
            if (id.StartsWith("cpu", StringComparison.Ordinal) || id.StartsWith("gpu", StringComparison.Ordinal) || id.StartsWith("memory", StringComparison.Ordinal))
            {
                Assert.Equal(taskManager, target);
            }
            else if (id.StartsWith("network", StringComparison.Ordinal) || id.StartsWith("ping", StringComparison.Ordinal))
            {
                Assert.Equal("ms-settings:network-status", target);
            }
            else if (id.StartsWith("battery", StringComparison.Ordinal))
            {
                Assert.Equal("ms-settings:batterysaver", target);
            }
            else if (config is WeatherConfig weather)
            {
                // No place, no page; with one, the place's forecast, as the weather and air graphs open.
                Assert.Null(target);
                weather.Latitude = 47.3769;
                weather.Longitude = 8.5417;
                weather.LocationName = "Zurich, Switzerland";
                Assert.Contains("/weather/forecast/in-Zurich?loc=", kind.Opens.Target(config)!.Value, StringComparison.Ordinal);
            }
            else
            {
                // A drive's facts: the drive (the system drive while none is chosen), as the Drive widget opens it.
                Assert.IsAssignableFrom<IDriveChoice>(config);
                Assert.Equal(SystemDrive.Root, target);
            }

            Assert.False(string.IsNullOrWhiteSpace(kind.Opens.Label.Text()));
        }
    }

    [Fact]
    public void S14703_S14710_a_metric_with_a_series_offers_its_kind_s_graph_s_types_and_none_without()
    {
        foreach (var module in Metrics())
        {
            var config = module.Descriptor.CreateDefault();
            if (config is not IMetricTrend trend)
            {
                continue;
            }

            var graph = Assert.IsAssignableFrom<IMetricGraph>(config);

            // [S-14710] Every kind with a series declares its graph, every other none; the config takes it from the kind.
            Assert.Equal(trend.History == MetricHistory.Series, module.Kind.Graph is not null);
            Assert.Same(module.Kind.Graph, graph.Graph);

            // Its kind's look unasked (the look its merged graph had, [S-6752]) and Simple; nothing to repair.
            Assert.Equal((MetricGraphs.Default(module.Kind.Graph), ChartDetail.Simple), (graph.Chart, graph.Detail));
            Assert.False(graph.OffersDetail);
            Assert.Empty(ChartLooks.Repair(graph, module.Kind.Id));
            Assert.Null(MetricGraphs.RepairSpan(graph, module.Kind.Id));
            if (module.Kind.Graph is not { } spec)
            {
                Assert.Empty(graph.ChartTypes);
                continue;
            }

            // A place's hours draw as the weather graphs do (a column an hour too); the hub's series as the meters' histories;
            // [S-19850] the rain's quarters as its own (a column a quarter hour).
            Assert.Equal(config is RainNextHourConfig ? GraphSeries.Minutes : config is WeatherConfig ? GraphSeries.Hours : GraphSeries.Hub, spec.Series);
            Assert.Equal(config is WeatherConfig ? ChartLooks.Hours : ChartLooks.Lines, graph.ChartTypes);
            Assert.Contains(spec.Default, spec.Types);
            Assert.Contains(spec.Span, spec.Spans);
        }

        // [S-6752] The looks the merged graphs had stay their metrics' defaults: the wind's and the pressure's a line, the
        // rain's and the UV's columns, the rest the area.
        Assert.Equal(ChartType.Line, Default("weatherWind"));
        Assert.Equal(ChartType.Line, Default("weatherPressure"));
        Assert.Equal(ChartType.Bars, Default("weatherPrecipitation"));
        Assert.Equal(ChartType.Bars, Default("weatherUv"));
        Assert.Equal(ChartType.Area, Default("weatherTemperature"));
    }

    private static ChartType Default(string id) => ((IChartLooks)Metrics().Single(m => m.Kind.Id == id).Descriptor.CreateDefault()).Chart;

    [Fact]
    public void S14703_S19400_the_chart_look_is_on_the_page_only_while_the_style_is_a_graph()
    {
        var withSeries = Metrics().Where(m => m.Descriptor.CreateDefault() is IMetricTrend { History: MetricHistory.Series }).ToList();
        Assert.NotEmpty(withSeries);
        foreach (var module in withSeries)
        {
            // The family's source line stands before these (a place, a drive, an adapter: MetricModule.MenuLines).
            // [S-19841] A thin row first, whatever the kind's own default style (the rain's is Graph below).
            var config = (IMetricGraph)module.Descriptor.CreateDefault();
            config.Style = MetricStyle.ThinRow;
            var none = Menu();
            MetricMenuLines.Add(none, config);
            Assert.Equal([Str.Metric_Trend.Text()], Own(none));
            Assert.Empty(none.StyleLines);

            config.Trend = MetricTrend.Arrow;
            var arrow = Menu();
            MetricMenuLines.Add(arrow, config);
            Assert.Single(Own(arrow));

            // A graph style: its chart type, then its span where its graph offers more than one; no Detail (an item's graph is Simple).
            config.Style = MetricStyle.GraphBelow;
            var line = Menu();
            MetricMenuLines.Add(line, config);
            // [S-20391] On the Layout tab, under the style that draws them.
            Assert.Equal([Str.Metric_Trend.Text()], Own(line));
            Assert.Equal(Str.Chart_Type.Text(), line.StyleLines[0].Text);
            // Its span where its graph offers more than one (the rain's window is one).
            string[] last = config.Graph!.Spans.Count > 1 ? [SharedSettings.ChartType.Key, SharedSettings.MetricSpan.Key] : [SharedSettings.ChartType.Key];
            Assert.Equal(last, line.StyleLines.Select(l => l.Shares));

            // [S-20392] The span is a slider whose steps are the spans, shortest first.
            if (last.Length > 1)
            {
                Assert.Equal(config.Graph.Spans.Order().Select(s => MetricMenuLines.SpanLabel(config.Graph.Series, s)), Assert.IsType<SettingsSteps>(line.StyleLines[1]).Stops.Select(s => s.Text));
            }
        }
    }

    /// <summary>A metric's own lines on the Content tab, without the credit a weather one ends on ([S-20393]).</summary>
    private static IEnumerable<string> Own(WidgetMenuLines menu) => menu.Lines.Where(l => l is not (SettingsNote or SettingsSeparator)).Select(l => l.Text);

    [Fact]
    public void S20390_a_metric_drawn_as_a_gauge_offers_no_trend()
    {
        var gauged = Metrics().Select(m => m.Descriptor.CreateDefault()).Where(c => c is IMetricStyle { Kind.Gauge: not null } and IMetricTrend { History: not MetricHistory.None }).ToList();
        Assert.NotEmpty(gauged);
        foreach (var config in gauged)
        {
            ((IMetricStyle)config).Style = MetricStyle.Gauge;
            Assert.Null(MetricMenuLines.Trend(Menu(), (IMetricTrend)config));
            ((IMetricStyle)config).Style = MetricStyle.ThinRow;
            Assert.NotNull(MetricMenuLines.Trend(Menu(), (IMetricTrend)config));
        }
    }

    [Fact]
    public void S20393_every_weather_kinds_page_credits_open_meteo_once_and_last()
    {
        var weather = ModuleRegistry.Widgets.Where(m => m.Descriptor.CreateDefault() is WeatherConfig).ToList();
        Assert.Contains(weather, m => m.Descriptor.Id.Value == "weatherNow");
        foreach (var module in weather)
        {
            var menu = Menu();
            var config = (WeatherConfig)module.Descriptor.CreateDefault();
            module.MenuLines(menu, config);

            // The air quality's credit names Copernicus too and stands with its index.
            if (module.Descriptor.Id.Value == "airQuality")
            {
                continue;
            }

            Assert.Equal(Str.Online_Source.Format(("name", config.DataSource)), Assert.IsType<SettingsNote>(menu.Lines[^1]).Text);
            Assert.Single(menu.Lines, l => l is SettingsNote);
        }
    }

    [Fact]
    public void S14703_S19400_the_chart_look_and_the_style_survive_a_copy_and_the_state_file()
    {
        foreach (var module in Metrics())
        {
            var config = module.Descriptor.CreateDefault();
            if (config is not IMetricTrend { History: MetricHistory.Series })
            {
                continue;
            }

            var looks = (IMetricGraph)config;
            looks.Style = MetricStyle.GraphBehind;

            // A type other than its default, so it is stored; a span other than its default too.
            var other = looks.ChartTypes.First(t => t != looks.DefaultChart);
            // [S-19850] A span other than its default where its graph has one (the rain's window is one span).
            var span = looks.Graph!.Spans.FirstOrDefault(s => s != looks.Graph.Span, looks.Graph.Span);
            looks.Chart = other;
            looks.Span = span;

            var copy = (IMetricGraph)config.Clone();
            Assert.Equal((other, span, MetricStyle.GraphBehind), (copy.Chart, copy.Span, copy.Style));

            var options = new JsonSerializerOptions { TypeInfoResolver = module.Descriptor.Json };
            var json = JsonSerializer.Serialize(config, module.Descriptor.ConfigType, options);
            var back = (IMetricGraph)JsonSerializer.Deserialize(json, module.Descriptor.ConfigType, options)!;
            Assert.Equal((other, span, MetricStyle.GraphBehind), (back.Chart, back.Span, back.Style));

            // Today's look is not written: a new widget's file is as it was, and holds no detail at all.
            var plain = module.Descriptor.CreateDefault();
            var written = JsonSerializer.Serialize(plain, module.Descriptor.ConfigType, options);
            Assert.DoesNotContain("\"chart\"", written, StringComparison.Ordinal);
            // [S-19850] A kind whose own default is not the thin row (the enum's) writes its style, so it reads back as itself.
            Assert.True(module.Kind.DefaultStyle != MetricStyle.ThinRow == written.Contains("\"style\"", StringComparison.OrdinalIgnoreCase), $"{module.Kind.Id}: {written}");
            Assert.DoesNotContain("\"detail\"", json, StringComparison.Ordinal);
        }
    }

    // ---- [S-19400]..[S-19403] one item of the item bases, nothing of its own -------------------------------------

    [Fact]
    public void S19403_no_single_metric_kind_states_a_sizing_or_a_layout_of_its_own()
    {
        Assert.True(Metrics().Count == 83, $"{Metrics().Count} single metrics");
        foreach (var module in Metrics())
        {
            // Its sizing is the one rule's, the base's own in each style it offers (with and without its arrow).
            var config = module.Descriptor.CreateDefault();
            var styled = Assert.IsAssignableFrom<IMetricStyle>(config);
            Assert.Same(module.Kind, styled.Kind);
            foreach (var option in ((IStyled)config).Styles)
            {
                styled.Style = (MetricStyle)option.Value;
                var trend = config is IMetricTrend t && styled.Style != MetricStyle.Gauge ? MetricRules.Effective(t) : MetricTrend.None;
                var relaxed = SizeStretch.Relax(MetricRules.Sizing(module.Kind, styled.Style, trend));
                var own = module.Descriptor.HoldsMessage(config) ? Themia.Sdk.Bases.Message.MessageLayout.Holding(relaxed) : relaxed;
                Assert.True(own == module.Descriptor.Sizing(config), $"{module.Kind.Id} {styled.Style}: {module.Descriptor.Sizing(config)} not {own}");
            }

            // A new card is its kind's default style (the thin row but for the rain's Graph below, [S-19841]); the gauge only where
            // its kind has one, the graphs only where it has a series.
            Assert.True(((IMetricStyle)module.Descriptor.CreateDefault()).Style == module.Kind.DefaultStyle, $"{module.Kind.Id} starts {((IMetricStyle)module.Descriptor.CreateDefault()).Style}");
            Assert.True(module.Kind.DefaultStyle == MetricStyle.ThinRow || module.Kind.Id == "rainNextHour", $"{module.Kind.Id} defaults to {module.Kind.DefaultStyle}");
            var names = ((IStyled)config).Styles.Select(o => o.Name).ToList();
            Assert.True((module.Kind.Gauge is not null) == names.Contains("gauge"), $"{module.Kind.Id}: {string.Join(", ", names)}");
            Assert.True((module.Kind.History == MetricHistory.Series) == names.Contains("graphBelow"), $"{module.Kind.Id}: {string.Join(", ", names)}");
        }
    }

    [Fact]
    public void S19403_a_single_metric_s_view_is_the_one_base_view_and_lays_nothing_out_of_its_own()
    {
        // The families' views map their data only: none measures, arranges or sizes itself (the base view and its item face do).
        const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        var views = Metrics().Select(m => m.GetType().Assembly).Append(typeof(Themia.App.Widgets.MetricView).Assembly).Distinct()
            .SelectMany(a => a.GetTypes()).Where(t => t != typeof(Themia.App.Widgets.MetricView) && typeof(Themia.App.Widgets.MetricView).IsAssignableFrom(t)).ToList();
        Assert.True(views.Count > 0, string.Join(", ", views));
        Assert.All(views, t => Assert.DoesNotContain(t.GetMethods(Own), m => m.Name is "ApplySize" or "MeasureOverride" or "ArrangeOverride"));
    }

    [Fact]
    public void S19402_the_gauge_is_offered_where_the_reading_is_a_share_or_a_stated_range_only()
    {
        Assert.Equal(
            ["airIndex", "airUv", "batteryHealth", "driveFree", "driveUsed", "pingLoss", "weatherCloudCover", "weatherHumidity", "weatherUv"],
            Metrics().Where(m => m.Kind.Gauge is not null).Select(m => m.Kind.Id).Order(StringComparer.Ordinal));
    }

    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json"));

    [Fact]
    public void S19400_a_stored_trend_line_or_a_style_the_kind_has_not_loads_repaired_to_the_default_loudly()
    {
        var root = JsonNode.Parse(Fixture())!.AsObject();
        var widget = root["views"]![0]!["widgets"]!.AsArray().Single(w => (string?)w!["id"] == "w00")!;
        widget["config"] = JsonNode.Parse("""{ "kind": "weatherCloudCover", "trend": "Line", "style": "graphBelow", "detail": "Detailed" }""");
        var result = StateDocument.Parse(root.ToJsonString());

        Assert.Equal(ParseRefusal.None, result.Refusal);
        var config = Assert.Single(result.State!.Views[0].Widgets, w => w.Id == "w00").Config;
        Assert.Equal((MetricTrend.None, MetricStyle.ThinRow), (((IMetricTrend)config).Trend, ((IMetricStyle)config).Style));
        Assert.Contains(result.Repairs, r => r.Contains("trend unknown", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("style", StringComparison.Ordinal) && r.Contains("thinRow", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("'detail'", StringComparison.Ordinal));
    }
}
