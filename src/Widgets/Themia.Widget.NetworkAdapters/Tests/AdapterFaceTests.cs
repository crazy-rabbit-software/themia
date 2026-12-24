using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.NetworkAdapters.Tests;

/// <summary>[S-22175] The words of the adapter list's small forms.</summary>
public sealed class AdapterFaceTests
{
    private const double Mb = 1024 * 1024;

    [Fact]
    public void S22175_the_first_adapters_download_in_the_width_of_the_widest_and_no_level()
    {
        var face = AdapterFace.Of(Locale.En, [new("{W}", "Wi-Fi", 3.4 * Mb, 286 * 1024, 0, 0), new("{E}", "Ethernet", 0, 0, 0, 0)], ItemStyle.DenseList);
        var reading = face.Reading!;
        Assert.Equal(("Wi-Fi", "3.4 MB/s", "3.4", MeterWords.RateHeld(Locale.En)), (reading.Name, reading.Figure, reading.Bare, reading.Hold));
        Assert.Equal((null, null), (reading.Level, reading.Note));
        Assert.Equal(["Ethernet"], face.Others);
        Assert.Equal(40, face.Row);
    }

    [Fact]
    public void S22175_at_rest_it_is_idle()
    {
        var reading = AdapterFace.Of(Locale.En, [new("{E}", "Ethernet", 0, 0, 0, 0)], ItemStyle.DenseList).Reading!;
        Assert.Equal(("Idle", "0", ColourRole.TextSecondary, MeterWords.RateHeld(Locale.En)), (reading.Figure, reading.Bare, reading.Role, reading.Hold));
    }

    public static TheoryData<ItemStyle> Sizes => [ItemStyle.ColumnList, ItemStyle.DenseList, ItemStyle.List];

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22170_S22175_a_larger_card_never_says_less_of_the_first_adapter(ItemStyle style)
    {
        const string Address = "192.168.1.42";
        InterfaceRate wifi = new("{W}", "Wi-Fi", 3.4 * Mb, 286 * 1024, 2_861L << 20, 318L << 20, AdapterMedium.Wireless, LinkBitsPerSecond: 1_201_000_000);
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            foreach (var adapter in new[] { wifi, wifi with { Down = 0, Up = 0 }, wifi with { Down = 0 }, wifi with { LinkBitsPerSecond = 0, SessionDown = 0, SessionUp = 0 } })
            {
                Item Item(double width) => AdapterRows.Of(locale, adapter, Address, style, width);
                var word = MeterWord.Of(MeterWords.Rate(locale, adapter.Down));
                var session = NetworkAdaptersStr.NetworkAdapters_Row_Session.Format(locale, ("moved", string.Empty)).Trim();
                ListWalk.Contain($"{adapter} {locale} {style}", AdapterFace.Of(locale, [adapter, wifi], style), Item, style, AdapterRows.Shape([], style), [adapter.Name],
                    new("its download", AdapterRows.Idle(adapter) ? [NetworkAdaptersStr.NetworkAdapters_Row_Idle.Text(locale), "0"] : [word.Value, MeterWords.RateFigure(locale, adapter.Down).Least!]),
                    new("its upload", MeterWords.Rate(locale, adapter.Up)),
                    new("its address", Address),
                    new("its link", NetworkDetailRules.LinkSpeed(locale, wifi.LinkBitsPerSecond)),
                    new("its share in use", AdapterRows.InUse(locale, adapter) ?? "-"),
                    new("what it moved", MeterWords.Amount(locale, wifi.SessionDown)),
                    new("this session", session));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22170_a_running_rate_changes_none_of_an_adapters_parts(ItemStyle style)
        => ListWalk.Same("adapter", style, [.. new[] { 2_000.0, 9.9 * Mb, 888 * Mb }.SelectMany(down => new[] { 2_000.0, 888 * Mb }.Select(up =>
            (Func<double, Item>)(width => AdapterRows.Of(Locale.En, new("{W}", "Wi-Fi", down, up, 2_861L << 20, 318L << 20, AdapterMedium.Wireless), "192.168.1.42", style, width))))]);
}
