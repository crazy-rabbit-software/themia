using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Model;
using Themia.Sdk.Kit;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Memory.Tests;

/// <summary>[S-6315] [S-1130] The memory reading: its drawings and their sizes.</summary>
public sealed class MemoryTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("memory"));

    [Fact]
    public void S6315_memory_offers_the_number_its_graphs_and_a_gauge_and_no_bar()
        => Assert.Equal(["number", "graphBehind", "graphBelow", "gauge", "gaugeGraphBehind"], WidgetStyles.For(new WidgetId("memory")).Select(s => s.Name));

    [Fact]
    public void S1130_the_number_is_one_item_tall()
    {
        var number = Kind.Sizing(new MemoryConfig());
        // [S-17190] One device item tall, never taller or shorter.
        Assert.Equal((60d, 60d), (number.Min.Height, number.Natural.Height));
        Assert.True(number.KeepsHeight);
        Assert.Empty(Kind.Sizing(new MemoryConfig { Style = MemoryStyle.Gauge }).Problems());
    }

    [Fact]
    public void S1130_the_number_is_the_device_item_its_share_the_bar_under_its_glyph()
    {
        var item = Assert.Single(new MemoryMeter().Items(new MeterReading(0.52, "52%", true), ColourRole.Accent));
        Assert.Equal(("Memory", "52", "%", 0.52), (item.Title, item.End!.Value, item.End.Unit, item.Bar!.To));
        Assert.NotNull(item.Lead);

        // Nothing read: "--", the empty track (WR-10).
        var none = Assert.Single(new MemoryMeter().Items(new MeterReading(null, "--", false), ColourRole.Accent));
        Assert.Equal(("--", 0d), (none.End!.Value, none.Bar!.To));
    }

    [Fact]
    public void S18904_the_values_are_in_use_of_the_total_and_what_is_free()
    {
        const ulong gb = 1UL << 30;
        Assert.Equal("24 GB of 32 GB · 8.0 GB free", MemoryMeter.Values(Themia.Core.Localization.Locale.En, new MemorySnapshot(32 * gb, 8 * gb)));
        Assert.Equal(string.Empty, MemoryMeter.Values(Themia.Core.Localization.Locale.En, new MemorySnapshot(0, 0)));
    }
}
