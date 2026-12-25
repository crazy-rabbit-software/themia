using Themia.App.Services.Brightness;
using Themia.App.Services.Devices;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;

namespace Themia.App.Services;

/// <summary>
/// [S-20504] The device lists the widgets' settings pages offer, each read when it is asked for: the drives, the paired Bluetooth
/// devices, the peripherals' batteries, the sound outputs, the graphics adapters the displays with a brightness and the networks. The host's own
/// are <see cref="ThisPc"/>; the SDK's lists are installed once over <see cref="AppServices.Lists"/>, as the network adapters are
/// over <see cref="AppServices.System"/>, so a debug render on the sample machine offers the sample PC's.
/// </summary>
internal sealed record OfferedLists(
    Func<IReadOnlyList<DriveEntry>> Drives,
    Func<BluetoothSnapshot> Bluetooth,
    Func<DeviceBatterySnapshot> Batteries,
    Func<Task<IReadOnlyList<AudioDevice>>> Outputs,
    Func<IReadOnlyList<GpuAdapter>> Adapters,
    Func<BrightnessSnapshot> Displays,
    Func<NetworkLinksSnapshot> Networks)
{
    /// <summary>What Windows says of this PC.</summary>
    public static OfferedLists ThisPc { get; } = new(
        () => Themia.App.Services.Drives.DriveService.Shared.Now(),
        () => BluetoothDeviceService.Shared.Last,
        () => DeviceBatteryService.Shared.Last,
        CoreAudio.OutputDevicesAsync,
        GpuSampler.Adapters,
        () => BrightnessService.Snapshot,
        () => NetworkLinkService.Shared.Last);
}
