using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22444] The widest a time, a date and a length can be: nothing the app writes is wider, in any language.</summary>
public sealed class HeldTimeTests
{
    private static double Wide(string text) => HeroFit.Ems(text) - 0.001;

    [Fact]
    public void S22444_no_time_of_the_day_is_wider_on_either_clock()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var cycle in new[] { HourCycle.H12, HourCycle.H24 })
            {
                foreach (var seconds in new[] { false, true })
                {
                    var held = HeroFit.Ems(HeldTime.Clock(locale, cycle, seconds));
                    for (var minute = 0; minute < 24 * 60; minute += 7)
                    {
                        var time = new TimeOnly(minute / 60, minute % 60, 59);
                        Assert.True(Wide(LocaleFormat.Time(locale, time, cycle, seconds)) <= held, $"{locale} {cycle}: {LocaleFormat.Time(locale, time, cycle, seconds)}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S22444_no_full_hour_of_a_sentence_is_wider()
        => Assert.All(Enum.GetValues<Locale>(), locale => Assert.All(
            Enumerable.Range(0, 24),
            h => Assert.True(Wide(LocaleFormat.HourSaid(locale, h)) <= HeroFit.Ems(HeldTime.HourSaid(locale)), $"{locale}: {LocaleFormat.HourSaid(locale, h)}")));

    [Fact]
    public void S22444_no_weekday_month_or_date_of_a_year_is_wider()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var width in Enum.GetValues<NameWidth>())
            {
                Assert.All(Enum.GetValues<DayOfWeek>(), d => Assert.True(Wide(LocaleFormat.WeekdayName(locale, d, width)) <= HeroFit.Ems(HeldTime.Weekday(locale, width))));
                Assert.All(Enumerable.Range(1, 12), m => Assert.True(Wide(LocaleFormat.MonthName(locale, m, width)) <= HeroFit.Ems(HeldTime.Month(locale, width))));
            }

            foreach (var style in Enum.GetValues<DateStyle>())
            {
                var held = HeroFit.Ems(HeldTime.Date(locale, style));
                for (var day = new DateOnly(2027, 1, 1); day.Year == 2027; day = day.AddDays(1))
                {
                    Assert.True(Wide(LocaleFormat.Date(locale, day, style)) <= held, $"{locale} {style}: {LocaleFormat.Date(locale, day, style)} over {HeldTime.Date(locale, style)}");
                }
            }
        }
    }

    [Theory]
    [InlineData(60, "59m")]
    [InlineData(120, "1h 59m")]
    [InlineData(24 * 60, "23h 59m")]
    [InlineData((10 * 60) + 1, "9h 59m")]
    [InlineData((20 * 60) + 1, "19h 59m")]
    [InlineData(26 * 60, "25h 59m")]
    public void S22444_the_length_under_a_limit_is_its_widest(int limit, string widest)
    {
        Assert.Equal(widest, HeldTime.Length(Locale.En, TimeSpan.FromMinutes(limit)));
        foreach (var locale in Enum.GetValues<Locale>())
        {
            var held = HeroFit.Ems(HeldTime.Length(locale, TimeSpan.FromMinutes(limit)));
            Assert.All(Enumerable.Range(1, limit - 1), m => Assert.True(Wide(Formatting.Duration(locale, TimeSpan.FromMinutes(m))) <= held, $"{locale}: {m} min"));
        }
    }

    [Fact]
    public void S22444_the_widest_of_a_kind_s_own_wordings_is_one_of_them()
    {
        Assert.Equal("Wednesday", HeldTime.Weekday(Locale.En));
        Assert.Equal("tomorrow", HeldTime.Widest(["today", "tomorrow", "now"]));
        Assert.Equal(string.Empty, HeldTime.Widest([]));
    }
}
