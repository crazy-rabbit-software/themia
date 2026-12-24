using Themia.Sdk.WinUI;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): made-up sessions, never this PC's do not disturb. <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>);
/// <c>idle</c> none runs; <c>unchanged</c> the same with the setting off; <c>unavailable</c> Windows refuses do not disturb; <c>windows</c>
/// Windows' own session runs; <c>long</c> an hour and a half; <c>uneven</c> 65 minutes, which blocks of ten do not divide.
/// </summary>
internal sealed partial class FocusSessionView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "idle", "unchanged", "unavailable", "windows", "long", "uneven"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        var idle = new FocusSnapshot(FocusSessionState.Idle, ToggleReading.Pending, false, false);
        if (state == "unchanged")
        {
            _config.DoNotDisturb = false;
        }

        ShowSnapshot(state switch
        {
            "unavailable" => Running(30) with { Quiet = ToggleReading.Blocked(ToggleBlock.NoSwitch) },
            "windows" => idle with { WindowsFocus = true },
            "long" => Running(90),
            "uneven" => Running(65),
            _ => idle,
        });
        return Task.CompletedTask;

        static FocusSnapshot Running(int minutes) => new(new FocusSessionState(SampleStart, SampleStart.AddMinutes(minutes)), ToggleReading.Of(true), true, false);
    }
}
