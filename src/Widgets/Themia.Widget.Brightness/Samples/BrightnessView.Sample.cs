using Themia.App.Services.Brightness;
using Themia.Core.Widgets;
using Themia.Widget.Brightness;

namespace Themia.App.Widgets;

/// <summary>[S-11850] The brightness widget's sample: two made-up displays at their levels, a battery and night light, never this PC's.</summary>
internal sealed partial class BrightnessView : IWidgetSample
{
    /// <summary>[S-21012] On battery for 3 h 41 min more, night light on since half past seven.</summary>
    private static BrightnessFacts SampleFacts
    {
        get
        {
            var on = new DateTimeOffset(DateTime.Today.AddHours(7.5));
            return new(new BatteryPower(true, 62, OnMains: false, Charging: false, new TimeSpan(3, 41, 0)), ToggleReading.Of(true, new ToggleDetail { Since = on }), on.AddHours(1));
        }
    }

    public Task ShowSampleAsync()
    {
        _preview = new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 70), new(@"\\.\SAMPLE2", BrightnessPath.Ddc, 45)]);
        _sample = SampleFacts;
        Lay();
        return Task.CompletedTask;
    }
}
