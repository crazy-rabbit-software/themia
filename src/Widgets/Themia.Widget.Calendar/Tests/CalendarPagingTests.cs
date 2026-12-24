using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20231] What the head's arrows can do.</summary>
public sealed class CalendarPagingTests
{
    [Fact]
    public void S20231_a_period_steps_both_ways()
        => Assert.Equal(new CalendarPaging(true, true), CalendarPaging.Periods);
}
