using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-21400] [S-22600] Every system meter has the same two layouts: one saved in a look it no longer has loads as the bars, said.</summary>
public sealed class OneDesignMetersTests
{
    [Theory]
    [InlineData("gpu", "number")]
    [InlineData("gpu", "graphBehind")]
    [InlineData("gpu", "graphBelow")]
    [InlineData("gpu", "gaugeGraphBehind")]
    [InlineData("ping", "number")]
    [InlineData("ping", "graphBehind")]
    [InlineData("ping", "graphBelow")]
    public void S21400_a_saved_look_there_no_longer_is_loads_as_the_bars_and_is_said(string kind, string style)
    {
        var root = JsonNode.Parse(EveryKind.Json)!;
        var saved = root["views"]![0]!["widgets"]!.AsArray().Single(w => (string?)w!["config"]!["kind"] == kind)!["config"]!;
        Assert.Equal("bars", (string?)saved["style"]);
        saved["style"] = style;

        var before = StateDocument.Parse(EveryKind.Json);
        var parsed = StateDocument.Parse(root.ToJsonString());

        // Every widget is there, the card's own settings with it.
        Assert.Equal(before.State!.Views.Sum(v => v.Widgets.Count), parsed.State!.Views.Sum(v => v.Widgets.Count));
        var config = Assert.Single(parsed.State.Views.SelectMany(v => v.Widgets), w => w.Kind.Value == kind).Config;
        Assert.Equal(ChartType.Bars, Assert.IsAssignableFrom<IChartLooks>(config).Chart);
        Assert.Equal(MeterStyle.Bars, Assert.IsAssignableFrom<IMeterStyle>(config).Style);

        var said = parsed.Repairs.Except(before.Repairs).ToList();
        Assert.Contains(said, r => r.Contains("style", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("cpu")]
    [InlineData("gpu")]
    [InlineData("memory")]
    [InlineData("disk")]
    [InlineData("diskRead")]
    [InlineData("diskWrite")]
    [InlineData("network")]
    [InlineData("networkDownload")]
    [InlineData("networkUpload")]
    [InlineData("ping")]
    [InlineData("battery")]
    public void S22600_S24887_every_meter_offers_the_bars_the_gauge_the_bar_and_no_graph(string kind)
        => Assert.Equal(["bars", "gauge", "bar", "values"], WidgetStyles.For(new WidgetId(kind)).Select(s => s.Name));

    /// <summary>A drive has no metrics to add, so nothing to show without its graph.</summary>
    [Fact]
    public void S22600_a_drive_offers_the_bars_the_gauge_and_the_bar()
        => Assert.Equal(["bars", "gauge", "bar"], WidgetStyles.For(new WidgetId("drive")).Select(s => s.Name));
}
