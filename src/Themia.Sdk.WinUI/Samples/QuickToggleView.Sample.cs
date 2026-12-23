using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>[S-11850] The quick toggles' sample: switched on, as the add page shows them, with the sample day's facts; never this PC's.</summary>
public sealed partial class QuickToggleView : IWidgetSample
{
    /// <summary>[S-21044] The sample day's connected devices, one of them low.</summary>
    private static readonly BluetoothSnapshot Devices = new(BluetoothStatus.Ok,
    [
        new("Surface Headphones 2", "fixture:headphones", true, BluetoothDeviceKind.Audio, 80),
        new("MX Master 3S", "fixture:mouse", true, BluetoothDeviceKind.Mouse, 64),
        new("Keychron K3", "fixture:keyboard", true, BluetoothDeviceKind.Keyboard, 46),
        new("Surface Slim Pen 2", "fixture:pen", true, BluetoothDeviceKind.Pen, 18),
        new("Xbox Wireless Controller", "fixture:gamepad", true, BluetoothDeviceKind.Gamepad, 63),
        new("Galaxy Watch6", "fixture:watch", true, BluetoothDeviceKind.Watch, 91),
    ]);

    public Task ShowSampleAsync()
    {
        Sampled(on: true);
        Paint();
        return Task.CompletedTask;
    }

    /// <summary>The toggle on or off with what its source would say of the sample day.</summary>
    private void Sampled(bool on)
    {
        var morning = new DateTimeOffset(DateTime.Today.AddHours(7.5));
        _sample = (morning.AddHours(2), Devices);
        _preview = ToggleReading.Of(on, _toggle switch
        {
            QuickToggle.EnergySaver => new ToggleDetail { HighSavings = on },
            QuickToggle.NightLight => new ToggleDetail { Since = on ? morning : null },
            QuickToggle.DoNotDisturb => new ToggleDetail { Quiet = on ? QuietKind.Priority : QuietKind.Other },
            QuickToggle.Sound => new ToggleDetail { Level = 0.62, Device = "Speakers" },
            QuickToggle.SpatialSound => new ToggleDetail { Format = on ? "Windows Sonic" : null },
            _ => null,
        });
    }
}
