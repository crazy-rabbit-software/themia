using Themia.App.Services;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-21389] The points a kind is handed beside its spans.</summary>
public sealed class MeterPointsTests
{
    private static readonly SeriesPoint Lost = new(0, Missed: true);

    private static SeriesPoint[] Answers(int count) => [.. Enumerable.Range(0, count).Select(i => new SeriesPoint(i))];

    [Fact]
    public void S21389_the_newest_points_of_the_series_and_how_many_it_ever_had()
    {
        var held = MeterPoints.Of(new Watch(Answers(900), added: 5000), null, 720, counted: 60);
        Assert.Equal((720, 180.0, 899.0, 5000L), (held.Points.Count, held.Points[0].First, held.Points[^1].First, held.Added));
    }

    [Fact]
    public void S21389_made_up_points_stand_in_for_the_series()
    {
        var held = MeterPoints.Of(new Watch(Answers(900), added: 5000), most => [.. Answers(1000).TakeLast(most)], 720, counted: 720);
        Assert.Equal((720, 280.0, 720L), (held.Points.Count, held.Points[0].First, held.Added));
    }

    [Fact]
    public void S21389_nothing_is_held_before_a_watch()
    {
        var held = MeterPoints.Of(null, null, 720, counted: 0);
        Assert.Empty(held.Points);
        Assert.Equal(0, held.Added);
    }

    [Theory]
    [InlineData(3600)]
    [InlineData(300)]
    public void S21389_made_up_points_are_numbered_as_the_span_numbers_them(int seconds)
    {
        // The last three minutes lost: a span shorter than what is made up takes fewer points, and its newest parts are still the lost ones.
        SeriesPoint[] made = [.. Answers(684), .. Enumerable.Repeat(Lost, 36)];
        var track = new MeterSpanTrack(seconds, 5);
        double[] taken = [.. made.TakeLast(track.Points).Select(p => p.Answer ?? double.NaN)];
        track.Take(taken, taken.Length);
        var span = track.Read();
        var held = MeterPoints.Of(null, most => [.. made.TakeLast(most)], 720, track.Added);
        var missed = span.Missed(held.Points, held.Added);
        Assert.Equal(36 / span.PartReadings, missed.Count(m => m));
        Assert.True(missed[^1]);
    }

    private sealed class Watch(SeriesPoint[] points, long added) : ISeriesWatch
    {
        public SeriesInterest Interest => throw new NotSupportedException();

        public MeterReading? Latest => null;

        public int Count => points.Length;

        public long Added => added;

        public SeriesPoint[] History(int max) => [.. points.TakeLast(max)];

        public void Refresh()
        {
        }

        public void Dispose()
        {
        }
    }
}
