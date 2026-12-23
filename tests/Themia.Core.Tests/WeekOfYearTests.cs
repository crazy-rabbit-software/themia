using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21471] The week's number by the region's rule, and the days left in a year.</summary>
public sealed class WeekOfYearTests
{
    [Fact]
    public void S21471_monday_and_four_days_is_the_iso_week()
    {
        for (var day = new DateOnly(1999, 12, 20); day < new DateOnly(2031, 1, 10); day = day.AddDays(1))
        {
            Assert.Equal(ISOWeek.GetWeekOfYear(day.ToDateTime(TimeOnly.MinValue)), WeekOfYear.Of(day, WeekStartDay.Monday, FirstWeekRule.FourDays));
        }
    }

    [Theory]
    [InlineData(CalendarWeekRule.FirstDay, FirstWeekRule.FirstDay, WeekStartDay.Sunday, DayOfWeek.Sunday)]
    [InlineData(CalendarWeekRule.FirstDay, FirstWeekRule.FirstDay, WeekStartDay.Saturday, DayOfWeek.Saturday)]
    [InlineData(CalendarWeekRule.FirstFullWeek, FirstWeekRule.FullWeek, WeekStartDay.Sunday, DayOfWeek.Sunday)]
    [InlineData(CalendarWeekRule.FirstFullWeek, FirstWeekRule.FullWeek, WeekStartDay.Monday, DayOfWeek.Monday)]
    public void S21471_the_other_rules_count_as_windows_calendar_does(CalendarWeekRule theirs, FirstWeekRule ours, WeekStartDay start, DayOfWeek first)
    {
        var calendar = new GregorianCalendar();
        for (var day = new DateOnly(1999, 12, 20); day < new DateOnly(2031, 1, 10); day = day.AddDays(1))
        {
            Assert.Equal(calendar.GetWeekOfYear(day.ToDateTime(TimeOnly.MinValue), theirs, first), WeekOfYear.Of(day, start, ours));
        }
    }

    [Theory]
    [InlineData(WeekStartDay.Monday, null, 53)]
    [InlineData(WeekStartDay.Sunday, null, 1)]
    [InlineData(WeekStartDay.Sunday, FirstWeekRule.FourDays, 52)]
    [InlineData(WeekStartDay.Monday, FirstWeekRule.FirstDay, 1)]
    public void S21471_windows_first_week_wins_over_the_week_starts_habit(WeekStartDay start, FirstWeekRule? said, int week)
        => Assert.Equal(week, WeekOfYear.Of(new DateOnly(2027, 1, 1), new RegionValues(true, start, TemperatureUnit.Celsius) { FirstWeek = said }));

    [Theory]
    [InlineData(2026, 12, 23, 8)]
    [InlineData(2026, 12, 31, 0)]
    [InlineData(2026, 1, 1, 364)]
    [InlineData(2028, 1, 1, 365)]
    [InlineData(2028, 2, 29, 306)]
    public void S21471_the_days_left_are_the_whole_days_after_today(int year, int month, int day, int left)
        => Assert.Equal(left, WeekOfYear.DaysLeft(new DateOnly(year, month, day)));

    [Fact]
    public void S21471_windows_raw_first_week_is_read_and_kept_beside_a_chosen_format()
    {
        var plain = new RegionValues(true, WeekStartDay.Monday, TemperatureUnit.Celsius);
        Assert.Equal(FirstWeekRule.FirstDay, RegionFormat.FromWindows("HH:mm", 0, 0, plain, 0).FirstWeek);
        Assert.Equal(FirstWeekRule.FullWeek, RegionFormat.FromWindows("HH:mm", 0, 0, plain, 1).FirstWeek);
        Assert.Null(RegionFormat.FromWindows("HH:mm", 0, 0, plain, 9).FirstWeek);
        var windows = RegionFormat.FromWindows("HH:mm", 0, 0, plain, 2);
        Assert.Equal(FirstWeekRule.FourDays, RegionFormat.Resolve(new RegionPreferences { Clock = ClockHours.Twelve }, windows).FirstWeek);
    }
}
