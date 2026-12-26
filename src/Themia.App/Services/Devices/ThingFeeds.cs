using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.App.Services.Devices;

/// <summary>
/// [S-23460] What of this PC a desktop icon can stand for, as Add icon and an icon being placed read it: the host's own feeds, or a
/// render's made-up ones, so no picture of Themia shows this PC's drives, devices or networks.
/// </summary>
/// <param name="Power">Asked whether this PC can hibernate, never to run anything.</param>
/// <param name="Live">The feeds are this PC's: they are watched, and a drive has the shell's own picture.</param>
internal sealed record ThingFeeds(IDrives Drives, IBluetoothDevices Bluetooth, IDeviceBatteries Batteries, INetworkLinks Networks, IReadingFacts Readings, IPowerBackend Power, bool Live)
{
    /// <summary>The host's feeds, the ones every card reads.</summary>
    public static ThingFeeds Host => new(AppServices.Drives, BluetoothDeviceService.Shared, DeviceBatteryService.Shared, NetworkLinkService.Shared, ReadingFactsOnce.Shared, Win32PowerActions.Instance, Live: true);

    /// <summary>Watch every feed; <paramref name="onChanged"/> runs on the UI thread when one read something else. Dispose to let go of them.</summary>
    public IDisposable Watch(Ticker ticker, Action onChanged)
        => new Watches([Drives.Watch(ticker, onChanged), Bluetooth.Watch(ticker, signal: false, onChanged), Batteries.Watch(ticker, onChanged), Networks.Watch(ticker, onChanged), Readings.Ask(onChanged)]);

    /// <summary>What they last read, for the rules that offer from it.</summary>
    public DeskThingPc Pc => new(Drives.Drives, Bluetooth.Last, Batteries.Last, Networks.Last, Readings.Last, Power.CanHibernate);

    private sealed class Watches(IReadOnlyList<IDisposable> all) : IDisposable
    {
        public void Dispose()
        {
            foreach (var one in all)
            {
                one.Dispose();
            }
        }
    }
}
