using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Gpu.Tests;

/// <summary>[S-18903] The GPU card's title: the adapter named only where there are several.</summary>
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
}
