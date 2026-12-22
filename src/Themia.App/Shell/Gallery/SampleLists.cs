#if DEBUG
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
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
/// never names a thing of this PC. The host installs each list once a process, before a render begins, and the shipped lists offer
/// no second way in: a render swaps the reader held in the list itself, and puts it back on dispose.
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

    private readonly List<(FieldInfo Field, object? Before)> _swapped = [];

    public SampleLists()
    {
        Swap<Func<IReadOnlyList<DriveEntry>>>(typeof(DriveList), "_now", static () => SamplePc.Drives);
        Swap<Func<BluetoothSnapshot>>(typeof(BluetoothList), "_now", static () => Paired);
        Swap<Func<DeviceBatterySnapshot>>(typeof(DeviceBatteryList), "_now", static () => Batteries);
        Swap<Func<Task<IReadOnlyList<AudioDevice>>>>(typeof(AudioDevices), "_outputs", static () => Task.FromResult(Outputs));
        Swap<Func<IReadOnlyList<GpuAdapter>>>(typeof(GpuAdapters), "_list", static () => Adapters);
        Swap<Func<BrightnessSnapshot>>(typeof(BrightnessDisplays), "_now", static () => Displays);
    }

    public void Dispose()
    {
        for (var i = _swapped.Count - 1; i >= 0; i--)
        {
            _swapped[i].Field.SetValue(null, _swapped[i].Before);
        }

        _swapped.Clear();
    }

    /// <summary>A list whose reader is held under another name stops the render: it would show this PC's things.</summary>
    private void Swap<T>([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicFields)] Type list, string name, T sample)
        where T : Delegate
    {
        var field = list.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
        if (field?.FieldType != typeof(T))
        {
            throw new InvalidOperationException($"{list.Name} holds no reader {name}: a render cannot give it the sample PC's things");
        }

        _swapped.Add((field, field.GetValue(null)));
        field.SetValue(null, sample);
    }
}
#endif
