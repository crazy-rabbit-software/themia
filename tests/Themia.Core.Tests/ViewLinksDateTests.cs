using Themia.Core.Links;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-11920]..[S-11929] A day on the view's links: what day a habit's period stands for; where a planner and screen time go for a selected day.</summary>
public sealed class ViewLinksDateTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    [Fact]
    public void S11926_only_a_daily_period_is_a_day()
    {
        var start = new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2026, 11, 12), HabitPeriods.Day(new HabitBucket("2026-11-12", start), HabitPeriod.Daily));
        Assert.Null(HabitPeriods.Day(new HabitBucket("2026-W46", start), HabitPeriod.Weekly));
        Assert.Null(HabitPeriods.Day(new HabitBucket("2026-11", start), HabitPeriod.Monthly));
        Assert.Null(HabitPeriods.Day(new HabitBucket("2026-11-12-H09", start), HabitPeriod.Hourly));
        Assert.Null(HabitPeriods.Day(new HabitBucket("broken", start), HabitPeriod.Daily));
    }

    [Fact]
    public void S11928_a_selected_day_pins_screen_time_as_far_as_its_arrows_go()
    {
        var today = new LocalDay(new DateOnly(2026, 11, 12));

        Assert.Null(ScreenTimeRules.PinFor(today.Date, today));
        Assert.Null(ScreenTimeRules.PinFor(today.Date.AddDays(5), today));
        Assert.Equal("2026-11-10", ScreenTimeRules.PinFor(today.Date.AddDays(-2), today));
        Assert.Equal(today.AddDays(-ScreenTimeRules.MaxHistoryOffset).Key, ScreenTimeRules.PinFor(today.Date.AddDays(-400), today));
    }

    [Fact]
    public void S11924_a_day_is_found_among_a_periods_days_or_not()
    {
        ScreenTimeDay[] days = [new("2026-11-10", 0, [], 0), new("2026-11-11", 0, [], 0), new("2026-11-12", 0, [], 0)];

        Assert.Equal(1, ScreenTimeRules.DayIndex(days, new DateOnly(2026, 11, 11)));
        Assert.Null(ScreenTimeRules.DayIndex(days, new DateOnly(2026, 11, 13)));
    }
}
