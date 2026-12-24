using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only: a stopwatch running (the sample, <see cref="ShowSampleAsync"/>), idle, running without a lap, paused with and without laps, with many laps, and past an hour and ten.</summary>
internal sealed partial class StopwatchView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "idle", "fresh", "paused", "pausedFresh", "laps", "hours", "tenHours"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        // A render shows the state; it never subscribes (the render's ticker stops with it).
        ShowState(state switch
        {
            "idle" => StopwatchState.None,
            "fresh" => Lapped([], 83.4),
            "paused" => Lapped(SampleLaps, 31).Pause(Now()),
            "pausedFresh" => Lapped([], 83.4).Pause(Now()),
            "laps" => Lapped([.. Enumerable.Range(0, 24).Select(i => 47 + (i * 7 % 23) + (i * 0.3))], 12),
            "hours" => Lapped([612.4, 655.1, 598.7, 640.2, 671.9], 545),
            "tenHours" => Lapped([9012.4, 9655.1, 8598.7, 9640.2], 545).Pause(Now()),
            _ => _state,
        });
        return Task.CompletedTask;
    }
}
