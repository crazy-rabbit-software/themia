using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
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

    private static readonly IReadOnlyList<Contact> People = [new() { Id = "1", AccountId = "work", Name = "Ada Byron" }, new() { Id = "2", AccountId = "home", Name = "Grace Hopper" }];

    private static IReadOnlyList<SettingsLine> Lines(DesktopItemConfig config, IReadOnlyList<DriveEntry>? drives = null, IReadOnlyList<AccountInfo>? accounts = null)
    {
        var menu = new WidgetMenuLines(() => { });
        ThingMenu.Lines(menu, config, new ThingLists(drives ?? Drives, () => Paired, _ => new Nothing(), () => Batteries, _ => new Nothing(), () => Joined, _ => new Nothing(), () => [new(0, "First card", "a", 0, 0), new(1, "Second card", "b", 0, 0)], _ => accounts ?? [], _ => Task.FromResult(People)));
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
        Assert.DoesNotContain(Lines(config), l => l.Text == DesktopItemStr.DesktopItem_NameLines.Text() || l.Text == Str.Items_OpenWith_Always.Text());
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
    public void S24063_a_readings_page_asks_which_and_of_what_it_can_be()
    {
        static DesktopItemConfig Of(DeskReading reading) => new() { Thing = DeskThings.Of(Locale.En, reading) };

        var waiting = new DesktopItemConfig { Thing = new DeskThing { Kind = DeskThingKind.Reading } };
        Assert.True(waiting.OpensNothing);
        Assert.True(Lines(waiting)[0].SetsUp);
        Assert.Equal(2, Lines(waiting).Count);

        Assert.Equal(2, Lines(Of(DeskReading.Memory)).Count);
        foreach (var reading in new[] { DeskReading.Ping, DeskReading.Gpu, DeskReading.GpuTemperature, DeskReading.Network })
        {
            Assert.Equal(3, Lines(Of(reading)).Count);
        }
    }

    [Fact]
    public void S24073_a_switchs_and_a_power_actions_page_has_how_it_opens()
    {
        foreach (var thing in new[] { DeskThings.Of(Locale.En, Themia.Core.Model.QuickToggle.Sound), DeskThings.Of(Locale.En, PowerAction.Lock) })
        {
            var lines = Lines(new DesktopItemConfig { Thing = thing });
            Assert.True(lines[0].SetsUp);
            Assert.Contains(lines, l => l.Text == Str.Items_OpenWith_Always.Text());
        }
    }

    [Fact]
    public void S23223_each_things_icon_is_its_own_tiles()
    {
        var presets = new DesktopItemModule().Descriptor.Presets;
        foreach (var (key, kind) in new[] { ("shortcut", (DeskThingKind?)null), ("drive", DeskThingKind.Drive), ("device", DeskThingKind.Bluetooth), ("device", DeskThingKind.Battery), ("wifi", DeskThingKind.Wifi), ("adapter", DeskThingKind.Adapter), ("reading", DeskThingKind.Reading), ("toggle", DeskThingKind.Toggle), ("power", DeskThingKind.Power), ("weather", DeskThingKind.Weather), ("stock", DeskThingKind.Stock), ("rate", DeskThingKind.Rate), ("calendar", DeskThingKind.Calendar), ("mail", DeskThingKind.Mail), ("contact", DeskThingKind.Contact), ("playing", DeskThingKind.Playing) })
        {
            var config = new DesktopItemConfig { Thing = kind is { } of ? new DeskThing { Kind = of } : null };
            Assert.Equal(key, Assert.Single(presets, p => p.Holds!(config)).Key);
        }
    }

    [Fact]
    public void S24077_the_page_of_a_thing_off_the_web_asks_which_and_a_rate_asks_both_currencies()
    {
        // A place's search stands under Use my location, as on every widget about a place.
        foreach (var (kind, at) in new[] { (DeskThingKind.Weather, 1), (DeskThingKind.Stock, 0) })
        {
            var config = new DesktopItemConfig { Thing = new DeskThing { Kind = kind } };
            Assert.True(config.OpensNothing);
            Assert.True(Lines(config)[at].SetsUp);
            Assert.Equal(at + 2, Lines(config).Count);
        }

        Assert.Equal(3, Lines(new DesktopItemConfig { Thing = DeskThings.Pair("CHF", "EUR") }).Count);
    }

    [Fact]
    public async Task S24077_a_rate_s_icon_is_picked_as_a_rate_s_widget()
    {
        var config = new DesktopItemConfig { Thing = DeskThings.Pair("CHF", "EUR") };
        async Task Pick(int line, string typed, int at = 0) => (await Lines(config)[line].Search!.Find(typed, CancellationToken.None)).Lines[at].Action!();

        await Pick(0, "gbp/usd");
        Assert.Equal("GBP/USD", config.Thing!.Id);
        await Pick(1, "franc");
        Assert.Equal("GBP/CHF", config.Thing!.Id);

        // The other side's currency turns it round: until 2026-12-26 it said CHF to the default.
        await Pick(0, "chf");
        Assert.Equal("CHF/GBP", config.Thing!.Id);
    }

    [Fact]
    public void S24103_use_my_location_is_a_choice_and_off_again_the_icon_waits_for_a_place()
    {
        var config = new DesktopItemConfig { Thing = new DeskThing { Kind = DeskThingKind.Weather } };
        var use = Assert.IsType<SettingsToggle>(Lines(config)[0]);
        Assert.Equal(Str.Shell_Place_UseDevice.Text(), use.Text);
        use.Set(true);

        Assert.True(DeskThings.IsHere(config.Thing));
        Assert.False(config.OpensNothing);
        Assert.True(Lines(config)[0].Checked);
        Assert.DoesNotContain(Lines(config), l => l.Text == Str.Shell_Place_Location.Text());

        Assert.IsType<SettingsToggle>(Lines(config)[0]).Set(false);
        Assert.True(config.OpensNothing);
    }

    [Fact]
    public void S24083_the_calendar_asks_for_an_account_only_where_there_are_several()
    {
        static AccountInfo Account(string id) => new(id, Themia.Core.Accounts.HostProviders.Google, id + "@example.com", id, null, null, null);
        var config = new DesktopItemConfig { Thing = DeskThings.Calendar(Locale.En) };
        Assert.False(config.OpensNothing);

        Assert.IsType<SettingsLink>(Lines(config)[0]);
        Assert.Single(Lines(config, accounts: [Account("work")]));
        Assert.Equal(2, Lines(config, accounts: [Account("work"), Account("home")]).Count);

        // One that is signed out stays said, so it can be left.
        config.Thing = DeskThings.Calendar(Locale.En, "gone");
        Assert.Equal(2, Lines(config, accounts: [Account("work")]).Count);
    }

    [Fact]
    public async Task S24166_a_contacts_page_is_one_search_over_the_people_of_every_account()
    {
        static AccountInfo Account(string id) => new(id, Themia.Core.Accounts.HostProviders.Google, id + "@example.com", id, null, null, null);
        var config = new DesktopItemConfig { Thing = new DeskThing { Kind = DeskThingKind.Contact } };
        Assert.True(config.OpensNothing);

        // Without an account there is no one to pick: the way to the accounts is what the icon waits for.
        Assert.True(Assert.IsType<SettingsLink>(Lines(config)[0]).SetsUp);

        SettingsSearch Search() => Assert.IsType<SettingsSearch>(Lines(config, accounts: [Account("work"), Account("home")])[0]);
        Assert.True(Search().SetsUp);
        Assert.Equal(["Ada Byron", "Grace Hopper"], (await Search().Find(string.Empty, default)).Lines.Select(l => l.Text));
        Assert.Single((await Search().Find(" hop ", default)).Lines).Action!();

        Assert.Equal(("2", "home", "Grace Hopper"), (config.Thing!.Id, config.Thing.Which, config.Thing.Name));
        Assert.Equal("Grace Hopper", Search().Value);
        Assert.Equal([false, true], (await Search().Find(string.Empty, default)).Lines.Select(l => l.Checked));
        Assert.Equal(2, Lines(config, accounts: [Account("work")]).Count);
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
