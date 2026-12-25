#if DEBUG
using Themia.App.Services;
using Themia.App.Services.Brightness;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-1931] The device lists the widgets' settings pages offer, the sample PC's in place of this PC's: the drives, the Bluetooth
/// devices, the peripherals' batteries, the sound outputs, the graphics adapters and the displays, so that a picture of a page
/// never names a thing of this PC. The SDK's lists read <see cref="AppServices.Lists"/> whenever they are asked ([S-20504]): a render
/// sets it before it begins, and puts back what was there on dispose.
/// </summary>
internal sealed class SampleLists : IDisposable
{
    /// <summary>The sample day's paired devices, as the Bluetooth widget's own sample has them.</summary>
    private static readonly BluetoothSnapshot Paired = new(BluetoothStatus.Ok,
    [
        new BluetoothDeviceEntry("Surface Headphones 2", "sample:headphones", true, BluetoothDeviceKind.Audio, 80),
        new BluetoothDeviceEntry("MX Master 3S", "sample:mouse", true, BluetoothDeviceKind.Mouse, 64),
        new BluetoothDeviceEntry("Keychron K3", "sample:keyboard", true, BluetoothDeviceKind.Keyboard, 46),
        new BluetoothDeviceEntry("Surface Slim Pen 2", "sample:pen", true, BluetoothDeviceKind.Pen, 18),
        new BluetoothDeviceEntry("Pixel 8", "sample:phone", false, BluetoothDeviceKind.Phone, null),
    ]);

    private static readonly DeviceBatterySnapshot Batteries = new(DeviceBatteryStatus.Ok,
    [
        new("sample:headphones", "Surface Headphones 2", DeviceKind.Audio, 80, DeviceBatterySource.BluetoothProperty),
        new("sample:mouse", "MX Master 3S", DeviceKind.Mouse, 64, DeviceBatterySource.DeviceContainer),
        new("sample:keyboard", "Keychron K3", DeviceKind.Keyboard, 46, DeviceBatterySource.BluetoothProperty),
        new("sample:pen", "Surface Slim Pen 2", DeviceKind.Pen, 18, DeviceBatterySource.GattBatteryService),
    ]);

    private static readonly IReadOnlyList<AudioDevice> Outputs =
        [new("sample:speakers", "Speakers"), new("sample:headphones", "Surface Headphones 2")];

    private static readonly IReadOnlyList<GpuAdapter> Adapters =
        [new(0, SamplePc.GpuName, "sample:0", 8UL << 30, 16UL << 30), new(1, "Intel Iris Xe Graphics", "sample:1", 128UL << 20, 16UL << 30)];

    private static readonly BrightnessSnapshot Displays = new(true, [new(@"\\.\DISPLAY1", BrightnessPath.BuiltIn, 70)]);

    private static readonly NetworkLinksSnapshot Networks = new(NetworkLinksStatus.Ok, WifiRadio.On,
        [new("Home", Connected: true, Bars: 4), new("Office", Connected: false), new("Cabin", Connected: false)],
        [new("sample:wifi", "Wi-Fi", AdapterMedium.Wireless, true), new("sample:ethernet", "Ethernet", AdapterMedium.Ethernet, false)]);

    private readonly OfferedLists _before = AppServices.Lists;

    public SampleLists() => AppServices.Lists = new(
        static () => SamplePc.Drives,
        static () => Paired,
        static () => Batteries,
        static () => Task.FromResult(Outputs),
        static () => Adapters,
        static () => Displays,
        static () => Networks);

    public void Dispose() => AppServices.Lists = _before;
}
#endif
