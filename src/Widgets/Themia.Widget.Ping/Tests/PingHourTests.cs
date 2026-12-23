using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-21380] [S-21381] What a ping card says of its held probes: the word, the losses, the slowest answer, the silence.</summary>
public sealed class PingHourTests
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(5);

    private static SeriesPoint Lost => new(0, Missed: true);

    private static SeriesPoint Gap => new(double.NaN);

    private static SeriesPoint[] Answers(int count, double ms) => [.. Enumerable.Repeat(new SeriesPoint(ms), count)];

    [Theory]
    [InlineData(0, (int)PingPace.Quick)]
    [InlineData(30, (int)PingPace.Quick)]
    [InlineData(30.4, (int)PingPace.Quick)]
    [InlineData(31, (int)PingPace.Fine)]
    [InlineData(80, (int)PingPace.Fine)]
    [InlineData(81, (int)PingPace.Slow)]
    [InlineData(150, (int)PingPace.Slow)]
    [InlineData(151, (int)PingPace.VerySlow)]
    [InlineData(4000, (int)PingPace.VerySlow)]
    public void S21380_the_word_follows_the_average_as_it_is_written(double average, int pace)
        => Assert.Equal((PingPace)pace, PingPaces.Of(average));

    [Fact]
    public void S21380_no_average_has_no_word()
    {
        Assert.Null(PingPaces.Of(null));
        Assert.Null(PingPaces.Of(double.NaN));
    }

    [Fact]
    public void S21380_the_word_is_the_last_minutes_the_figures_the_whole_spans()
    {
        // An hour that was quick, its last minute slow: the word says slow, the average is the hour's.
        var hour = PingHour.Read([.. Answers(708, 10), .. Answers(12, 100)], 720, Period);
        Assert.Equal(PingPace.Slow, hour.Pace);
        Assert.Equal(720, hour.Stats.Sent);
        Assert.Equal(11.5, hour.Stats.Average);

        // One slow answer among quick ones leaves the word.
        Assert.Equal(PingPace.Quick, PingHour.Read([.. Answers(11, 10), new(120)], 720, Period).Pace);
    }

    [Fact]
    public void S21381_nothing_probed_is_checking_and_says_nothing_else()
    {
        foreach (var points in new SeriesPoint[][] { [], [Gap, Gap] })
        {
            var hour = PingHour.Read(points, 720, Period);
            Assert.Equal(PingStatus.Checking, hour.Status);
            Assert.Null(hour.Pace);
            Assert.Null(hour.SlowestAgo);
            Assert.Equal((0, 0, TimeSpan.Zero), (hour.Stats.Sent, hour.Lost, hour.SilentFor));
        }
    }

    [Fact]
    public void S21381_one_answer_is_enough_for_a_word()
    {
        var hour = PingHour.Read([new(12)], 720, Period);
        Assert.Equal((PingStatus.Online, PingPace.Quick, 0), (hour.Status, hour.Pace, hour.Lost));
        Assert.Equal(TimeSpan.Zero, hour.SlowestAgo);
        Assert.Null(hour.Stats.Jitter);
    }

    [Fact]
    public void S21381_losses_are_counted_and_a_gap_is_no_loss()
    {
        var hour = PingHour.Read([new(10), Lost, Gap, Lost, new(20)], 720, Period);
        Assert.Equal((4, 2), (hour.Stats.Sent, hour.Lost));
        Assert.Equal(PingStatus.Online, hour.Status);
        Assert.Equal(TimeSpan.Zero, hour.SilentFor);
    }

    [Fact]
    public void S21381_the_slowest_answer_says_when_the_newest_of_equals()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), PingHour.Read([new(38), new(12), new(38), Lost, new(9)], 720, Period).SlowestAgo);

        // A gap takes its time too.
        Assert.Equal(TimeSpan.FromSeconds(15), PingHour.Read([new(38), Gap, Gap, new(9)], 720, Period).SlowestAgo);
    }

    [Fact]
    public void S21381_silence_is_counted_back_over_the_unanswered_probes()
    {
        var hour = PingHour.Read([.. Answers(5, 10), .. Enumerable.Repeat(Lost, 36)], 720, Period);
        Assert.Equal(PingStatus.Offline, hour.Status);
        Assert.Equal(TimeSpan.FromMinutes(3), hour.SilentFor);
        Assert.Null(hour.Pace);

        // Asleep in between: only what was asked since counts.
        Assert.Equal(TimeSpan.FromSeconds(5), PingHour.Read([Lost, Lost, Gap, Lost], 720, Period).SilentFor);
    }

    [Fact]
    public void S21381_never_an_answer_is_offline_without_figures()
    {
        var hour = PingHour.Read([Lost, Lost], 720, Period);
        Assert.Equal(PingStatus.Offline, hour.Status);
        Assert.Equal((2, 2), (hour.Stats.Sent, hour.Lost));
        Assert.Null(hour.Stats.Average);
        Assert.Null(hour.SlowestAgo);
    }

    [Fact]
    public void S21381_the_figures_are_the_spans_the_silence_all_that_is_held()
    {
        // A card over the last minute (12 points) of a host silent for three.
        SeriesPoint[] held = [new(90), .. Answers(5, 10), .. Enumerable.Repeat(Lost, 36)];
        var minute = PingHour.Read(held, 12, Period);
        Assert.Equal((12, 12), (minute.Stats.Sent, minute.Lost));
        Assert.Null(minute.SlowestAgo);
        Assert.Equal(TimeSpan.FromMinutes(3), minute.SilentFor);
    }
}
