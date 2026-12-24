using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.WeatherForecast.Tests;

/// <summary>[S-21210] The sentence over the days and its line.</summary>
public sealed class ForecastSayTests
{
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    /// <summary>A week from Wednesday on: r a wet day, s a day of snow, d a dry one, ? one whose rain is not known.</summary>
    private static ForecastWeek Week(string days) => ForecastWeek.Of(
        [.. days.Select((c, i) => c switch
        {
            'r' => new ForecastDay(Wednesday.AddDays(i), 61, 5, 12, 5 + i) { PrecipitationChance = 80 },
            's' => new ForecastDay(Wednesday.AddDays(i), 73, -4, 0, 5 + i) { PrecipitationChance = 80 },
            'd' => new ForecastDay(Wednesday.AddDays(i), 3, 5, 12, 0) { PrecipitationChance = 5 },
            _ => new ForecastDay(Wednesday.AddDays(i), 3, 5, 12, null),
        })],
        Wednesday,
        Locale.En);

    [Theory]
    [InlineData("rddddrd", "Dry tomorrow to Sunday|Dry from tomorrow|Dry from Thu", "Rain today and again on Monday|Rain again on Monday|Rain Monday|Rain Mon")]
    [InlineData("rrddrrr", "Dry Friday to Saturday|Dry from Friday|Dry from Fri", "Rain until Thursday, again on Sunday|Rain today and tomorrow|Rain today")]
    [InlineData("rrdddd", "Dry from Friday|Dry from Fri", "Rain today and tomorrow|Rain today")]
    [InlineData("rrrdrr", "Saturday stays dry|Sat stays dry", "Rain until Friday, again on Sunday|Rain until Friday|Rain until Fri")]
    [InlineData("rdrr", "Tomorrow stays dry|Thu stays dry", "Rain today and again on Friday|Rain again on Friday|Rain Friday|Rain Fri")]
    [InlineData("drrr", "Dry today", "Rain tomorrow")]
    [InlineData("ddrdd", "Dry today and tomorrow|Dry today", "Rain on Friday|Rain Friday|Rain Fri")]
    [InlineData("dddrr", "Dry today to Friday|Dry today to Fri|Dry today", "Rain on Saturday|Rain Saturday|Rain Sat")]
    [InlineData("ddddddd", "Dry all week", "No rain in sight")]
    [InlineData("rrr", "Rain every day", "Least rain today")]
    [InlineData("sss", "Snow every day", "Least snow today")]
    [InlineData("sdddr", "Dry tomorrow to Saturday|Dry from tomorrow|Dry from Thu", "Rain today and again on Sunday")]
    [InlineData("sddds", "Dry tomorrow to Saturday|Dry from tomorrow|Dry from Thu", "Snow today and again on Sunday")]
    [InlineData("???", "Overcast", "")]
    public void S21210_the_days_in_a_sentence(string days, string answer, string line)
    {
        var week = Week(days);
        Assert.Equal(answer.Split('|'), ForecastSay.Answer(week));
        if (line.Length > 0)
        {
            Assert.Equal(line.Split('|'), ForecastSay.Line(week).Take(line.Split('|').Length));
        }
    }

    [Fact]
    public void S21210_a_run_that_starts_later_than_the_day_after_tomorrow_is_not_the_answer()
    {
        Assert.Null(ForecastSay.DryRun(Week("rrrddd")));
        Assert.Equal(new ForecastRun(2, 3), ForecastSay.DryRun(Week("rrddr")));

        // A longer run later never hides behind a shorter one that starts soon.
        Assert.Equal(new ForecastRun(2, 5), ForecastSay.DryRun(Week("drdddd")));
    }

    [Fact]
    public void S21210_days_gone_by_are_no_forecast_and_a_missing_date_ends_a_run()
    {
        var week = Week("ddddd");
        Assert.Equal([Wednesday.AddDays(3), Wednesday.AddDays(4)], ForecastWeek.Of(week.Days, Wednesday.AddDays(3), Locale.En).Days.Select(d => d.Day));
        Assert.Equal(new ForecastRun(0, 1), ForecastSay.DryRun(week with { Days = [week.Days[0], week.Days[1], week.Days[3]] }));
        Assert.Empty(ForecastSay.Answer(week with { Days = [] }));
    }

    [Fact]
    public void S21210_the_least_rain_of_a_wet_week_names_its_day_as_it_is_said()
    {
        ForecastWeek Least(int at) => Week("rrrr") with { Days = [.. Week("rrrr").Days.Select((d, i) => i == at ? d with { Precipitation = 2 } : d)] };
        Assert.Equal(["Least rain today", "Least rain tomorrow", "Least rain on Friday"], new[] { 0, 1, 2 }.Select(i => ForecastSay.Line(Least(i))[0]));
    }

    [Fact]
    public void S21210_a_percent_and_a_day_read_as_the_app_writes_them()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            var week = Week("rddddrd") with { Locale = locale };
            Assert.Contains(LocaleFormat.Percent(locale, 80), ForecastSay.Now(week)[0], StringComparison.Ordinal);
            Assert.Contains(WeatherWords.Day(locale, Wednesday.AddDays(4), Wednesday), ForecastSay.Answer(week)[0], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S21211_a_small_card_says_today()
    {
        var sheet = ForecastSheet.Small(Week("rddddrd"), null);
        var both = WeatherWords.HighLow(Week("r").Days[0]).Words;
        Assert.Equal((both, "Today", both), (sheet.Tag[0].Words, sheet.PairName[0].Words, sheet.PairValue[0].Words));
        Assert.Equal(["Light rain, 80%", "Rain, 80%"], sheet.Answer.Select(t => t.Words));
        Assert.Equal("Rain", sheet.AnswerElse[^1].Words);
        Assert.Equal("Dry tomorrow to Sunday", sheet.Line[0].Words);
        Assert.Equal(["Overcast"], ForecastSheet.Small(Week("d"), null).Answer.Select(t => t.Words));
    }

    [Fact]
    public void S20416_the_rolled_up_bar_shows_the_skies_from_today_on()
    {
        Assert.Equal(Enumerable.Range(0, 5).Select(Wednesday.AddDays), ForecastSheet.Overview(Week("rdrdrdrd")).Select(d => d.Day));
        Assert.Empty(ForecastSheet.Overview(Week("r") with { Days = [new ForecastDay(Wednesday, null, null, null, null)] }));
    }
}
