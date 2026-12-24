using Themia.Core.Model;
using Themia.Core.Office;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-11544] [S-21822] The weeks a month draws, and how a chip of the week's band looks.</summary>
public sealed class MonthPlanTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.Utc;

    /// <summary>Monday 2026-11-16, the first day of a Monday week.</summary>
    private static readonly DateOnly Monday = new(2026, 11, 16);

    private static CalendarEvent Timed(string id, DateOnly day, int hour, int hours = 1) => new()
    {
        Id = id,
        Subject = id,
        Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero),
        End = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero).AddHours(hours),
    };

    private static CalendarEvent AllDay(string id, DateOnly first, int days) => CalendarEvent.AllDayEvent(id, id, first, first.AddDays(days));

    [Fact]
    public void S11547_every_month_is_six_rows_from_its_week_start()
    {
        // November 2026 from Sunday: five weeks of its own, the sixth wholly December's.
        var november = MonthPlan.Weeks(new DateOnly(2026, 11, 15), WeekStartDay.Sunday);
        Assert.Equal(6, november.Count);
        Assert.Equal(new DateOnly(2026, 11, 1), november[0]);
        Assert.Equal(new DateOnly(2026, 12, 6), november[5]);
        Assert.All(november, w => Assert.Equal(DayOfWeek.Sunday, w.DayOfWeek));

        // August 2026 from Monday: six weeks of its own, the 31st in the last row.
        var august = MonthPlan.Weeks(new DateOnly(2026, 8, 1), WeekStartDay.Monday);
        Assert.Equal(new DateOnly(2026, 7, 27), august[0]);
        Assert.True(august[5] <= new DateOnly(2026, 8, 31) && new DateOnly(2026, 8, 31) < august[5].AddDays(7));
        Assert.All(august, w => Assert.Equal(DayOfWeek.Monday, w.DayOfWeek));

        // February 2027 from Monday: four whole weeks, still six rows.
        var february = MonthPlan.Weeks(new DateOnly(2027, 2, 10), WeekStartDay.Monday);
        Assert.Equal((new DateOnly(2027, 2, 1), new DateOnly(2027, 3, 8)), (february[0], february[5]));
    }

    [Fact]
    public void S11547_spans_are_bars_and_a_days_meetings_are_timed_lines()
    {
        var overnight = Timed("train", Monday, 22, hours: 9);
        var meeting = Timed("standup", Monday, 9);
        var holiday = AllDay("holiday", Monday, 1);
        var week = CalendarFit.Bars([overnight, meeting, holiday], [new Birthday("Ana", 11, 17, null)], Monday, 7, Zone, singleTimed: true);

        MonthChipLook Of(string id) => MonthPlan.Look(week.Single(c => c.Item.Event?.Id == id), Zone);
        Assert.Equal(MonthChipLook.Timed, Of("standup"));
        Assert.Equal(MonthChipLook.Bar, Of("holiday"));
        Assert.Equal(MonthChipLook.Bar, Of("train"));
        Assert.Equal(MonthChipLook.Bar, MonthPlan.Look(week.Single(c => c.Item.IsBirthday), Zone));

        // All-day items and birthdays come before the day's meetings on its lines.
        Assert.True(week.Single(c => c.Item.Event?.Id == "holiday").Lane < week.Single(c => c.Item.Event?.Id == "standup").Lane);
    }

    [Fact]
    public void S21822_a_month_draws_the_weeks_it_has_a_day_in()
    {
        Assert.Equal(5, MonthPlan.Shown(new DateOnly(2026, 12, 23), WeekStartDay.Sunday).Count);
        Assert.Equal(6, MonthPlan.Shown(new DateOnly(2026, 8, 1), WeekStartDay.Monday).Count);
        var february = MonthPlan.Shown(new DateOnly(2027, 2, 10), WeekStartDay.Monday);
        Assert.Equal([new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 8), new DateOnly(2027, 2, 15), new DateOnly(2027, 2, 22)], february);
    }
}
