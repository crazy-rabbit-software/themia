#if DEBUG
using Themia.App.Services;
using Themia.App.Services.Devices;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23460] Debug only: a made-up PC's drives, devices and networks for Add icon in a render or a check, never this PC's.</summary>
internal static class SampleThings
{
    public static ThingFeeds Feeds { get; } = new(new SampleDrives(), new Bluetooth(), new Batteries(), new Networks(), new Readings(), new NoPower(), Live: false);

    private sealed class SampleDrives : IDrives
    {
        public IReadOnlyList<DriveEntry> Drives { get; } =
        [
            new(@"C:\", VolumeKind.Fixed, DriveState.Ready, "Windows", Total: 1_000_000_000_000, Free: 412_000_000_000),
            new(@"E:\", VolumeKind.Removable, DriveState.Ready, "Photos", Total: 64_000_000_000, Free: 21_000_000_000),
            new(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: 8_000_000_000_000, Free: 3_100_000_000_000, Share: @"\\nas\media"),
        ];

        public bool HasValue => true;

        public IDisposable Watch(Ticker ticker, Action onChanged) => new Nothing();

        public void Refresh()
        {
            // ignore: a made-up PC's drives never change.
        }
    }

    private sealed class Bluetooth : IBluetoothDevices
    {
        public BluetoothSnapshot Last { get; } = new(BluetoothStatus.Ok,
        [
            new("Headphones", "sample-headphones", Connected: true, BluetoothDeviceKind.Audio, 80),
            new("Mouse", "sample-mouse", Connected: true, BluetoothDeviceKind.Mouse, 45),
            new("Keyboard", "sample-keyboard", Connected: false, BluetoothDeviceKind.Keyboard, null),
        ]);

        public bool Busy => false;

        public IDisposable Watch(Ticker ticker, bool signal, Action onChanged) => new Nothing();

        public void Refresh()
        {
            // ignore: a made-up PC's devices never change.
        }
    }

    private sealed class Batteries : IDeviceBatteries
    {
        public DeviceBatterySnapshot Last { get; } = new(DeviceBatteryStatus.Ok, []);

        public bool Busy => false;

        public IDisposable Watch(Ticker ticker, Action onChanged) => new Nothing();

        public void Refresh()
        {
            // ignore: a made-up PC's batteries never change.
        }
    }

    private sealed class Networks : INetworkLinks
    {
        public NetworkLinksSnapshot Last { get; } = new(
            NetworkLinksStatus.Ok,
            WifiRadio.On,
            [new WifiNetwork("Home", Connected: true, Bars: 4), new WifiNetwork("Office", Connected: false), new WifiNetwork("Cafe", Connected: false)],
            [new NetworkAdapterEntry("sample-ethernet", "Ethernet", AdapterMedium.Ethernet, true), new NetworkAdapterEntry("sample-wifi", "Wi-Fi", AdapterMedium.Wireless, true)]);

        public IDisposable Watch(Ticker ticker, Action onChanged) => new Nothing();

        // ignore: a made-up PC joins and leaves no network.
        public Task ConnectAsync(string name) => Task.CompletedTask;

        // ignore: as above.
        public Task DisconnectAsync(string name) => Task.CompletedTask;
    }

    private sealed class Readings : IReadingFacts
    {
        public DeskReadingFacts Last { get; } = new(Battery: true, CpuTemperature: true, GpuTemperature: true);

        public IDisposable Ask(Action onChanged) => new Nothing();
    }

    private sealed class NoPower : IPowerBackend
    {
        public bool CanHibernate => true;

        public PowerOutcome Run(Themia.Core.Model.PowerAction action) => throw new InvalidOperationException("a made-up PC runs no power action");
    }

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
            // ignore: nothing is watched.
        }
    }
}
#endif
