using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>[S-21766] [S-23223] The page of an icon that stands for a thing: which one, its name and a device's picture.</summary>
internal static class ThingMenu
{
    /// <summary>One thing the choice offers: a paired device, one whose battery Windows reports, a network.</summary>
    internal sealed record Device(DeskThing Thing, string Text)
    {
        /// <summary>The option's value: the feed and the id in it.</summary>
        public string Value => ValueOf(Thing);
    }

    public static void Lines(WidgetMenuLines menu, DesktopItemConfig config)
        => Lines(menu, config, DriveList.Now(), BluetoothList.Now, BluetoothList.Watch, DeviceBatteryList.Now, DeviceBatteryList.Watch, NetworkLinkList.Now, NetworkLinkList.Watch);

    /// <param name="drives">The drives Windows lists (the host's walk).</param>
    /// <param name="paired">The host's last Bluetooth pass, <paramref name="onPass"/> its passes: the page is built again when one offers others.</param>
    /// <param name="batteries">The host's last read of the batteries, <paramref name="onRead"/> its reads.</param>
    /// <param name="networks">[S-23223] The host's last read of the networks, <paramref name="onNetworks"/> its reads.</param>
    internal static void Lines(
        WidgetMenuLines menu, DesktopItemConfig config, IReadOnlyList<DriveEntry> drives,
        Func<BluetoothSnapshot> paired, Func<Action, IDisposable> onPass, Func<DeviceBatterySnapshot> batteries, Func<Action, IDisposable> onRead,
        Func<NetworkLinksSnapshot> networks, Func<Action, IDisposable> onNetworks)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(paired);
        ArgumentNullException.ThrowIfNull(batteries);
        ArgumentNullException.ThrowIfNull(networks);
        var thing = config.Thing ?? throw new ArgumentException("the icon stands for no thing", nameof(config));

        if (thing.Kind == DeskThingKind.Drive)
        {
            // [S-1862] Which one is what it waits for: the Set up button opens the page here.
            menu.Lines.Add(WidgetMenuLines.SetsUp(Drive(menu, config, thing, drives)));
        }
        else if (!thing.IsDevice)
        {
            IReadOnlyList<Device> Offered() => Networks(thing.Kind, networks());
            var offered = Offered();
            MenuFollow.Follow(menu, onNetworks, [.. offered.Select(d => (d.Value, d.Text))], () => [.. Offered().Select(d => (d.Value, d.Text))]);
            menu.Lines.Add(WidgetMenuLines.SetsUp(thing.Kind == DeskThingKind.Wifi
                ? Pick(menu, config, thing, offered, Glyphs.Wifi, DesktopItemStr.WifiIcon_Network, DesktopItemStr.WifiIcon_Setup)
                : Pick(menu, config, thing, offered, Glyphs.Ethernet, DesktopItemStr.AdapterIcon_Adapter, DesktopItemStr.AdapterIcon_Setup)));
        }
        else
        {
            IReadOnlyList<Device> Offered() => Devices(Strings.Current, paired(), batteries());
            var devices = Offered();
            IReadOnlyList<(string, string)> Shown() => [.. Offered().Select(d => (d.Value, d.Text))];
            IReadOnlyList<(string, string)> shown = [.. devices.Select(d => (d.Value, d.Text))];
            MenuFollow.Follow(menu, onPass, shown, Shown);
            MenuFollow.Follow(menu, onRead, shown, Shown);
            menu.Lines.Add(WidgetMenuLines.SetsUp(Pick(menu, config, thing, devices, Glyphs.Devices, DesktopItemStr.DeviceIcon_Device, DesktopItemStr.DeviceIcon_Setup)));
        }

        menu.Lines.Add(OwnIconMenu.Name(menu, config));
        if (thing.IsDevice)
        {
            // [S-21764] What it is, where its list does not know it: the picture alone, never the thing.
            (DeviceKind, string)[] pictures = [(DeviceKind.Unknown, DesktopItemStr.DeviceIcon_Picture_Automatic.Text()), .. ThingPictures.Kinds.Select(k => (k, PictureName(k).Text()))];
            menu.Lines.Add(menu.Choice(Glyphs.Photo, DesktopItemStr.DeviceIcon_Picture.Text(), pictures, thing.Picture ?? DeviceKind.Unknown, kind => thing.Picture = kind == DeviceKind.Unknown ? null : kind));
        }
    }

    private static DesktopItemStr PictureName(DeviceKind kind) => kind switch
    {
        DeviceKind.Audio => DesktopItemStr.DeviceIcon_Picture_Headphones,
        DeviceKind.Mouse => DesktopItemStr.DeviceIcon_Picture_Mouse,
        DeviceKind.Keyboard => DesktopItemStr.DeviceIcon_Picture_Keyboard,
        DeviceKind.Pen => DesktopItemStr.DeviceIcon_Picture_Pen,
        DeviceKind.Gamepad => DesktopItemStr.DeviceIcon_Picture_Controller,
        DeviceKind.Phone => DesktopItemStr.DeviceIcon_Picture_Phone,
        DeviceKind.Watch => DesktopItemStr.DeviceIcon_Picture_Watch,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "no picture"),
    };

    /// <summary>The drives, a chosen one not there staying offered ([S-4674]).</summary>
    private static SettingsLine Drive(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, IReadOnlyList<DriveEntry> drives)
    {
        var locale = Strings.Current;
        List<(string Value, string Text)> options = [.. drives.Select(d => (d.Root, DriveRules.Title(locale, d)))];
        if (!options.Exists(o => string.Equals(o.Value, thing.Id, StringComparison.OrdinalIgnoreCase)))
        {
            options.Insert(0, (thing.Id, thing.Chosen ? Str.WidgetsB_Settings_Disk_NotConnectedDrive.Format(("drive", DiskRules.Instance(thing.Id))) : DesktopItemStr.DriveIcon_Setup.Text()));
        }

        var held = options.First(o => string.Equals(o.Value, thing.Id, StringComparison.OrdinalIgnoreCase)).Value;
        return menu.Choice(Glyphs.Disk, Str.Details_Disk_Drive.Text(), options, held, value =>
        {
            if (drives.FirstOrDefault(d => d.Root == value) is { } drive)
            {
                config.Thing = DeskThings.Of(Strings.Current, drive);
            }
        });
    }

    /// <summary>The devices or networks, a chosen one listed no more staying offered.</summary>
    private static SettingsLine Pick(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, IReadOnlyList<Device> devices, string glyph, DesktopItemStr label, DesktopItemStr setup)
    {
        List<(string Value, string Text)> options = [.. devices.Select(d => (d.Value, d.Text))];
        var current = ValueOf(thing);
        if (!options.Exists(o => string.Equals(o.Value, current, StringComparison.OrdinalIgnoreCase)))
        {
            options.Insert(0, (current, !thing.Chosen ? setup.Text() : thing.Name.Length > 0 ? thing.Name : Str.Details_Disk_NotConnected.Text()));
        }

        var held = options.First(o => string.Equals(o.Value, current, StringComparison.OrdinalIgnoreCase)).Value;
        return menu.Choice(glyph, label.Text(), options, held, value =>
        {
            if (devices.FirstOrDefault(d => d.Value == value) is { } device)
            {
                config.Thing = device.Thing.Clone();
            }
        });
    }

    /// <summary>
    /// [S-21766] The devices an icon can stand for, by name: every paired Bluetooth one, and those whose battery Windows
    /// reports that are not among them (a controller, a mouse on its own receiver), told apart by name.
    /// </summary>
    internal static IReadOnlyList<Device> Devices(Locale locale, BluetoothSnapshot paired, DeviceBatterySnapshot batteries)
    {
        ArgumentNullException.ThrowIfNull(batteries);
        var list = new List<Device>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(DeskThing? thing)
        {
            if (thing is not null && (thing.Name.Length == 0 || names.Add(thing.Name)) && !list.Exists(d => d.Value == ValueOf(thing)))
            {
                list.Add(new(thing, thing.Name.Length > 0 ? thing.Name : Strings.Get(locale, Str.Desktop_Thing_UnknownDevice)));
            }
        }

        if (paired.Status == BluetoothStatus.Ok)
        {
            DeviceRules.Arrange(paired.Devices, connectedOnly: false, string.Empty).ForEach(device => Add(DeskThings.Of(device)));
        }

        foreach (var reading in batteries.Readings)
        {
            Add(DeskThings.Of(batteries.Readings, reading.Id));
        }

        return [.. list.OrderBy(d => d.Text, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>[S-23223] The networks an icon of <paramref name="kind"/> can stand for: every Wi-Fi one Windows has saved, or every adapter, by name.</summary>
    internal static IReadOnlyList<Device> Networks(DeskThingKind kind, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var things = kind == DeskThingKind.Wifi ? read.Wifi.Select(DeskThings.Of) : read.Adapters.Select(DeskThings.Of);
        return [.. things.Select(t => new Device(t, t.Name)).OrderBy(d => d.Text, StringComparer.CurrentCultureIgnoreCase)];
    }

    private static string ValueOf(DeskThing thing) => thing.Chosen ? $"{thing.Kind}|{thing.Id}" : string.Empty;
}
