using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20231] What the head's arrows can do.</summary>
public sealed class CalendarPagingTests
{
    [Theory]
    [InlineData(0, 1, false, false)]
    [InlineData(0, 3, false, true)]
    [InlineData(1, 3, true, true)]
    [InlineData(2, 3, true, false)]
    public void S20231_an_arrow_acts_only_where_there_is_a_page_that_way(int page, int pages, bool back, bool forward)
        => Assert.Equal(new CalendarPaging(back, forward), CalendarPaging.Pages(page, pages));

    [Fact]
    public void S20231_a_period_steps_both_ways()
        => Assert.Equal(new CalendarPaging(true, true), CalendarPaging.Periods);
}
