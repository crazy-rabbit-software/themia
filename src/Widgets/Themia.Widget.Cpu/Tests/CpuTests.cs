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
        Assert.Equal(["number", "graphBehind", "graphBelow", "gauge"], WidgetStyles.For(new WidgetId("cpu")).Select(s => s.Name));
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
    public void S6311_the_gauge_holds_the_reading_in_its_bowl_at_its_least()
    {
        var sizing = Kind.Sizing(new CpuConfig { Style = CpuStyle.Gauge });
        Assert.Empty(sizing.Problems());
        var dial = sizing.Min.Width - 24;
        Assert.True(dial - 48 >= MeterSizing.ReadingWidth(Themia.Sdk.Kit.ReadoutRules.Split(Formatting.Percent(1))));
        Assert.Equal(dial, MeterSizing.GaugeIn(dial, sizing.Min.Height - 12 - 12));
        Assert.Equal(Themia.Sdk.SizeStretch.Ceiling, sizing.Max.Width); // relaxed, [S-12411]: no practical Max
    }
}
