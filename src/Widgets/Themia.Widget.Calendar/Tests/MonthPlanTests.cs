using Themia.Core.Model;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-11544] The weeks a month draws.</summary>
public sealed class MonthPlanTests
{
    [Fact]
    public void S11544_a_month_draws_the_weeks_it_has_a_day_in()
    {
        Assert.Equal(5, MonthPlan.Shown(new DateOnly(2026, 12, 23), WeekStartDay.Sunday).Count);
        Assert.Equal(6, MonthPlan.Shown(new DateOnly(2026, 8, 1), WeekStartDay.Monday).Count);
        var february = MonthPlan.Shown(new DateOnly(2027, 2, 10), WeekStartDay.Monday);
        Assert.Equal([new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 8), new DateOnly(2027, 2, 15), new DateOnly(2027, 2, 22)], february);
    }
}
