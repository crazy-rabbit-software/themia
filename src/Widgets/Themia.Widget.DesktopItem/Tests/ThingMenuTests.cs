using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DesktopItem.Tests;

/// <summary>[S-21766] The page of an icon that stands for a drive or a device.</summary>
public sealed class ThingMenuTests
{
    private const ulong Gb = 1_000_000_000;

    private static readonly DriveEntry[] Drives =
    [
        new(@"C:\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 1000 * Gb, 400 * Gb),
        new(@"E:\", VolumeKind.Removable, DriveState.Ready, "Photos", "exFAT", 128 * Gb, 41 * Gb),
    ];

    private static readonly BluetoothSnapshot Paired = new(BluetoothStatus.Ok,
        [new("Headphones", "bt-1", true, BluetoothDeviceKind.Audio, 80), new("Desk keyboard", "bt-2", false, BluetoothDeviceKind.Keyboard, null)]);

    private static readonly DeviceBatterySnapshot Batteries = new(DeviceBatteryStatus.Ok,
        [new("pad", "Controller", DeviceKind.Gamepad, 55, DeviceBatterySource.GameController), new("bt-battery", "Headphones", DeviceKind.Audio, 80, DeviceBatterySource.GameController)]);

    private static readonly NetworkLinksSnapshot Joined = new(NetworkLinksStatus.Ok, WifiRadio.On,
        [new("Office", Connected: false), new("Home", Connected: true, Bars: 4)],
        [new("{wifi}", "Wi-Fi", AdapterMedium.Wireless, true), new("{lan}", "Ethernet", AdapterMedium.Ethernet, false)]);

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }

    private static IReadOnlyList<SettingsLine> Lines(DesktopItemConfig config, IReadOnlyList<DriveEntry>? drives = null)
    {
        var menu = new WidgetMenuLines(() => { });
        ThingMenu.Lines(menu, config, drives ?? Drives, () => Paired, _ => new Nothing(), () => Batteries, _ => new Nothing(), () => Joined, _ => new Nothing());
        return menu.Lines;
    }

    [Fact]
    public void S21766_a_new_icon_asks_which_drive_first()
    {
        var config = new DesktopItemConfig { Thing = new DeskThing { Kind = DeskThingKind.Drive } };

        Assert.True(config.OpensNothing);
        Assert.False(config.WaitsForTarget);
        Assert.True(Lines(config)[0].SetsUp);
        Assert.Contains(Lines(config), l => l.Text == Str.Folder_ColName.Text());
        Assert.DoesNotContain(Lines(config), l => l.Text == DesktopItemStr.DesktopItem_NameLines.Text() || l.Text == Str.Items_OpenWith.Text());
    }

    [Fact]
    public void S21766_the_devices_are_the_paired_ones_and_those_only_a_battery_is_known_of_each_once()
        => Assert.Equal(
            [("Controller", DeskThingKind.Battery), ("Desk keyboard", DeskThingKind.Bluetooth), ("Headphones", DeskThingKind.Bluetooth)],
            ThingMenu.Devices(Locale.En, Paired, Batteries).Select(d => (d.Text, d.Thing.Kind)));

    [Fact]
    public void S21766_with_bluetooth_off_the_battery_devices_are_still_offered()
        => Assert.Equal(["Controller", "Headphones"], ThingMenu.Devices(Locale.En, BluetoothSnapshot.Of(BluetoothStatus.RadioOff), Batteries).Select(d => d.Text));

    [Fact]
    public void S23223_a_networks_page_asks_which_and_has_a_name_and_no_picture()
    {
        Assert.Equal(["Home", "Office"], ThingMenu.Networks(DeskThingKind.Wifi, Joined).Select(d => d.Text));
        Assert.Equal(["Ethernet", "Wi-Fi"], ThingMenu.Networks(DeskThingKind.Adapter, Joined).Select(d => d.Text));
        foreach (var kind in new[] { DeskThingKind.Wifi, DeskThingKind.Adapter })
        {
            var config = new DesktopItemConfig { Thing = new DeskThing { Kind = kind } };
            Assert.True(config.OpensNothing);
            Assert.True(Lines(config)[0].SetsUp);
            Assert.Equal(2, Lines(config).Count);
        }
    }

    [Fact]
    public void S23223_each_things_icon_is_its_own_tiles()
    {
        var presets = new DesktopItemModule().Descriptor.Presets;
        foreach (var (key, kind) in new[] { ("shortcut", (DeskThingKind?)null), ("drive", DeskThingKind.Drive), ("device", DeskThingKind.Bluetooth), ("device", DeskThingKind.Battery), ("wifi", DeskThingKind.Wifi), ("adapter", DeskThingKind.Adapter) })
        {
            var config = new DesktopItemConfig { Thing = kind is { } of ? new DeskThing { Kind = of } : null };
            Assert.Equal(key, Assert.Single(presets, p => p.Holds!(config)).Key);
        }
    }

    [Fact]
    public void S21764_a_thing_has_no_target_and_its_name_one_line()
    {
        var config = new DesktopItemConfig { Thing = DeskThings.Of(Locale.En, Drives[1]), Target = @"C:\Tools\app.exe", LabelLines = 1 };
        Assert.NotEmpty(config.Repair());
        Assert.Equal((string.Empty, 2), (config.Target, config.LabelLines));
        Assert.Equal(@"E:\", config.Thing!.Id);
        Assert.Equal("Photos (E:)", ((DesktopItemConfig)config.Clone()).Thing!.Name);
    }
}
