using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>[S-11850] The stopwatch's sample: running for 5:47 with five laps taken. It never subscribes: a picture is a still.</summary>
internal sealed partial class StopwatchView : IWidgetSample
{
    /// <summary>The sample's laps, in seconds; the sixth is 31 seconds old.</summary>
    private static readonly double[] SampleLaps = [62.4, 68.1, 59.7, 64.9, 61.3];

    public Task ShowSampleAsync()
    {
        ShowState(Lapped(SampleLaps, 31));
        return Task.CompletedTask;
    }

    /// <summary>A stopwatch running since <paramref name="laps"/>, one after the other, and <paramref name="since"/> seconds of the next.</summary>
    private static StopwatchState Lapped(IReadOnlyList<double> laps, double since)
    {
        var at = Now() - TimeSpan.FromSeconds(laps.Sum() + since);
        var state = StopwatchState.Start(at);
        foreach (var lap in laps)
        {
            at += TimeSpan.FromSeconds(lap);
            state = state.Lap(at);
        }

        return state;
    }

    /// <summary>[S-22452] Show <paramref name="state"/> as it is at this moment, however long the picture takes and however often it is laid out.</summary>
    private void ShowState(StopwatchState state)
    {
        var at = Now();
        _clock = () => at;
        _state = state;
        Render();
    }
}
