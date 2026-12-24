using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-21460] A battery's charge as a graph: smooth behind, straight ahead.</summary>
public sealed class ChargeCourseTests
{
    private static MeterSpan Held(int seconds, IEnumerable<double> charge)
    {
        double[] all = [.. charge];
        var track = new MeterSpanTrack(seconds, 1);
        track.Take(all, all.Length);
        return track.Read();
    }

    private static IEnumerable<double> Way(double from, double to, int count) => Enumerable.Range(0, count).Select(i => Math.Round(from + ((to - from) * i / (count - 1)), 2));

    [Fact]
    public void S21460_the_way_ahead_is_straight_from_now_to_empty_at_the_estimated_moment()
    {
        var held = Held(3600, Way(0.91, 0.78, 3600));
        var plot = ChargeCourse.Plot(0.78, TimeSpan.FromHours(3), charging: false, held)!;
        Assert.Equal(new MeterAhead(0.25, 0.78, 0), plot.Ahead);
        Assert.Equal(1, plot.Top);

        // The whole percents' stairs are straight lines: it falls at every step.
        Assert.All(plot.Span.Means.Zip(plot.Span.Means.Skip(1)), p => Assert.True(p.First > p.Second));
        Assert.InRange(plot.Span.Means[0], 0.89, 0.92);
        Assert.Equal(0.78, plot.Span.Means[^1], 6);

        Assert.Equal(new MeterAhead(0.5, 0.64, 1), ChargeCourse.Plot(0.64, TimeSpan.FromHours(1), charging: true, held)!.Ahead);
    }

    [Fact]
    public void S21460_without_an_estimate_there_is_no_way_ahead_and_a_young_hub_leaves_the_start_empty()
    {
        var plot = ChargeCourse.Plot(0.78, null, charging: false, Held(3600, Enumerable.Repeat(0.78, 900)))!;
        Assert.Null(plot.Ahead);
        Assert.Equal(double.NaN, plot.Span.Means[0]);
        Assert.Equal(30, plot.Span.Means.Count(double.IsFinite));
        Assert.All(plot.Span.Means.Where(double.IsFinite), m => Assert.Equal(0.78, m, 6));

        Assert.False(ChargeCourse.Plot(0.78, null, charging: false, MeterSpan.Empty)!.Span.HasReadings);
        Assert.Null(ChargeCourse.Plot(null, null, charging: false, MeterSpan.Empty));
    }
}
