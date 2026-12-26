using Themia.Core.Localization;
using Themia.Sdk.Timers;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21517] Lengths of time and days in words.</summary>
public sealed class TimeWordsTests
{
    [Theory]
    [InlineData(3, 5, 0, 0, "3d 5h")]
    [InlineData(3, 0, 20, 0, "3d")]
    [InlineData(0, 20, 2, 1, "20h 3m")]
    [InlineData(0, 20, 0, 0, "20h")]
    [InlineData(0, 0, 59, 1, "1h")]
    [InlineData(0, 0, 0, 5, "1m")]
    [InlineData(0, 0, 0, 0, "1m")]
    public void S21517_a_length_is_its_two_units_that_say_most(int days, int hours, int minutes, int seconds, string length)
    {
        var span = new TimeSpan(days, hours, minutes, seconds);
        Assert.Equal(length, TimeWords.Length(Locale.En, span));
    }

    [Fact]
    public void S21517_a_day_is_today_tomorrow_or_its_weekday()
    {
        var today = new DateOnly(2026, 12, 23);
        Assert.Equal(["Today", "Tomorrow", "Friday"], Enumerable.Range(0, 3).Select(i => TimeWords.Day(Locale.En, today.AddDays(i), today)));
        Assert.Equal(("We", "Mi"), (TimeWords.TwoLetters(Locale.En, today.DayOfWeek), TimeWords.TwoLetters(Locale.De, today.DayOfWeek)));
        Assert.Equal(("6:45", "06:45"), (TimeWords.Bare("6:45 AM"), TimeWords.Bare("06:45")));
    }

    /// <summary>In Arabic the first two letters of every weekday are its article: seven columns said the same.</summary>
    [Fact]
    public void S21517_the_seven_days_in_two_letters_differ_in_every_language()
        => Assert.All(Enum.GetValues<Locale>(), l => Assert.Equal(7, Enum.GetValues<DayOfWeek>().Select(d => TimeWords.TwoLetters(l, d)).Distinct().Count()));
}
