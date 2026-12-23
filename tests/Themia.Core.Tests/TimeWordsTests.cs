using Themia.Core.Localization;
using Themia.Sdk.Timers;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21517] Lengths of time and days in words.</summary>
public sealed class TimeWordsTests
{
    [Theory]
    [InlineData(3, 5, 0, 0, "3 d 5 h", "3 d")]
    [InlineData(3, 0, 20, 0, "3 d", "3 d")]
    [InlineData(0, 20, 2, 1, "20 h 3 min", "20 h")]
    [InlineData(0, 20, 0, 0, "20 h", "20 h")]
    [InlineData(0, 0, 59, 1, "1 h", "1 h")]
    [InlineData(0, 0, 0, 5, "1 min", "1 min")]
    [InlineData(0, 0, 0, 0, "1 min", "1 min")]
    public void S21517_a_length_is_its_two_units_that_say_most(int days, int hours, int minutes, int seconds, string length, string largest)
    {
        var span = new TimeSpan(days, hours, minutes, seconds);
        Assert.Equal((length, largest), (TimeWords.Length(Locale.En, span), TimeWords.Largest(Locale.En, span)));
    }

    [Fact]
    public void S21517_a_day_is_today_tomorrow_or_its_weekday()
    {
        var today = new DateOnly(2026, 12, 23);
        Assert.Equal(["Today", "Tomorrow", "Friday"], Enumerable.Range(0, 3).Select(i => TimeWords.Day(Locale.En, today.AddDays(i), today)));
        Assert.Equal("Friday, Dec 25", TimeWords.LongDay(Locale.En, today.AddDays(2)));
        Assert.Equal("Friday, December 25", TimeWords.LongDay(Locale.En, today.AddDays(2), DateStyle.MonthDay));
        Assert.Equal(("We", "Mi"), (TimeWords.TwoLetters(Locale.En, today.DayOfWeek), TimeWords.TwoLetters(Locale.De, today.DayOfWeek)));
        Assert.Equal(("6:45", "06:45"), (TimeWords.Bare("6:45 AM"), TimeWords.Bare("06:45")));
    }
}
