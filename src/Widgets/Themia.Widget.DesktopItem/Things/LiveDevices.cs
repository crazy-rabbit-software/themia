using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>[S-21760] A drive: the host's walk, and while it is there and drawn the disk samples its lists read, so its glyph lights as it works ([S-23771]).</summary>
internal sealed class LiveDrive(IWidgetHost host) : LiveThing(host)
{
    private readonly WatchSlot<DiskSnapshot> _disks = new();

    protected override void Begin(Ticker ticker) => Hold(Host.Drives.Watch(ticker, Changed));

    public override DeskThingFace Face(Locale locale)
        => DeskThings.Working(
            DeskThings.Drive(locale, Thing, Host.Drives.Drives, Host.Drives.HasValue),
            _disks.HasValue && _disks.Value.Activity?.Rates is { } rates ? DiskRules.RatesFor(Thing.Id, rates) : null);

    public override void Follow(DeskThingFace? face, bool row)
        => _disks.HoldWhile(Host.System, Sources.DiskActivity, !row && face is { State: DeskThingState.Here, Picture.Drive.Kind: not VolumeKind.Network }, _ => Changed());

    /// <summary>[S-21763] A removable drive that is there is ejected, by the shell's own.</summary>
    public override IReadOnlyList<FileCommand> Commands => DeskThings.CanEject(Thing.Id, Host.Drives.Drives) ? [FileCommand.Eject] : [];

    public override void Run(FileCommand command)
    {
        if (command != FileCommand.Eject)
        {
            base.Run(command);
        }

        Host.Launcher.Eject(Thing.Id);
    }

    public override void Dispose()
    {
        _disks.Release();
        base.Dispose();
    }
}

/// <summary>[S-21760] A paired device. One that waits to be chosen reads both feeds of devices, so its page has them to offer ([S-21763]).</summary>
internal sealed class LiveBluetooth(IWidgetHost host) : LiveThing(host)
{
    protected override void Begin(Ticker ticker)
    {
        Hold(Host.Bluetooth.Watch(ticker, signal: false, Changed));
        if (!Thing.Chosen)
        {
            Hold(Host.DeviceBatteries.Watch(ticker, Changed));
        }
    }

    public override DeskThingFace Face(Locale locale) => DeskThings.Bluetooth(locale, Thing, Host.Bluetooth.Last);

    public override DeviceKind? Listed => DeskThings.KindOf(Thing, Host.Bluetooth.Last);
}

/// <summary>[S-21760] A device only its battery is known of.</summary>
internal sealed class LiveBattery(IWidgetHost host) : LiveThing(host)
{
    protected override void Begin(Ticker ticker)
    {
        if (!Thing.Chosen)
        {
            Hold(Host.Bluetooth.Watch(ticker, signal: false, Changed));
        }

        Hold(Host.DeviceBatteries.Watch(ticker, Changed));
    }

    public override DeskThingFace Face(Locale locale) => DeskThings.Battery(locale, Thing, Host.DeviceBatteries.Last);

    public override DeviceKind? Listed => DeskThings.KindOf(Thing, Host.DeviceBatteries.Last);
}
