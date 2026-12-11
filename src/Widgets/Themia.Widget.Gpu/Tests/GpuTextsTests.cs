using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Gpu.Tests;

/// <summary>[S-18903] The GPU item's texts (WR-77): values under its name, never the adapter's static name.</summary>
public sealed class GpuTextsTests
{
    private const ulong Gb = 1UL << 30;

    private static GpuAdapter Adapter(int index, string name) => new(index, name, $"luid_{index}", 8 * Gb, 16 * Gb);

    [Fact]
    public void S18903_one_adapter_takes_no_brackets_several_name_the_chosen_one_short()
    {
        Assert.Null(GpuTexts.Thing([Adapter(0, "NVIDIA GeForce RTX 4070 Laptop GPU")], 0));
        Assert.Null(GpuTexts.Thing([], 0));
        GpuAdapter[] two = [Adapter(0, "Intel(R) UHD Graphics 770"), Adapter(1, "NVIDIA GeForce RTX 4070")];
        Assert.Equal("RTX 4070", GpuTexts.Thing(two, 1));
        Assert.Equal("UHD Graphics 770", GpuTexts.Thing(two, 0));
        Assert.Null(GpuTexts.Thing(two, 2));
    }

    [Fact]
    public void S18903_the_values_are_its_memory_of_its_total_and_its_temperature_each_where_read()
    {
        var sensors = new GpuSensors(54, null, null, null);
        Assert.Equal("2.0 GB of 8.0 GB · 54 °C", GpuTexts.Values(Locale.En, new GpuDetail("x", 10, 2 * Gb, 8 * Gb, 0, 16 * Gb, sensors)));

        // An integrated adapter has no memory of its own: its shared memory; no temperature reported, the memory alone.
        Assert.Equal("1.0 GB of 16 GB", GpuTexts.Values(Locale.En, new GpuDetail("x", 10, null, 0, Gb, 16 * Gb, default)));

        // Nothing read: an empty line, never the adapter's name.
        Assert.Equal(string.Empty, GpuTexts.Values(Locale.En, new GpuDetail("NVIDIA", null, null, 8 * Gb, null, 16 * Gb, default)));
        Assert.Equal(string.Empty, GpuTexts.Values(Locale.En, null));
    }
}
