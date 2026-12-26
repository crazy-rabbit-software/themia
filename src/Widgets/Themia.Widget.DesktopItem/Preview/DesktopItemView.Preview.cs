using Themia.App.Shell.Gallery;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-5605] [S-9513] Debug renders only ([S-1917]): one real-looking icon per state, never one of the user's.
/// <para>
/// Desktop items: <c>document</c>, <c>folder</c>, <c>link</c> (a shortcut file, no arrow: [S-5512]), <c>thisPc</c>,
/// <c>recycleBin</c>, <c>twoWords</c> (a name of two words on its two lines, [S-5606]), <c>longName</c> (cut
/// at two lines), and the interaction states <c>hover</c>, <c>selected</c>, <c>selectedHover</c>,
/// <c>inactive</c>, <c>focus</c>, <c>editing</c> (the rename box; <c>editingLong</c> on the long name, [S-13950]), <c>dropTarget</c>, <c>cut</c>, <c>hidden</c>.
/// This PC and the Recycle Bin are the shell's own (every PC has them); the files and the link are names on
/// no disk, so the shell draws their type's icon, the same on every machine.
/// </para>
/// <para>
/// Own icons: <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>); <c>web</c> a web address (no
/// favicon is fetched in a render: its globe), <c>ownFolder</c> and <c>app</c> Windows' own, <c>settings</c> a
/// Settings page, <c>layout</c> an app layout of three panes, <c>emoji</c> an icon of the user's,
/// <c>ownTwoWords</c> and <c>ownLongName</c> the names, <c>missing</c> a target that is gone, <c>refused</c>
/// one the rule refuses, <c>waiting</c> one that opens nothing yet, and <c>ownSelected</c>, <c>ownInactive</c>,
/// <c>ownFocus</c>, <c>ownEditing</c>, <c>ownDropTarget</c>; <c>drive…</c> and <c>device…</c> the icon of a made-up drive and device. A fixture is applied, never saved.
/// </para>
/// </summary>
internal sealed partial class DesktopItemView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } =
    [
        "sample", "document", "folder", "link", "thisPc", "recycleBin", "twoWords", "longName",
        "hover", "selected", "selectedHover", "inactive", "focus", "editing", "editingLong", "dropTarget", "cut", "hidden",
        "web", "ownFolder", "app", "settings", "layout", "emoji", "ownTwoWords", "ownLongName", "missing", "refused", "waiting",
        "ownSelected", "ownInactive", "ownFocus", "ownEditing", "ownDropTarget",
        "drive", "driveSystem", "driveFull", "driveShare", "driveAway", "driveSelected", "driveWaiting", "driveBusy",
        "device", "deviceLow", "deviceNoReading", "deviceAway", "deviceLongName", "deviceWaiting",
        "deviceMouse", "deviceKeyboard", "devicePen", "deviceController", "devicePhone", "deviceWatch", "deviceUnknown", "deviceCharging", "driveShareAway", "driveEditing", "deviceUnread", "driveFullLongName",
        "wifi", "wifiConnecting", "wifiAway", "wifiOff", "wifiWaiting", "ethernet", "ethernetAway", "cellular", "vpn",
    ];

    public async Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                await ShowSampleAsync().ConfigureAwait(true);
                return;

            // ---- desktop items ----
            case "document" or "hover" or "selected" or "selectedHover" or "inactive" or "focus" or "editing" or "cut":
                ShowItem(SampleDocument, state);
                break;
            case "folder" or "dropTarget" or "twoWords":
                ShowItem(new(@"C:\Users\Public\Desktop\Holiday photos", "Holiday photos", DesktopItemKind.Folder), state);
                break;
            case "hidden":
                ShowItem(new(@"C:\Users\Public\Desktop\desktop notes.txt", "desktop notes.txt", DesktopItemKind.File, Hidden: true), state);
                break;
            case "link":
                ShowItem(new(@"C:\Users\Public\Desktop\Notes.lnk", "Notes", DesktopItemKind.Shortcut), state);
                break;
            case "thisPc":
                ShowItem(new("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "This PC", DesktopItemKind.ShellItem), state);
                break;
            case "recycleBin":
                ShowItem(new("::{645FF040-5081-101B-9F08-00AA002F954E}", "Recycle Bin", DesktopItemKind.ShellItem), state);
                break;
            case "longName" or "editingLong":
                ShowItem(new(@"C:\Users\Public\Desktop\Quarterly budget review with all the departments 2026.xlsx", "Quarterly budget review with all the departments 2026.xlsx", DesktopItemKind.File), state);
                break;

            // ---- own icons ----
            case "web":
                ShowOwn(config => config.Target = "https://www.example.com/");
                break;
            case "ownFolder":
                ShowOwn(config => config.Target = @"C:\Windows");
                break;
            case "app":
                ShowOwn(config => config.Target = @"C:\Windows\notepad.exe");
                break;
            case "settings":
                ShowOwn(config => config.Target = "ms-settings:display");
                break;
            case "layout":
                ShowOwn(config =>
                {
                    config.Label = "Morning";
                    config.Layout = DemoLayout();
                });
                break;
            case "emoji":
                ShowOwn(config =>
                {
                    config.Target = @"C:\Windows\notepad.exe";
                    config.Label = "Notes";
                    config.IconEmoji = "\U0001F680";
                });
                break;
            case "ownTwoWords":
                ShowOwn(config =>
                {
                    config.Target = @"C:\Windows\notepad.exe";
                    config.Label = "Mission Planner";
                });
                break;
            case "ownLongName":
                ShowOwn(config =>
                {
                    config.Target = @"C:\Windows";
                    config.Label = "Quarterly planning documents and meeting notes";
                });
                break;
            case "missing":
                ShowOwn(config => config.Target = @"C:\Users\Public\Documents\Gone report.docx");
                _health = TargetHealth.Missing;
                PaintHealth();
                break;
            case "refused":
                ShowOwn(config => config.Target = "javascript:alert(1)");
                break;
            case "waiting":
                ShowOwn(_ => { });
                break;
            // ---- a drive, a device ([S-21760]) ----
            case "drive" or "driveSelected" or "driveEditing" or "driveBusy":
                ShowDrive(new DriveEntry(@"E:\", VolumeKind.Removable, DriveState.Ready, "Photos", "exFAT", 128_000_000_000, 41_000_000_000));
                break;
            case "driveSystem":
                ShowDrive(new DriveEntry(@"C:\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 1_000_000_000_000, 450_000_000_000));
                break;
            case "driveFull":
                ShowDrive(new DriveEntry(@"D:\", VolumeKind.Fixed, DriveState.Ready, "Games", "NTFS", 2_000_000_000_000, 90_000_000_000));
                break;
            case "driveFullLongName":
                ShowDrive(new DriveEntry(@"G:\", VolumeKind.Fixed, DriveState.Ready, "Seagate Expansion Drive", "NTFS", 2_000_000_000_000, 90_000_000_000));
                break;
            case "driveShare":
                ShowDrive(new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: 8_000_000_000_000, Free: 3_100_000_000_000, Share: @"\\nas\media"));
                break;
            case "driveAway":
                ShowThing(new DeskThing { Kind = DeskThingKind.Drive, Id = @"E:\", Name = "Photos (E:)", Volume = VolumeKind.Removable }, thing => DeskThings.Drive(Strings.Current, thing, [], read: true));
                break;
            case "driveWaiting":
                ShowThing(new DeskThing { Kind = DeskThingKind.Drive }, thing => DeskThings.Drive(Strings.Current, thing, [], read: true));
                break;
            case "device":
                ShowDevice("Headphones", BluetoothDeviceKind.Audio, connected: true, 80);
                break;
            case "deviceLow":
                ShowDevice("Travel mouse", BluetoothDeviceKind.Mouse, connected: true, 12);
                break;
            case "deviceNoReading":
                ShowDevice("Desk keyboard", BluetoothDeviceKind.Keyboard, connected: true, null);
                break;
            case "deviceAway":
                ShowDevice("Headphones", BluetoothDeviceKind.Audio, connected: false, null);
                break;
            case "deviceMouse":
                ShowDevice("Travel mouse", BluetoothDeviceKind.Mouse, connected: true, 64);
                break;
            case "deviceKeyboard":
                ShowDevice("Keychron K3", BluetoothDeviceKind.Keyboard, connected: true, 46);
                break;
            case "devicePen":
                ShowDevice("Surface Slim Pen 2", BluetoothDeviceKind.Pen, connected: true, 18);
                break;
            case "deviceController":
                ShowDevice("Xbox Wireless Controller", BluetoothDeviceKind.Gamepad, connected: true, 71);
                break;
            case "devicePhone":
                ShowDevice("Pixel 8", BluetoothDeviceKind.Phone, connected: false, null);
                break;
            case "deviceWatch":
                ShowDevice("Pixel Watch", BluetoothDeviceKind.Watch, connected: true, 55);
                break;
            case "deviceUnknown":
                ShowDevice("Scale", BluetoothDeviceKind.Unknown, connected: true, 90);
                break;
            case "deviceCharging":
                var reading = new DeviceBatteryReading("sample-pad", "Controller", DeviceKind.Gamepad, 63, DeviceBatterySource.GameController, Charging: true);
                ShowThing(DeskThings.Of([reading], reading.Id)!, thing => DeskThings.Battery(Strings.Current, thing, new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, [reading])));
                break;
            // ---- a network ([S-23220]) ----
            case "wifi":
                ShowWifi(WifiRadio.On, new WifiNetwork("Home", Connected: true, Bars: 4));
                break;
            case "wifiConnecting":
                ShowWifi(WifiRadio.On, new WifiNetwork("Home", Connected: false, Connecting: true));
                break;
            case "wifiAway":
                ShowWifi(WifiRadio.On, new WifiNetwork("Office guest network", Connected: false));
                break;
            case "wifiOff":
                ShowWifi(WifiRadio.Off, new WifiNetwork("Home", Connected: false));
                break;
            case "wifiWaiting":
                ShowThing(new DeskThing { Kind = DeskThingKind.Wifi }, thing => DeskThings.Wifi(Strings.Current, thing, NetworkLinksSnapshot.Of(NetworkLinksStatus.Ok)));
                break;
            case "ethernet":
                ShowAdapter("Ethernet", AdapterMedium.Ethernet, connected: true);
                break;
            case "ethernetAway":
                ShowAdapter("Ethernet 2", AdapterMedium.Ethernet, connected: false);
                break;
            case "cellular":
                ShowAdapter("Cellular", AdapterMedium.Cellular, connected: true);
                break;
            case "vpn":
                ShowAdapter("Work VPN", AdapterMedium.Other, connected: true);
                break;
            case "driveShareAway":
                ShowDrive(new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"));
                break;
            case "deviceUnread":
                var low = new BluetoothDeviceEntry("Travel mouse", "sample-device", true, BluetoothDeviceKind.Mouse, 12);
                ShowThing(DeskThings.Of(low), thing => DeskThings.Kept(
                    DeskThings.Bluetooth(Strings.Current, thing, BluetoothSnapshot.Of(BluetoothStatus.Failed)),
                    DeskThings.Bluetooth(Strings.Current, thing, new BluetoothSnapshot(BluetoothStatus.Ok, [low]))));
                break;
            case "deviceLongName":
                ShowDevice("Noise cancelling headphones of the meeting room on floor two", BluetoothDeviceKind.Audio, connected: true, 64);
                break;
            case "deviceWaiting":
                ShowThing(new DeskThing { Kind = DeskThingKind.Bluetooth }, thing => DeskThings.Bluetooth(Strings.Current, thing, BluetoothSnapshot.Of(BluetoothStatus.Ok)));
                break;
            case "ownSelected" or "ownInactive" or "ownFocus" or "ownEditing" or "ownDropTarget":
                ShowOwn(config => config.Target = LaunchTargets.ShellTarget("Personal"));
                break;
            default:
                return;
        }

        _fixture.Selected = state is "selected" or "selectedHover" or "inactive" or "focus" or "editing" or "editingLong" or "ownSelected" or "ownInactive" or "ownFocus" or "ownEditing" or "driveSelected" or "driveEditing";
        _fixture.Inactive = state is "inactive" or "ownInactive";
        _fixture.Focused = state is "focus" or "ownFocus";
        _fixture.Renaming = state is "editing" or "editingLong" or "ownEditing" or "driveEditing";
        _fixture.DropTarget = state is "dropTarget" or "ownDropTarget";
        _fixture.Faded = state is "cut" or "hidden";
        _hovered = state is "hover" or "selectedHover";
        if (state == "driveBusy" && _heldFace is { } held)
        {
            _heldFace = held with { Shows = held.Tile with { Busy = true } };
        }

        Render();
        await _iconLoad.ConfigureAwait(true);
    }

    /// <summary>Draw <paramref name="item"/> as a desktop item at rest.</summary>
    private void ShowItem(Themia.Sdk.DesktopItem item, string state)
    {
        _ = state;
        _fixture.Rest(item);
        Changed();
    }

    /// <summary>[S-1405] A demo app layout: Notepad on the left 60 %, Explorer over the Windows folder on the right. Never launched.</summary>
    private static LayoutNode DemoLayout() => new()
    {
        Id = "r",
        Kind = LayoutNodeKind.Split,
        Direction = SplitDirection.Vertical,
        Ratio = 0.6,
        A = Pane("p1", LayoutSource.App, @"C:\Windows\notepad.exe"),
        B = new LayoutNode
        {
            Id = "s",
            Kind = LayoutNodeKind.Split,
            Direction = SplitDirection.Horizontal,
            Ratio = 0.5,
            A = Pane("p2", LayoutSource.App, @"C:\Windows\explorer.exe"),
            B = Pane("p3", LayoutSource.Folder, @"C:\Windows"),
        },
    };

    private static LayoutNode Pane(string id, LayoutSource source, string target) => new()
    {
        Id = id,
        Kind = LayoutNodeKind.Pane,
        Assignment = new LayoutAssignment { Source = source, Target = target },
    };
}
