using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// The host's meter rules a meter widget is the example of ([S-1120] the spans, [S-2503] the one
/// cadence, [S-6310] [S-6318] what the hub reads for a style): they need the meters' configs, which are
/// their modules', so they run here, beside every module. Moved from Core's MeterFrameworkTests,
/// MeterStylesTests and CoreGraphsTests, unchanged in what they assert.
/// </summary>
public sealed class MeterHostTests
{
    [Fact]
    public void S1120_S14711_each_metric_graph_has_the_span_its_history_had()
    {
        // [S-14713] The histories' spans are their metrics' graphs' defaults now, the same choices ([S-1121]).
        Assert.Equal(900, MetricGraphs.EffectiveSpan(new Themia.Widget.PingFacts.PingAverageConfig()));
        Assert.Equal(MeterTiming.SpanChoices, new Themia.Widget.PingFacts.PingAverageConfig().Graph!.Spans);
    }

    [Fact]
    public void S1120_S14711_repair_snaps_the_span()
    {
        var ping = new Themia.Widget.PingFacts.PingAverageConfig { Span = 7 };
        var notes = ping.Repair();

        Assert.Single(notes);
        Assert.Contains(MetricGraphs.EffectiveSpan(ping), MeterTiming.SpanChoices);
        Assert.Empty(ping.Repair());
    }

    [Fact]
    public void S2503_a_stored_cadence_is_not_a_setting()
    {
        var cpu = (CpuConfig)ConfigJson.Read("Cpu", """{ "kind": "cpu", "intervalSeconds": 300 }""");

        Assert.Empty(cpu.Repair());
        Assert.Null(typeof(ReadingConfig).GetProperty("IntervalSeconds"));
    }

    [Fact]
    public void S1120_clone_carries_the_shared_settings()
    {
        var ping = new Themia.Widget.PingFacts.PingAverageConfig { Span = 1800, Host = "example.com" };
        var copy = (Themia.Widget.PingFacts.PingAverageConfig)ping.Clone();

        Assert.Equal((1800, "example.com"), (copy.Span, copy.Host));
    }
}
