using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-11850] [S-9513] The desktop icon's sample, the add page's picture of its tile: an own icon on
/// Windows' own Documents location, which every PC has, so the shell draws the same icon on every
/// machine and nothing is fetched. Applied to this view alone, never saved; never an item of the
/// user's desktop.
/// </summary>
internal sealed partial class DesktopItemView : IWidgetSample
{
    /// <summary>[S-5605] A document named on no disk, so the shell draws its type's icon: the desktop item a preview draws.</summary>
    internal static Themia.Sdk.DesktopItem SampleDocument => new(@"C:\Users\Public\Desktop\Report.docx", "Report.docx", DesktopItemKind.File);

    public async Task ShowSampleAsync()
    {
        // [S-23223] Each tile draws what it makes: an icon that stands for a thing a made-up one of its kind, never this PC's.
        switch (_config.Thing?.Kind)
        {
            case DeskThingKind.Drive:
                ShowDrive(new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: 8_000_000_000_000, Free: 3_100_000_000_000, Share: @"\\nas\media"));
                break;
            case DeskThingKind.Bluetooth or DeskThingKind.Battery:
                ShowDevice("Headphones", BluetoothDeviceKind.Audio, connected: true, 80);
                break;
            case DeskThingKind.Wifi:
                ShowWifi(WifiRadio.On, new WifiNetwork("Home", Connected: true, Bars: 4));
                break;
            case DeskThingKind.Adapter:
                ShowAdapter("Ethernet", AdapterMedium.Ethernet, connected: true);
                break;
            default:
                ShowOwn(config => config.Target = LaunchTargets.ShellTarget("Personal"));
                break;
        }

        // A picture is taken at once: the location's icon (the shell's, cached once fetched) is in it.
        await _iconLoad.ConfigureAwait(true);
    }

    /// <summary>[S-23772] A made-up network's traffic now, and its last minute: a download that begins, ends and begins again.</summary>
    private static readonly InterfaceRate SampleRate = new("sample-adapter", "Ethernet", 3_600_000, 250_000, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 1_000_000_000);

    private static readonly IReadOnlyList<SeriesPoint> SampleCourse = [.. Enumerable.Range(0, 60).Select(t =>
    {
        var down = 3_600_000 * Math.Max(0.04, Math.Sin(t * 0.17) * (0.8 + (0.2 * Math.Sin(t * 1.9))));
        return new SeriesPoint(down, 40_000 + (down * 0.12));
    })];

    /// <summary>Draw an own icon: a copy of the card's config (its name lines, its click) changed by <paramref name="set"/>; nothing is stored.</summary>
    private void ShowOwn(Action<DesktopItemConfig> set)
    {
        var shown = new DesktopItemConfig { LabelLines = _config.LabelLines, ClickMode = _config.ClickMode, HeldLook = _config.HeldLook };
        _heldFace = null;
        set(shown);
        _config = shown;
        _fixture.Rest(null);
        Changed();
    }

    /// <summary>[S-21760] Draw the icon of a made-up drive, never one of this PC's.</summary>
    private void ShowDrive(DriveEntry drive) => ShowThing(DeskThings.Of(Strings.Current, drive), thing => DeskThings.Drive(Strings.Current, thing, [drive], read: true));

    /// <summary>[S-21760] Draw the icon of a made-up device.</summary>
    private void ShowDevice(string name, BluetoothDeviceKind kind, bool connected, int? battery)
    {
        var device = new BluetoothDeviceEntry(name, "sample-device", connected, kind, battery);
        ShowThing(DeskThings.Of(device), thing => DeskThings.Bluetooth(Strings.Current, thing, new BluetoothSnapshot(BluetoothStatus.Ok, [device])));
    }

    /// <summary>[S-23220] Draw the icon of a made-up Wi-Fi network.</summary>
    private void ShowWifi(WifiRadio radio, WifiNetwork network)
        => ShowThing(DeskThings.Of(network), thing => DeskThings.Wifi(Strings.Current, thing, new NetworkLinksSnapshot(NetworkLinksStatus.Ok, radio, [network], [])));

    /// <summary>[S-23220] Draw the icon of a made-up network adapter.</summary>
    private void ShowAdapter(string name, AdapterMedium medium, bool connected)
    {
        var adapter = new NetworkAdapterEntry("sample-adapter", name, medium, connected);
        ShowThing(DeskThings.Of(adapter), thing => DeskThings.Adapter(Strings.Current, thing, new NetworkLinksSnapshot(NetworkLinksStatus.Ok, WifiRadio.On, [], [adapter])));
    }

    private void ShowThing(DeskThing thing, Func<DeskThing, DeskThingFace> face) => ShowOwn(config =>
    {
        config.Thing = thing;
        _heldFace = face(thing);
    });
}
