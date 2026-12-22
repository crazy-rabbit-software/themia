using Themia.Sdk.Bases.Head;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.NetworkAdapters.Tests;

/// <summary>
/// [S-17472] [S-17473] The network adapters list as the device item list: an adapter as an item, which adapters it shows and in
/// what order, its page's choice of them, and its sizing, the USB sticks' list's.
/// </summary>
public sealed class NetworkAdaptersTests
{
    private const double Mb = 1024 * 1024;

    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("networkAdapters"));

    private static readonly InterfaceRate Wifi = new("{W}", "Wi-Fi", 3.4 * Mb, 0.28 * Mb, 100, 10, AdapterMedium.Wireless, LinkBitsPerSecond: 1_201_000_000);
    private static readonly InterfaceRate Vpn = new("{V}", "Office VPN", 42 * 1024, 6 * 1024, 50, 5, AdapterMedium.Other);
    private static readonly InterfaceRate Switch = new("{S}", "vEthernet (WSL)", 0, 0, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 10_000_000_000);
    private static readonly InterfaceRate Idle = new("{I}", "Bluetooth Network Connection", 0, 0, 0, 0, AdapterMedium.Other);

    private static readonly ThroughputSample Sample = new(3.4 * Mb, 0.28 * Mb, [Wifi, Vpn, Switch, Idle], 150, 15);

    private static readonly Dictionary<string, string> Addresses = new() { ["{W}"] = "192.168.1.42", ["{V}"] = "10.8.0.12", ["{S}"] = "172.27.240.1" };

    [Fact]
    public void S17472_an_adapter_is_a_device_item_its_glyph_name_address_and_link_and_its_download_at_the_end()
    {
        var item = DeviceItems.Adapter(Locale.En, Wifi, "192.168.1.42");

        Assert.Equal(("{W}", "Wi-Fi", Glyphs.Wifi), (item.Id, item.Title, item.Lead!.Glyph));
        Assert.Equal("192.168.1.42 · 1.2 Gbps", item.Subtitle);
        Assert.Equal((ItemEndKind.Reading, "3.4", " MB/s"), (item.End!.Kind, item.End.Value, item.End.Unit));
        Assert.Null(item.Bar);
        Assert.Contains("Wi-Fi", item.Tooltip, StringComparison.Ordinal);
        Assert.Contains("192.168.1.42", item.Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S17472_without_traffic_it_reads_zero_without_an_address_its_line_is_its_link_or_none()
    {
        var idle = DeviceItems.Adapter(Locale.En, Switch, null);
        Assert.Equal("10 Gbps", idle.Subtitle);
        Assert.Equal("0", idle.End!.Value);
        Assert.False(idle.Absent);

        var bare = DeviceItems.Adapter(Locale.En, Vpn, null);
        Assert.Equal(string.Empty, bare.Subtitle);
        Assert.False(bare.Has(ItemPart.Subtitle));
    }

    [Theory]
    [InlineData(AdapterMedium.Wireless)]
    [InlineData(AdapterMedium.Ethernet)]
    [InlineData(AdapterMedium.Cellular)]
    [InlineData(AdapterMedium.Other)]
    public void S17472_the_lead_is_the_adapters_kind(AdapterMedium medium)
    {
        var expected = medium switch
        {
            AdapterMedium.Wireless => Glyphs.Wifi,
            AdapterMedium.Ethernet => Glyphs.Ethernet,
            AdapterMedium.Cellular => Glyphs.Signal,
            _ => Glyphs.Network,
        };
        Assert.Equal(expected, DeviceItems.Adapter(Locale.En, Wifi with { Medium = medium }, null).Lead!.Glyph);
    }

    [Fact]
    public void S17473_it_lists_every_adapter_with_an_address_or_traffic_busiest_first_hidden_ones_left_out_the_users_order_first()
    {
        var config = new NetworkAdaptersConfig();
        Assert.Equal(["{W}", "{V}", "{S}"], NetworkAdaptersRules.Arrange(Sample, Addresses, config).Select(a => a.Id));

        config.Order = ["{S}"];
        config.Hidden = ["{v}", "{gone}"];
        Assert.Equal(["{S}", "{W}"], NetworkAdaptersRules.Arrange(Sample, Addresses, config).Select(a => a.Id));
    }

    [Fact]
    public void S17472_none_to_show_keeps_the_face_one_item_saying_no_connection()
    {
        var items = NetworkAdaptersRules.Items(Locale.En, Sample with { Interfaces = [] }, Addresses, new NetworkAdaptersConfig());
        var face = Assert.Single(items);
        Assert.Equal((string.Empty, "No connection", Glyphs.Network), (face.Title, face.Subtitle, face.Lead!.Glyph));
        Assert.True(face.Absent);

        // [S-19973] An icon cell has no line under the name: why is the name.
        foreach (var style in new[] { ItemStyle.Grid, ItemStyle.RowList })
        {
            face = Assert.Single(NetworkAdaptersRules.Items(Locale.En, Sample with { Interfaces = [] }, Addresses, new NetworkAdaptersConfig { Style = style }));
            Assert.Equal(("No connection", string.Empty), (face.Title, face.Subtitle));
        }
    }

    [Fact]
    public void S17473_its_page_lists_the_adapters_windows_has_each_ticked_until_unticked()
    {
        var saves = 0;
        var config = new NetworkAdaptersConfig();
        var menu = new WidgetMenuLines(() => saves++);
        NetworkAdaptersModule.Lines(menu, config, [new("{E}", "Ethernet", AdapterMedium.Ethernet, false), new("{W}", "Wi-Fi", AdapterMedium.Wireless, true)]);

        var shown = Assert.IsType<SettingsSubmenu>(menu.Lines[0]);
        var items = shown.Lines.Cast<SettingsItem>().ToList();
        Assert.Equal(["Wi-Fi", "Ethernet"], items.Select(i => i.Text));
        Assert.Equal([Glyphs.Wifi, Glyphs.Ethernet], items.Select(i => i.Glyph));
        Assert.All(items, i => Assert.Equal(Glyphs.Checked, i.Tools[0].Glyph));

        items[1].Tools[0].Run!();
        Assert.Equal(["{E}"], config.Hidden);
        Assert.Equal(1, saves);

        // [S-19927] The list's own lines are the Layout tab's.
        Assert.Equal([Str.Items_Shown.Text()], menu.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], menu.StyleLines.Select(l => l.Text));
    }

    [Fact]
    public void S17473_its_config_is_repaired_and_copied_whole()
    {
        var config = new NetworkAdaptersConfig { Hidden = ["{A}", "", "{a}"], Order = ["{B}"], Density = (ItemDensity)9, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, Style = ItemStyle.Grid, ColumnTitles = false, HiddenParts = [ItemPart.Subtitle] };
        Assert.Equal(3, config.Repair().Count);
        Assert.Equal(["{A}"], config.Hidden);
        Assert.Equal(ItemDensity.Regular, config.Density);
        config.Density = ItemDensity.Compact;

        var copy = Assert.IsType<NetworkAdaptersConfig>(config.Clone());
        Assert.Equal((config.Style, config.Density, config.IconLayout, config.IconSize, config.ColumnTitles), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize, copy.ColumnTitles));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: true), copy.Cells());
        Assert.Equal(config.Hidden, copy.Hidden);
        Assert.Equal(config.Order, copy.Order);
        Assert.Equal(config.HiddenParts, copy.HiddenParts);
        Assert.NotSame(config.Hidden, copy.Hidden);
    }

    [Fact]
    public void S17472_WR19_its_sizing_is_the_usb_sticks_lists_in_every_kind_of_list()
    {
        var drives = ModuleCatalog.Of(new WidgetId("drives"));
        foreach (var style in ItemStyles.Kinds.Select(k => (ItemStyle)k.Value))
        {
            var adapters = Kind.SizingOf(new NetworkAdaptersConfig { Style = style });
            var sticks = drives.SizingOf(new DrivesConfig { Shows = DrivesShows.UsbSticks, Style = style });
            Assert.Equal(sticks.Natural, adapters.Natural);
            Assert.Equal(sticks.Min, adapters.Min);
        }

        Assert.Equal((300.0, HeadLayout.NaturalBand + 180), (Kind.SizingOf().Natural.Width, Kind.SizingOf().Natural.Height));
        Assert.Equal(HeadLayout.NaturalBand + 60, Kind.SizingOf().Min.Height);
    }

    [Fact]
    public void S20412_the_rolled_up_head_counts_the_shown_adapters_with_an_address()
    {
        static InterfaceRate Rate(string id, long down = 0) => new(id, id, 0, 0, down, 0);
        var sample = new ThroughputSample(0, 0, [Rate("{A}"), Rate("{B}"), Rate("{C}", 10), Rate("{D}")], 10, 0);
        var addresses = new Dictionary<string, string> { ["{A}"] = "10.0.0.2", ["{B}"] = "10.0.0.3" };

        // {C} is listed for its traffic but has no address now; {D} is not listed.
        Assert.Equal(2, NetworkAdaptersRules.Connected(sample, addresses, new NetworkAdaptersConfig()));
        Assert.Equal(1, NetworkAdaptersRules.Connected(sample, addresses, new NetworkAdaptersConfig { Hidden = ["{B}"] }));
    }

    [Fact]
    public void S17472_it_reads_the_addresses_and_the_throughput()
        => Assert.Equal([FeedKey.Create(SystemSource.LocalAddresses), FeedKey.Create(SystemSource.Network)], SystemInterests.For(new NetworkAdaptersConfig(), @"C:\").Feeds);
}
