using Themia.App.Widgets.Meters;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18910] The gauge with its graph behind (WR-76): the gauge base as it is, its history faint behind it.</summary>
public sealed class GaugeGraphBehindTests
{
    private static readonly ReadoutText Worst = new("100", "%");

    [Fact]
    public void S18910_the_gauge_with_its_graph_behind_is_sized_as_the_gauge()
    {
        Assert.Equal(MeterSizing.Reading(MeterLook.Gauge, Worst), MeterSizing.Reading(MeterLook.GaugeGraphBehind, Worst));
    }

    [Fact]
    public void S18910_it_is_drawn_on_the_gauge_base_never_as_an_item()
    {
        Assert.True(MeterSizing.IsGauge(MeterLook.GaugeGraphBehind));
        Assert.True(MeterSizing.IsGauge(MeterLook.Gauge));
        Assert.False(MeterSizing.IsItem(MeterLook.GaugeGraphBehind));
        Assert.Null(MeterSizing.GraphAt(MeterLook.GaugeGraphBehind));
        Assert.True(MeterSizing.GaugeGraphBehind(MeterLook.GaugeGraphBehind));
        Assert.False(MeterSizing.GaugeGraphBehind(MeterLook.Gauge));
        Assert.False(MeterSizing.GaugeGraphBehind(MeterLook.GraphBehind));
    }
}
