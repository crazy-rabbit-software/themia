using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Stopwatch.Tests;

/// <summary>[S-21551]..[S-21554] What the laps say.</summary>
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
    public void S21551_newest_first_the_running_lap_on_top_with_running_totals()
    {
        var laps = StopwatchLaps.Of(Taken(60, 30), S(105));
        Assert.Equal([3, 2, 1], laps.Select(l => l.Number));
        Assert.Equal([S(15), S(30), S(60)], laps.Select(l => l.Length));
        Assert.Equal([S(105), S(90), S(60)], laps.Select(l => l.Total));
        Assert.Equal([true, false, false], laps.Select(l => l.Running));
        Assert.Equal([0.25, 0.5, 1], laps.Select(l => l.Share));
    }

    [Fact]
    public void S21551_no_lap_taken_is_no_table_and_a_running_lap_may_be_the_longest()
    {
        Assert.Empty(StopwatchLaps.Of(StopwatchState.None, S(5)));
        Assert.Empty(StopwatchLaps.Of(StopwatchState.Start(TimeSpan.Zero), S(5)));
        Assert.Equal([1, 0.1], StopwatchLaps.Of(Taken(10), S(110)).Select(l => l.Share));

        // Two presses in the same instant: laps of no length, never a division by nought.
        Assert.All(StopwatchLaps.Of(Taken(0, 0), TimeSpan.Zero), l => Assert.Equal(0, l.Share));
    }

    [Fact]
    public void S21552_the_fastest_and_the_slowest_from_three_finished_laps_on()
    {
        Assert.All(StopwatchLaps.Of(Taken(60, 30), S(91)), l => Assert.Equal(LapMark.None, l.Mark));

        // Newest first: the running lap (however short) has no mark.
        Assert.Equal([LapMark.None, LapMark.None, LapMark.Fastest, LapMark.Slowest], StopwatchLaps.Of(Taken(60, 30, 40), S(131)).Select(l => l.Mark));
    }

    [Fact]
    public void S21552_of_two_alike_the_earlier_keeps_the_mark_and_laps_all_alike_have_none()
    {
        Assert.Equal([1, 2], Marked(Taken(60, 30, 60, 30)).Select(l => l.Number).Order());

        // Alike as written: 30.04 and 30.01 both read 0:30.0.
        Assert.Equal(2, Marked(Taken(60, 30.04, 30.01)).Single(l => l.Mark == LapMark.Fastest).Number);
        Assert.Empty(Marked(Taken(30, 30, 30)));

        static IEnumerable<StopwatchLap> Marked(StopwatchState state) => StopwatchLaps.Of(state, S(500)).Where(l => l.Mark != LapMark.None);
    }

    [Fact]
    public void S21553_the_average_is_the_finished_laps_alone()
    {
        Assert.Null(StopwatchLaps.Average(StopwatchState.None));
        Assert.Null(StopwatchLaps.Average(StopwatchState.Start(TimeSpan.Zero)));
        Assert.Equal(S(45), StopwatchLaps.Average(Taken(60, 30)));
    }

    [Fact]
    public void S21554_the_strip_is_the_last_twelve_each_as_long_as_its_lap()
    {
        var strip = StopwatchLaps.Segments(Taken([.. Enumerable.Repeat(10.0, 13)]), S(140), 276, 4);
        Assert.Equal(12, strip.Count);
        Assert.Equal([.. Enumerable.Range(3, 12)], strip.Select(s => s.Number));
        Assert.Equal(1, strip.Sum(s => s.Share), 9);
        Assert.True(strip[^1].Running);
        Assert.Empty(StopwatchLaps.Segments(StopwatchState.Start(TimeSpan.Zero), S(5), 276, 4));
    }

    [Fact]
    public void S21554_which_laps_have_a_number_follows_their_count_and_never_their_length()
    {
        Assert.All(StopwatchLaps.Segments(Taken(3600, 60), S(3670), 276, 4), s => Assert.True(s.Numbered));
        double[] uneven = [72.9, 57.2, 64.5, 71.8, 56.1, 63.4, 70.7, 55, 62.3, 69.6, 53.9];
        Assert.All(StopwatchLaps.Segments(Taken(uneven), S(710), 276, 4), s => Assert.True(s.Numbered));

        // Narrower, every second one, counted back from the lap under way.
        Assert.Equal([2, 4, 6, 8, 10, 12], StopwatchLaps.Segments(Taken(uneven), S(710), 176, 4).Where(s => s.Numbered).Select(s => s.Number));
    }

    [Fact]
    public void S21554_a_strip_of_no_length_shares_its_room_alike()
    {
        Assert.All(StopwatchLaps.Segments(Taken(0), TimeSpan.Zero, 276, 4), s => Assert.Equal(0.5, s.Share));
    }
}
