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
    public void S6315_memory_offers_the_number_a_bar_and_a_gauge()
        => Assert.Equal(["number", "graphBehind", "graphBelow", "bar", "gauge"], WidgetStyles.For(new WidgetId("memory")).Select(s => s.Name));

    [Fact]
    public void S1130_the_number_and_the_bar_are_one_height_and_the_bar_needs_240()
    {
        var number = Kind.Sizing(new MemoryConfig());
        // [S-17190] One device item tall, never taller or shorter.
        Assert.Equal((60d, 60d), (number.Min.Height, number.Natural.Height));
        Assert.True(number.KeepsHeight);

        var bar = Kind.Sizing(new MemoryConfig { Style = MemoryStyle.Bar });
        // [S-15748] As tall as it draws: the reading's line from its first ink, the bar row's whole cells right under it.
        Assert.Equal((240, 12 + 36 - Themia.Sdk.Kit.LineInk.Of(Themia.Sdk.Kit.FamilyType.Big28).Over + 30), (bar.Min.Width, bar.Natural.Height));
        Assert.Equal(bar.Min.Height, bar.Natural.Height);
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
}
