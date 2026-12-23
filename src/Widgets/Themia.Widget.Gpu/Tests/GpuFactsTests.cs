using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Xunit;

namespace Themia.Widget.Gpu.Tests;

/// <summary>[S-21390] [S-21391] What the GPU card says beside the load, each fact only where the driver reports it.</summary>
public sealed class GpuFactsTests
{
    private const ulong Gb = 1UL << 30;

    private static GpuDetail Card(ulong? used = 2 * Gb, ulong total = 8 * Gb, ulong? shared = 214UL << 20, double? celsius = 53, double? fan = 2150)
        => new("NVIDIA GeForce RTX 4070 Laptop GPU", 14, used, total, shared, 16 * Gb, new GpuSensors(celsius, fan, 1605, 8001));

    private static IEnumerable<(string, string)> Rows(GpuDetail? detail) => GpuFacts.Of(Locale.En, detail).Select(f => (f.Name, f.Values.Single().Text));

    [Fact]
    public void S21390_the_facts_stand_in_the_order_a_larger_card_adds_them()
    {
        Assert.Equal([("Memory", "2.0 of 8 GB"), ("Temperature", "53 °C"), ("Shared memory", "0.2 of 16 GB"), ("Fan", "2,150 RPM")], Rows(Card()));
        Assert.Equal([0.25, null, 214.0 / (16 * 1024), null], GpuFacts.Of(Locale.En, Card()).Select(f => f.Share));
        Assert.Equal("Shared", GpuFacts.Of(Locale.En, Card(), narrow: true)[2].Name);

        // What is in use is read, what it is of stands back.
        Assert.Equal([new FactPiece("2.0", false), new FactPiece(" of 8 GB", true)], GpuFacts.Of(Locale.En, Card())[0].Values.Single().Pieces);
    }

    [Fact]
    public void S21390_what_is_not_read_has_no_row()
    {
        Assert.Equal(["Memory", "Shared memory"], GpuFacts.Of(Locale.En, Card(celsius: null, fan: null)).Select(f => f.Name));
        Assert.Equal(["Temperature", "Fan"], GpuFacts.Of(Locale.En, Card(used: null, shared: null)).Select(f => f.Name));
        Assert.Empty(GpuFacts.Of(Locale.En, Card(used: null, shared: null, celsius: null, fan: null)));
        Assert.Empty(GpuFacts.Of(Locale.En, null));

        // A fan standing still is a reading.
        Assert.Contains(("Fan", "0 RPM"), Rows(Card(fan: 0)));
    }

    [Fact]
    public void S21390_an_integrated_adapters_shared_memory_is_its_memory_and_is_said_once()
        => Assert.Equal([("Memory", "1.0 of 16 GB"), ("Temperature", "53 °C")], Rows(Card(used: null, total: 0, shared: Gb, fan: null)));

    [Fact]
    public void S21391_the_line_under_the_load_is_its_memory_and_its_temperature_each_where_read()
    {
        Assert.Equal(["2.0 of 8 GB memory, 53 °C", "2.0 of 8 GB memory"], GpuFacts.Context(Locale.En, Card()));
        Assert.Equal(["2.0 of 8 GB memory"], GpuFacts.Context(Locale.En, Card(celsius: null)));
        Assert.Equal(["53 °C"], GpuFacts.Context(Locale.En, Card(used: null)));
        Assert.Empty(GpuFacts.Context(Locale.En, Card(used: null, celsius: null)));
        Assert.Empty(GpuFacts.Context(Locale.En, null));
    }
}
