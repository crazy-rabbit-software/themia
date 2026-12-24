using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21189] What the weather widgets say in the same way.</summary>
public sealed class WeatherWordsTests
{
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    private static ForecastDay Day(double? rain, double? chance) => new(Wednesday, 3, 6.2, 12.8, rain) { PrecipitationChance = chance };

    [Theory]
    [InlineData(1.0, 0.0, true)]
    [InlineData(0.9, 49.0, false)]
    [InlineData(0.0, 50.0, true)]
    [InlineData(null, null, false)]
    [InlineData(null, 80.0, true)]
    public void S21189_a_day_is_wet_by_its_rain_or_its_chance(double? rain, double? chance, bool wet)
        => Assert.Equal(wet, WeatherWords.IsWet(Day(rain, chance)));

    [Theory]
    [InlineData(0.2, 50.0, true)]
    [InlineData(0.1, 90.0, false)]
    [InlineData(2.0, 49.0, false)]
    [InlineData(0.2, null, true)]
    [InlineData(null, 90.0, false)]
    public void S21189_an_hour_is_wet_by_both(double? rain, double? chance, bool wet)
        => Assert.Equal(wet, WeatherWords.IsWet(new WeatherHour(DateTimeOffset.UnixEpoch) { Precipitation = rain, PrecipitationChance = chance }));

    [Fact]
    public void S21189_a_high_and_a_low_are_written_one_way()
    {
        Assert.Equal("13° 6°", WeatherWords.HighLow(Day(0, 0)).Words);
        Assert.Equal("Overcast\u200213° 6°", WeatherWords.HighLowFact(Day(0, 0), "Overcast").Text);
        Assert.Equal((68, 20, null), (WeatherWords.In(TemperatureUnit.Fahrenheit, 20), WeatherWords.In(TemperatureUnit.Celsius, 20), WeatherWords.In(TemperatureUnit.Celsius, null)));
    }

    [Fact]
    public void S21189_days_are_named_from_today_and_the_seventh_by_its_date()
    {
        string Name(int ahead, NameWidth width = NameWidth.Wide) => WeatherWords.Day(Locale.En, Wednesday.AddDays(ahead), Wednesday, width);
        Assert.Equal(["Today", "Tomorrow", "Friday", "Tuesday"], new[] { 0, 1, 2, 6 }.Select(d => Name(d)));
        Assert.Equal(["Today", "Thu", "Fri"], new[] { 0, 1, 2 }.Select(d => Name(d, NameWidth.Short)));
        Assert.Equal(LocaleFormat.Date(Locale.En, Wednesday.AddDays(7), DateStyle.WeekdayMonthDayShort), Name(7));
        Assert.Equal("Freitag", WeatherWords.Day(Locale.De, Wednesday.AddDays(2), Wednesday));
    }

    [Fact]
    public void S21189_the_sky_inside_a_sentence_keeps_a_german_noun()
    {
        Assert.Equal(("overcast", "Bedeckt"), (WeatherWords.Inside(Locale.En, "Overcast"), WeatherWords.Inside(Locale.De, "Bedeckt")));
        Assert.Equal((string.Empty, "UV"), (WeatherWords.Inside(Locale.En, string.Empty), WeatherWords.Inside(Locale.En, "UV")));
    }

    [Fact]
    public void S21189_an_amount_and_its_chance_longest_first()
    {
        Assert.Equal(["2.6 mm, 75% chance", "2.6 mm, 75%", "2.6 mm"], WeatherWords.AmountChance(Locale.En, 2.6, 75));
        Assert.Equal(["0 mm"], WeatherWords.AmountChance(Locale.En, 0, null));
        Assert.Equal("--", WeatherWords.Millimetres(Locale.En, null));
    }

    [Fact]
    public void S21189_a_wording_keeps_the_room_of_the_longest_weekday_and_the_widest_hour()
    {
        var today = new DateOnly(2026, 12, 23);
        var friday = today.AddDays(2);
        Assert.Equal("Dry from Friday", WeatherWords.OnAnyDay(Locale.En, "Dry from Friday", friday, today).Words);
        Assert.Contains($"Dry from {HeldTime.Weekday(Locale.En)}", WeatherWords.OnAnyDay(Locale.En, "Dry from Friday", friday, today).Held.Select(h => h.Words));
        Assert.Contains($"Dry from {HeldTime.Weekday(Locale.En, NameWidth.Short)}", WeatherWords.OnAnyDay(Locale.En, "Dry from Fri", friday, today).Held.Select(h => h.Words));
        Assert.Contains($"Trocken ab {HeldTime.Weekday(Locale.De)}", WeatherWords.OnAnyDay(Locale.De, "Trocken ab Freitag", friday, today).Held.Select(h => h.Words));
        Assert.Empty(WeatherWords.OnAnyDay(Locale.En, "Dry all week", friday, today).Held);
        Assert.Contains($"Rain from {HeldTime.HourSaid(Locale.En)}", WeatherWords.AtAnyHour(Locale.En, "Rain from 9 AM", "9 AM").Held.Select(h => h.Words));

        var day = new ForecastDay(today, 3, 6, 13, 0);
        Assert.Equal((WeatherWords.HighLow(day), "-88° -88°"), (WeatherWords.HeldHighLow(day), Assert.Single(WeatherWords.HeldHighLow(day).Held).Words));
    }
}
