using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Cpu.Tests;

/// <summary>[S-1140] The CPU reading's facts, its size and what it reads.</summary>
public sealed class CpuTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 40, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23)));

    private static MeterSpan Hour(params double[] values)
    {
        var track = new MeterSpanTrack(3600, 1);
        double[] all = [.. Enumerable.Repeat(values, 3600 / values.Length).SelectMany(v => v)];
        track.Take(all, all.Length);
        return track.Read();
    }

    private static readonly CpuFigures Figures = new(Mhz: 3410, BaseMhz: 2200, Uptime: new TimeSpan(2, 5, 0, 0), Temperature: new CpuTemperature(52, CpuTemperatureSource.ThermalZone));

    [Fact]
    public void S1140_the_facts_are_the_load_how_busy_the_hour_was_and_how_warm_it_runs()
    {
        var facts = CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), Hour(0.2, 0.4), Figures, [], Now);
        Assert.Equal(("CPU", "31", "%", 0.31), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Share));
        Assert.Equal(["Average 30%, 52 °C", "Average 30%"], facts.Contexts.Select(c => c.Text));
        Assert.Equal("Average 30% in the last hour", facts.Rows[0].Line![0].Text);
        Assert.Equal(["Peak 40% in the last hour", "Peak 40%"], facts.Asides.Select(c => c.Text));
        Assert.Equal(
            [("Temperature", "52 °C"), ("Speed now", "3.41 GHz, base 2.2"), ("Running for", "2d 5h")],
            facts.Rows.Select(r => (r.Fact.Name, r.Fact.Values[0].Text)));
    }

    [Fact]
    public void S1140_what_is_not_read_is_not_said()
    {
        var facts = CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), MeterSpan.Empty, new CpuFigures(), [], Now);
        Assert.Empty(facts.Contexts);
        Assert.Empty(facts.Rows);
        Assert.Null(facts.Plot);
        Assert.Equal(["Average 30%"], CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), Hour(0.3), null, [], Now).Contexts.Select(c => c.Text));
    }

    [Fact]
    public void S1140_it_is_one_design_under_a_title_bar_and_reads_the_processors_figures()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("cpu")).Sizing(new CpuConfig());
        Assert.Empty(sizing.Problems());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.False(WidgetStyles.Offers(new WidgetId("cpu")));
        Assert.Contains(FeedKey.Create(SystemSource.Processor), SystemInterests.For(new CpuConfig(), @"C:\").Feeds);
        Assert.DoesNotContain(FeedKey.Create(SystemSource.Processes), SystemInterests.For(new CpuConfig(), @"C:\").Feeds);
    }

    [Theory]
    [InlineData("cpu", "gauge")]
    [InlineData("cpu", "graphBelow")]
    [InlineData("memory", "gaugeGraphBehind")]
    [InlineData("network", "graphBehind")]
    [InlineData("networkDownload", "number")]
    public void S20959_a_saved_widget_in_a_style_that_is_gone_loads_as_it_is_now_and_the_log_says_so(string kind, string style)
    {
        var json = $$"""
            { "schemaVersion": 4, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "a", "config": { "kind": "{{kind}}", "style": "{{style}}", "chart": "Bars", "spanSeconds": 77 } } ],
              "arrangement": { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "a", "column": 100, "row": 200, "columns": 100, "rows": 50 } ] } } ] }
            """;
        var result = StateDocument.Parse(json);
        var widget = Assert.Single(result.State!.Views[0].Design.Widgets);
        Assert.Equal((new WidgetId(kind), 0.1, 0.05), (widget.Kind, widget.W, widget.H));
        Assert.Equal(60, Assert.IsAssignableFrom<MeterConfig>(widget.Config).SpanSeconds);
        Assert.Contains(result.Repairs, r => r.Contains("style", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("77", StringComparison.Ordinal));
    }
}
