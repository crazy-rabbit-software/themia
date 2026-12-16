using System.Text.Json;
using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Core.SystemData;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Cpu.Tests;

/// <summary>[S-1140] [S-6311] [S-11001] The CPU reading atom: its drawings and their sizes.</summary>
public sealed class CpuTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("cpu"));

    [Fact]
    public void S6311_the_cpu_reading_offers_the_number_and_a_gauge()
    {
        Assert.Equal(["number", "graphBehind", "graphBelow", "gauge", "gaugeGraphBehind"], WidgetStyles.For(new WidgetId("cpu")).Select(s => s.Name));
        Assert.Equal(CpuStyle.Number, new CpuConfig().Style);
    }

    [Fact]
    public void S6311_a_style_survives_a_save_and_a_clone()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(new CpuConfig { Style = CpuStyle.Gauge }, StateJson.WidgetConfig);
        Assert.Contains("\"style\": \"gauge\"", json, StringComparison.Ordinal);

        var back = Assert.IsType<CpuConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal(CpuStyle.Gauge, ((CpuConfig)back.Clone()).Style);
    }

    [Fact]
    public void S1140_the_number_is_one_device_item_tall_its_width_relaxed()
    {
        var sizing = Kind.Sizing(new CpuConfig());
        Assert.Empty(sizing.Problems());
        Assert.Equal((60d, 60d), (sizing.Min.Height, sizing.Natural.Height));
        Assert.True(sizing.KeepsHeight);
        Assert.Equal((300d, Themia.Sdk.SizeStretch.Ceiling), (sizing.Natural.Width, sizing.Max.Width)); // [S-12411] no practical Max
        Assert.InRange(sizing.Min.Width, 220, 260);
    }

    [Fact]
    public void S1140_the_item_is_the_load_its_bar_under_the_glyph_and_the_speed_and_temperature_under_its_name()
    {
        var item = Assert.Single(new CpuMeter().Items(new MeterReading(0.31, "31%", true), ColourRole.Accent));
        Assert.Equal(("CPU", "31", "%", 0.31), (item.Title, item.End!.Value, item.End.Unit, item.Bar!.To));

        Assert.Equal("3.41 GHz · 52 °C", CpuMeter.Detail(Locale.En, new CpuFigures(Mhz: 3410, Temperature: new CpuTemperature(52, CpuTemperatureSource.ThermalZone))));
        Assert.Equal("3.41 GHz", CpuMeter.Detail(Locale.En, new CpuFigures(Mhz: 3410)));
        Assert.Equal(string.Empty, CpuMeter.Detail(Locale.En, new CpuFigures()));

        // The figures are read only where the item draws them.
        Assert.Contains(FeedKey.Create(SystemSource.Processor), SystemInterests.For(new CpuConfig(), @"C:\").Feeds);
        Assert.DoesNotContain(FeedKey.Create(SystemSource.Processor), SystemInterests.For(new CpuConfig { Style = CpuStyle.Gauge }, @"C:\").Feeds);
    }

    [Fact]
    public void S6311_the_gauge_holds_the_reading_in_its_ring_and_scales_as_one_in_whole_cells()
    {
        var sizing = Kind.Sizing(new CpuConfig { Style = CpuStyle.Gauge });
        Assert.Empty(sizing.Problems());

        // Its natural face holds "100 %", the unit at the value's size, and "CPU" under it, one block centred in its ring ([S-17860]); the least is
        // that face scaled to where the value at 28 is 9 (WR-14, WR-99: [S-19680], the name line gone there), well under the natural.
        var spec = MeterSizing.Gauge(Themia.Sdk.Kit.ReadoutRules.Split(Formatting.Percent(1)));
        Assert.True(Themia.Sdk.Bases.Gauge.GaugeLayout.Natural(spec) - 48 >= MeterSizing.ReadingWidth(spec.Drawn));
        Assert.True(sizing.Min.Width < sizing.Natural.Width && sizing.Min.Height < sizing.Natural.Height);
        Assert.Equal((70d, 60d, 160d, 130d), (sizing.Min.Width, sizing.Min.Height, sizing.Natural.Width, sizing.Natural.Height));
        Assert.Equal(Themia.Sdk.SizeStretch.Ceiling, sizing.Max.Width); // relaxed, [S-12411]: no practical Max
    }
}
