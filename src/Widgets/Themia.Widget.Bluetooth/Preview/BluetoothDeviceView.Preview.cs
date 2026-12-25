using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only: the sample (<see cref="ShowSampleAsync"/>), a low one, one that reports no battery, one not
/// connected, one paired no more, the radio off, not read yet.</summary>
internal sealed partial class BluetoothDeviceView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "low", "noBattery", "away", "gone", "off", "loading"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "low":
                Chosen("fixture:pen");
                break;
            case "away":
                Chosen("fixture:phone");
                break;
            case "noBattery":
                _config = Held(new Themia.Core.Model.BluetoothDeviceConfig { Device = "fixture:keyboard" });
                var pass = BluetoothView.SampleSnapshot();
                HoldSample(pass with { Devices = [.. pass.Devices.Select(d => d.Id == "fixture:keyboard" ? d with { BatteryPercent = null } : d)] });
                break;
            case "gone":
                // A device chosen by name and paired no more: its name as it was chosen stays its title ([S-16663]).
                _config = Held(new Themia.Core.Model.BluetoothDeviceConfig { Device = "fixture:gone", DeviceName = "Sony WH-1000XM4" });
                HoldSample(BluetoothView.SampleSnapshot());
                break;
            case "loading":
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.Loading));
                break;
            case "off":
                _config = Held(new Themia.Core.Model.BluetoothDeviceConfig { Device = "fixture:keyboard", DeviceName = "Keychron K3" });
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.RadioOff));
                break;
        }

        return Task.CompletedTask;
    }

    private void Chosen(string device)
    {
        _config = Held(new Themia.Core.Model.BluetoothDeviceConfig { Device = device });
        HoldSample(BluetoothView.SampleSnapshot());
    }

    /// <summary>The state's device in the style and under the title bar the render asked for.</summary>
    private Themia.Core.Model.BluetoothDeviceConfig Held(Themia.Core.Model.BluetoothDeviceConfig state)
    {
        (state.Style, state.Head) = (_config.Style, _config.Head);
        return state;
    }
}
