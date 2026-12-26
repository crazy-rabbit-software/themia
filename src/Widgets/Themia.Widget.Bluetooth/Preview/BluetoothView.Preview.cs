using Themia.App.Services;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-2056]): the sample (<see cref="ShowSampleAsync"/>), a weak signal with a device that tells no battery (details: whether or not the widget says them), none low and
/// none away, and every empty list ([S-244]). Never this PC's radio.
/// </summary>
internal sealed partial class BluetoothView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "weak", "details", "allConnected", "off", "noRadio", "noAccess", "failed", "loading", "empty"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "weak":
                // The signal asked for.
                _config.HiddenDetails = [];
                goto case "details";
            case "details":
                // A keyboard far away; none low, the mouse without a battery.
                var far = SampleSnapshot();
                HoldSample(far with { Devices = [.. far.Devices.Where(d => d.Id != "fixture:pen").Select(d => d.Id switch { "fixture:keyboard" => d with { SignalDbm = -88 }, "fixture:mouse" => d with { SignalDbm = -52, BatteryPercent = null }, _ => d })] });
                break;
            case "allConnected":
                var here = SampleSnapshot();
                HoldSample(here with { Devices = [.. here.Devices.Where(d => d.Connected && d.Id != "fixture:pen")] });
                break;
            case "off":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.RadioOff));
                break;
            case "noRadio":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.NoRadio));
                break;
            case "noAccess":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.PermissionDenied));
                break;
            case "failed":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.Failed));
                break;
            case "loading":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.Loading));
                break;
            case "empty":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.Ok));
                break;
        }

        return Task.CompletedTask;
    }
}
