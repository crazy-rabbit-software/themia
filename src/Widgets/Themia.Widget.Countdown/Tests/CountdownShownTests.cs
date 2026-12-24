using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Timers;
using Xunit;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Countdown.Tests;

/// <summary>[S-21530] [S-21531] [S-21532] [S-1448] What a countdown says on the timers' frame: the time left in the units that matter, its facts, the wait as a strip, how much of it is over, and what is left once it is past.</summary>
public sealed class CountdownShownTests
{
    /// <summary>Wednesday 23 December 2026.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly TimeRoom Room = new(276, 300, 200, false);

    private static CountdownConfig To(DateTimeOffset target, DateTimeOffset? set = null, CountdownFormat format = CountdownFormat.Auto)
    {
        var config = new CountdownConfig { Label = "Launch", Format = format };
        config.Retarget(target, set ?? Now.AddDays(-2));
        return config;
    }

    private static TimeShown Shown(CountdownConfig config, DateTimeOffset? now = null, Locale locale = Locale.En) => CountdownShown.Of(config, now ?? Now, TimeZoneInfo.Utc, locale)!;

    [Theory]
    [InlineData(400, 5, 0, 0, "400d 5h")]
    [InlineData(100, 5, 0, 0, "100d 5h")]
    [InlineData(99, 5, 0, 0, "99d 5h")]
    [InlineData(3, 5, 18, 0, "3d 5h")]
    [InlineData(3, 0, 18, 0, "3d")]
    [InlineData(1, 0, 0, 0, "1d")]
    [InlineData(0, 23, 59, 59, "23h 59m")]
    [InlineData(0, 1, 0, 0, "1h 0m")]
    [InlineData(0, 0, 59, 59, "59m 59s")]
    [InlineData(0, 0, 1, 0, "1m 0s")]
    [InlineData(0, 0, 0, 42, "42s")]
    public void S21531_the_units_are_those_that_matter_by_what_is_left(int days, int hours, int minutes, int seconds, string said)
        => Assert.Equal(said, CountdownShown.Left(Locale.En, new TimeSpan(days, hours, minutes, seconds), CountdownFormat.Auto));

    [Fact]
    public void S21531_a_format_says_its_own_units()
    {
        var left = new TimeSpan(3, 5, 18, 7);
        Assert.Equal("3d", CountdownShown.Left(Locale.En, left, CountdownFormat.Days));
        Assert.Equal("3d 5h 18m", CountdownShown.Left(Locale.En, left, CountdownFormat.DaysHoursMinutes));
        Assert.Equal("3d 5h 18m 7s", CountdownShown.Left(Locale.En, left, CountdownFormat.DaysHoursMinutesSeconds));

        // On its last day days alone would say nothing: the hours do.
        Assert.Equal("5h 18m", CountdownShown.Left(Locale.En, new TimeSpan(5, 18, 0), CountdownFormat.Days));
    }

    [Fact]
    public void S21530_it_says_what_it_counts_to_and_how_long_that_is()
    {
        var shown = Shown(To(new DateTimeOffset(2026, 12, 26, 16, 0, 0, TimeSpan.Zero)));
        Assert.Equal(("Launch", "3d 5h", "3d 5h 18m"), (shown.Name, shown.Figure, shown.LongFigure));
        Assert.Equal([new TimeFact("On", "Sat, Dec 26"), new TimeFact("At", "4:00 PM")], shown.Facts);
        Assert.Equal(["Sat, Dec 26, 4:00 PM", "Sat, Dec 26"], shown.Context);
        Assert.Equal(("3d", "3d 5h"), (shown.Tiny.Text, shown.Short.Text));
        Assert.Equal(("Set Mon, Dec 21", $"{LocaleFormat.Percent(Locale.En, 38)} of the wait is over"), shown.Tail!(Room));
        Assert.Equal("Set Monday, December 21", shown.Tail!(Room with { CardWidth = 400 })!.Value.Start);
        var far = Shown(To(new DateTimeOffset(2027, 7, 3, 16, 0, 0, TimeSpan.Zero)));
        Assert.Equal(("Jul 3, 2027", "Sat, Jul 3, 2027"), (far.Facts[0].Value, far.Facts[0].LongValue));
        Assert.Equal(("192", "192d", "192d 5h"), (far.Tiny.Text, far.Short.Text, far.Figure));
    }

    [Theory]
    [InlineData(0, 0, 0, "just now")]
    [InlineData(0, 0, 5, "5 minutes ago")]
    [InlineData(0, 3, 5, "3 hours ago")]
    [InlineData(2, 3, 0, "2 days ago")]
    public void S140_past_its_moment_it_says_how_long_ago_and_never_a_negative_figure(int days, int hours, int minutes, string said)
    {
        var shown = Shown(To(Now - new TimeSpan(days, hours, minutes, 0), Now.AddDays(-9)));
        Assert.Equal(said, shown.Figure);
        Assert.Equal("Was on", shown.Facts[0].Label);
        Assert.Null(shown.Strip);
        Assert.Empty(shown.Foot);
        Assert.Null(shown.Tail);
        Assert.False(shown.Dim);
    }

    [Fact]
    public void S140_the_smallest_cards_say_the_past_with_a_sign_or_ago()
    {
        var shown = Shown(To(Now.AddDays(-2), Now.AddDays(-9)));
        Assert.Equal(("\u22122d", "2d ago"), (shown.Line.Figure.Text, shown.Mini.Figure.Text));
    }

    [Fact]
    public void S21532_a_segment_is_a_day_as_long_as_its_share_of_the_wait()
    {
        var set = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var target = new DateTimeOffset(2026, 12, 24, 6, 0, 0, TimeSpan.Zero);
        var (unit, starts) = CountdownSpan.Starts(set, target, TimeZoneInfo.Utc);
        Assert.Equal(CountdownUnit.Days, unit);
        var segments = CountdownSpan.Segments(set, target, Now, starts, TimeZoneInfo.Utc);
        Assert.Equal([12.0, 24, 24, 6], segments.Select(s => s.Length / 3600));
        Assert.Equal([TimeTone.Past, TimeTone.Past, TimeTone.Now, TimeTone.Ahead], segments.Select(s => s.Tone));
        Assert.Equal(10.7 / 24, segments[2].Filled, 6);
    }

    [Theory]
    [InlineData("2026-12-21T00:00", "2027-01-04T00:00", CountdownUnit.Days, 14)]
    [InlineData("2026-12-21T00:00", "2027-01-04T00:01", CountdownUnit.Weeks, 3)]
    [InlineData("2026-12-21T09:00", "2027-03-28T09:00", CountdownUnit.Weeks, 14)]
    [InlineData("2026-12-21T09:00", "2027-03-29T09:00", CountdownUnit.Months, 4)]
    [InlineData("2026-12-21T09:00", "2028-11-30T09:00", CountdownUnit.Months, 24)]
    [InlineData("2026-12-21T09:00", "2028-12-01T09:00", CountdownUnit.Years, 3)]
    [InlineData("2026-12-23T09:00", "2026-12-23T18:00", CountdownUnit.Days, 1)]
    public void S21532_the_unit_follows_the_span(string set, string target, CountdownUnit unit, int count)
    {
        static DateTimeOffset At(string text) => DateTimeOffset.Parse(text + "Z", System.Globalization.CultureInfo.InvariantCulture);
        var (said, starts) = CountdownSpan.Starts(At(set), At(target), TimeZoneInfo.Utc);
        Assert.Equal((unit, count), (said, starts.Count));

        // Every segment has a length, and together they are the wait.
        var segments = CountdownSpan.Segments(At(set), At(target), Now, starts, TimeZoneInfo.Utc);
        Assert.All(segments, s => Assert.True(s.Length > 0));
        Assert.Equal((At(target) - At(set)).TotalSeconds, segments.Sum(s => s.Length), 3);
    }

    [Fact]
    public void S21532_a_low_card_names_the_waits_two_ends_and_a_higher_one_every_segment()
    {
        var strip = Shown(To(new DateTimeOffset(2026, 12, 26, 16, 0, 0, TimeSpan.Zero))).Strip!;
        Assert.Equal(["Mon 21", "Sat 26"], strip(Room with { CardHeight = 130 })!.Labels.Single().Labels.Select(l => l.Text));
        var every = strip(Room)!;
        Assert.Equal(6, every.Segments.Count);
        Assert.Equal(["Mon 21", "Tue 22", "Wed 23", "Thu 24", "Fri 25", "Sat 26"], every.Labels[0].Labels.Select(l => l.Text));
        Assert.Equal(["Mo", "Tu", "We", "Th", "Fr", "Sa"], every.Labels[2].Labels.Select(l => l.Text));

        var today = CountdownSpan.Strip(Locale.En, Now.AddHours(-1), Now.AddHours(2), Now, TimeZoneInfo.Utc, every: true);
        Assert.Equal(["9:42 AM", "12:42 PM"], today.Labels.Single().Labels.Select(l => l.Text));
    }

    [Fact]
    public void S1448_progress_runs_from_when_the_target_was_set_to_the_target()
    {
        var config = To(Now.AddHours(10), Now.AddHours(-30));
        Assert.Equal(0.75, CountdownShown.Progress(config, Now)!.Value, 6);
        Assert.Equal(1, CountdownShown.Progress(config, Now.AddDays(5)));
        Assert.Equal(0, CountdownShown.Progress(config, Now.AddDays(-5)));

        // Unknown when it was set, set after the target, or no target at all: no strip and no line.
        Assert.Null(CountdownShown.Progress(new CountdownConfig { Target = Now.AddDays(1) }, Now));
        Assert.Null(CountdownShown.Progress(new CountdownConfig { Target = Now, Created = Now.AddHours(1) }, Now));
        Assert.Null(CountdownShown.Progress(new CountdownConfig(), Now));
        var unknown = Shown(new CountdownConfig { Target = Now.AddDays(1) });
        Assert.Null(unknown.Strip);
        Assert.Empty(unknown.Foot);
    }

    [Fact]
    public void S142_it_wakes_every_second_only_where_it_says_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), CountdownShown.Tick(To(Now.AddDays(3)), Now));
        Assert.Equal(TimeSpan.FromSeconds(1), CountdownShown.Tick(To(Now.AddMinutes(59)), Now));
        Assert.Equal(TimeSpan.FromSeconds(30), CountdownShown.Tick(To(Now.AddMinutes(59), format: CountdownFormat.DaysHoursMinutes), Now));
        Assert.Equal(TimeSpan.FromSeconds(1), CountdownShown.Tick(To(Now.AddDays(3), format: CountdownFormat.DaysHoursMinutesSeconds), Now));
        Assert.Equal(TimeSpan.FromSeconds(30), CountdownShown.Tick(To(Now.AddDays(-1), Now.AddDays(-2), CountdownFormat.DaysHoursMinutesSeconds), Now));
        Assert.Equal(TimeSpan.Zero, CountdownShown.Tick(new CountdownConfig(), Now));
    }

    [Fact]
    public void S21530_it_has_one_design_its_own_name_and_none_without_a_target()
    {
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(CountdownConfig)));
        Assert.Equal(new SizeDip(300, 130), CountdownShown.Sizing(new HeadConfig()).Natural);
        Assert.Equal(CountdownFormatter.Untitled(Locale.En), CountdownShown.Name(new CountdownConfig(), Locale.En));
        Assert.Null(CountdownShown.Of(new CountdownConfig(), Now, TimeZoneInfo.Utc, Locale.En));
        Assert.Equal(Now.AddDays(-2), ((CountdownConfig)To(Now).Clone()).Created);
    }
}
