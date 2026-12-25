using System.Runtime.CompilerServices;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-21400] [S-22600] Every system meter has the same two layouts: one saved in a look it no longer has loads as the bars, said.</summary>
public sealed class OneDesignMetersTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json"));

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
        var fixture = Fixture();
        var now = $"\"kind\": \"{kind}\",\n            \"style\": \"bars\",\n            \"";
        Assert.Contains(now, fixture.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var old = fixture.ReplaceLineEndings("\n").Replace(now, $"\"kind\": \"{kind}\",\n            \"style\": \"{style}\",\n            \"chart\": \"Candles\",\n            \"", StringComparison.Ordinal);

        var before = StateDocument.Parse(fixture);
        var parsed = StateDocument.Parse(old);

        // Every widget is there, the card's own settings with it.
        Assert.Equal(before.State!.Views.Sum(v => v.Widgets.Count), parsed.State!.Views.Sum(v => v.Widgets.Count));
        var config = Assert.Single(parsed.State.Views.SelectMany(v => v.Widgets), w => w.Kind.Value == kind).Config;
        Assert.False(config is IChartLooks);
        Assert.Equal(MeterStyle.Bars, Assert.IsAssignableFrom<IMeterStyle>(config).Style);

        var said = parsed.Repairs.Except(before.Repairs).ToList();
        Assert.Contains(said, r => r.Contains("dropped the unknown config key 'chart'", StringComparison.Ordinal));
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
    [InlineData("drive")]
    public void S22600_every_meter_offers_the_bars_the_gauge_and_the_bar(string kind)
        => Assert.Equal(["bars", "gauge", "bar"], WidgetStyles.For(new WidgetId(kind)).Select(s => s.Name));
}
