using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Stopwatch.Tests;

/// <summary>[S-21551] What the laps say.</summary>
public sealed class StopwatchLapsTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static StopwatchState Taken(params double[] lengths)
    {
        var state = StopwatchState.Start(TimeSpan.Zero);
        var at = 0.0;
        foreach (var length in lengths)
        {
            at += length;
            state = state.Lap(S(at));
        }

        return state;
    }

    [Fact]
    public void S21551_newest_first_the_running_lap_on_top()
    {
        var laps = StopwatchLaps.Of(Taken(60, 30), S(105));
        Assert.Equal([3, 2, 1], laps.Select(l => l.Number));
        Assert.Equal([S(15), S(30), S(60)], laps.Select(l => l.Length));
        Assert.Equal([true, false, false], laps.Select(l => l.Running));
        Assert.Equal([0.25, 0.5, 1], laps.Select(l => l.Share));
    }

    [Fact]
    public void S21551_no_lap_taken_is_no_lap_and_a_running_lap_may_be_the_longest()
    {
        Assert.Empty(StopwatchLaps.Of(StopwatchState.None, S(5)));
        Assert.Empty(StopwatchLaps.Of(StopwatchState.Start(TimeSpan.Zero), S(5)));
        Assert.Equal([1, 0.1], StopwatchLaps.Of(Taken(10), S(110)).Select(l => l.Share));

        // Two presses in the same instant: laps of no length, never a division by nought.
        Assert.All(StopwatchLaps.Of(Taken(0, 0), TimeSpan.Zero), l => Assert.Equal(0, l.Share));
    }

}
