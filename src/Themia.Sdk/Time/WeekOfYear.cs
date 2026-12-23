using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Sdk;

/// <summary>[S-21471] Which week of a year is its first, as Windows' regional format counts it.</summary>
public enum FirstWeekRule
{
    /// <summary>The week with 1 January in it.</summary>
    FirstDay,

    /// <summary>The first week that is whole in the year.</summary>
    FullWeek,

    /// <summary>The first with four days or more in the year (ISO 8601, with a week that starts on Monday).</summary>
    FourDays,
}

/// <summary>
/// [S-21471] The number of a day's week in the region's own count, and what is left of its year: the one place, for every
/// widget that writes a week's number. Pure.
/// </summary>
public static class WeekOfYear
{
    /// <summary>The week of <paramref name="day"/> under <paramref name="region"/>: its week start and its first week; where Windows names no first week, by the start's own habit.</summary>
    public static int Of(DateOnly day, RegionValues region)
    {
        ArgumentNullException.ThrowIfNull(region);
        return Of(day, region.WeekStart, region.FirstWeek ?? HabitOf(region.WeekStart));
    }

    /// <summary>The first week that goes with a week's start: four days where it is Monday (ISO 8601), else the week with 1 January.</summary>
    public static FirstWeekRule HabitOf(WeekStartDay start) => start == WeekStartDay.Monday ? FirstWeekRule.FourDays : FirstWeekRule.FirstDay;

    /// <summary>
    /// The week of <paramref name="day"/>. The days before a year's first week count on from the year before. The last days
    /// of December are the next year's first week only under <see cref="FirstWeekRule.FourDays"/>; where the first week is the one with
    /// 1 January, the year keeps its last week whole in number (53), as calendars there print it.
    /// </summary>
    public static int Of(DateOnly day, WeekStartDay start, FirstWeekRule rule)
    {
        var year = day.Year;
        if (rule == FirstWeekRule.FourDays && year < DateOnly.MaxValue.Year && day.DayNumber >= First(year + 1, start, rule))
        {
            return 1;
        }

        var first = First(year, start, rule);
        if (day.DayNumber < first)
        {
            first = First(year - 1, start, rule);
        }

        return ((day.DayNumber - first) / 7) + 1;
    }

    /// <summary>The whole days after <paramref name="day"/> until its year ends: 0 on 31 December.</summary>
    public static int DaysLeft(DateOnly day) => (DateTime.IsLeapYear(day.Year) ? 366 : 365) - day.DayOfYear;

    /// <summary>The day number the first week of <paramref name="year"/> begins on (it may stand in December).</summary>
    private static int First(int year, WeekStartDay start, FirstWeekRule rule)
    {
        // The year 1 has no year before it to count on from: its first week is the one its first day is in.
        var january = new DateOnly(Math.Max(1, year), 1, 1);
        var before = CalendarDays.WeekStartOffset(january.DayOfWeek, start);
        var begins = january.DayNumber - before;
        var whole = rule switch
        {
            FirstWeekRule.FullWeek => before == 0,
            FirstWeekRule.FourDays => 7 - before >= 4,
            _ => true,
        };
        return whole || year <= 1 ? begins : begins + 7;
    }
}
