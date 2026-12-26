using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Timers;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Countdown.Tests;

/// <summary>[S-21530] [S-21531] [S-1448] What a countdown says on the timers' card: the time left in the units that matter, how much of it is over, and what is left once it is past.</summary>
public sealed class CountdownShownTests
{
    /// <summary>Wednesday 23 December 2026.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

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
    public void S21530_its_bar_is_the_wait_and_its_day_stands_where_no_title_bar_does()
    {
        var shown = Shown(To(new DateTimeOffset(2026, 12, 26, 16, 0, 0, TimeSpan.Zero)));
        Assert.Equal(("Launch", "3d 5h"), (Assert.Single(shown.Names), shown.Figure));
        Assert.Equal(["Sat, Dec 26, 4:00 PM", "Sat, Dec 26"], shown.Line);
        Assert.Equal(["3d 5h", "3d"], shown.Short);
        Assert.True(shown.LineUntitled);
        Assert.Equal(0.38, Assert.Single(shown.Bar!.Blocks).Filled, 2);
        Assert.Equal("Bar", string.Join(' ', TimerWalk.Fit(shown, 300, 130).Select(s => s.Slot)));
        Assert.Equal("Jul 3, 2027", Shown(To(new DateTimeOffset(2027, 7, 3, 16, 0, 0, TimeSpan.Zero))).Line[1]);
    }

    [Fact]
    public void S21530_minutes_and_seconds_hold_two_figures_and_the_days_their_own()
    {
        Assert.Equal("88d 8h", Themia.Sdk.Kit.FigureTemplate.Of(Shown(To(Now.AddDays(12).AddHours(5))).Widest!));
        Assert.Equal("88m 88s", Themia.Sdk.Kit.FigureTemplate.Of(Shown(To(Now.AddMinutes(5).AddSeconds(3))).Widest!));
    }

    [Fact]
    public void S21530_every_state_is_whole_at_every_size_and_a_larger_card_never_says_less()
    {
        foreach (var target in new[] { Now.AddDays(3).AddHours(5), Now.AddDays(1919), Now.AddMinutes(18), Now.AddDays(-2) })
        {
            var faults = TimerWalk.Faults(Shown(To(target, Now.AddDays(-9))));
            Assert.True(faults.Count == 0, $"{target}, {faults.Count}: {string.Join("; ", faults.Take(12))}");
        }

        Assert.Empty(TimerWalk.Faults(Shown(new CountdownConfig { Target = Now.AddDays(1) })));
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
        Assert.StartsWith("\u2212", Assert.Single(shown.Short), StringComparison.Ordinal);
        Assert.Equal(1, Assert.Single(shown.Bar!.Blocks).Filled);
    }

    [Fact]
    public void S1448_progress_runs_from_when_the_target_was_set_to_the_target()
    {
        var config = To(Now.AddHours(10), Now.AddHours(-30));
        Assert.Equal(0.75, CountdownShown.Progress(config, Now)!.Value, 6);
        Assert.Equal(1, CountdownShown.Progress(config, Now.AddDays(5)));
        Assert.Equal(0, CountdownShown.Progress(config, Now.AddDays(-5)));

        // Unknown when it was set, set after the target, or no target at all: no bar.
        Assert.Null(CountdownShown.Progress(new CountdownConfig { Target = Now.AddDays(1) }, Now));
        Assert.Null(CountdownShown.Progress(new CountdownConfig { Target = Now, Created = Now.AddHours(1) }, Now));
        Assert.Null(CountdownShown.Progress(new CountdownConfig(), Now));
        var unknown = Shown(new CountdownConfig { Target = Now.AddDays(1) });
        Assert.Null(unknown.Bar);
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
        Assert.Equal(new SizeDip(300, 60), new CountdownModule().Descriptor.Sizing(new CountdownConfig()).Natural);
        Assert.Equal(CountdownFormatter.Untitled(Locale.En), CountdownShown.Name(new CountdownConfig(), Locale.En));
        Assert.Null(CountdownShown.Of(new CountdownConfig(), Now, TimeZoneInfo.Utc, Locale.En));
        Assert.Equal(Now.AddDays(-2), ((CountdownConfig)To(Now).Clone()).Created);
    }
}
