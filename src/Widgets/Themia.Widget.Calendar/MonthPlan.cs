using Themia.Core.Model;
using Themia.Core.Office;

namespace Themia.Widget.Calendar;

/// <summary>[S-11544] The weeks a month draws. Pure.</summary>
public static class MonthPlan
{
    /// <summary>[S-11544] The first day of each week the month of <paramref name="anchor"/> has a day in: four to six.</summary>
    public static IReadOnlyList<DateOnly> Shown(DateOnly anchor, WeekStartDay start)
        => [.. CalendarRules.MonthCells(anchor, start).Chunk(7)
            .Where(week => week.Any(day => (day.Year, day.Month) == (anchor.Year, anchor.Month)))
            .Select(week => week[0])];
}
