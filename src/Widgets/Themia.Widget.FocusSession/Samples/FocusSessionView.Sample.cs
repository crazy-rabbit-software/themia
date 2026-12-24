using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>[S-11850] The focus session's sample: half an hour since 10:30, 17:42 left, do not disturb on; never this PC's session or switch.</summary>
internal sealed partial class FocusSessionView : IWidgetSample
{
    /// <summary>The sample's start.</summary>
    private static DateTimeOffset SampleStart => SampleDay.TodayAt(new TimeOnly(10, 30));

    public Task ShowSampleAsync()
    {
        ShowSnapshot(new FocusSnapshot(new FocusSessionState(SampleStart, SampleStart.AddMinutes(30)), ToggleReading.Of(true), true, false));
        return Task.CompletedTask;
    }

    /// <summary>Show <paramref name="snapshot"/> at the sample day's moment, eighteen seconds on.</summary>
    private void ShowSnapshot(FocusSnapshot snapshot)
    {
        _clock = static () => SampleDay.Now.AddSeconds(18);
        _preview = snapshot;
        Paint();
    }
}
