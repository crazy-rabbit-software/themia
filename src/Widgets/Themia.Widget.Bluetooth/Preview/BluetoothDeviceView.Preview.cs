using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only: the sample (<see cref="ShowSampleAsync"/>), a device paired no more, the radio off.</summary>
internal sealed partial class BluetoothDeviceView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "gone", "off"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();
            case "gone":
                // A device chosen by name and paired no more: its name as it was chosen stays its title ([S-16663]).
                _config = new Themia.Core.Model.BluetoothDeviceConfig { Device = "fixture:gone", DeviceName = "Sony WH-1000XM4" };
                HoldSample(BluetoothView.SampleSnapshot());
                break;
            case "off":
                _config = new Themia.Core.Model.BluetoothDeviceConfig { Device = "fixture:keyboard", DeviceName = "Keychron K3" };
                HoldSample(BluetoothSnapshot.Of(BluetoothStatus.RadioOff));
                break;
        }

        return Task.CompletedTask;
    }
}
