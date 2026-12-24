using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Faces;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Date.Tests;

/// <summary>[S-10800]..[S-10802] [S-21477] [S-21479] The date widget's words, its config and the successors of its cut styles.</summary>
public sealed class DateTests
{
    private static readonly DateOnly Day = new(2026, 12, 23);

    private static readonly RegionValues Region = RegionFormat.Current with { WeekStart = WeekStartDay.Monday, FirstWeek = FirstWeekRule.FourDays };

    private static double Wide(string text, TypeStep step) => Math.Ceiling(HeroFit.Ems(text) * step.FontSize);

    [Fact]
    public void S10800_a_clone_keeps_the_style_and_there_is_no_size()
    {
        var config = new DateConfig { Style = DateWidgetStyle.Page };
        var copy = Assert.IsType<DateConfig>(config.Clone());
        Assert.NotSame(config, copy);
        Assert.Equal(DateWidgetStyle.Page, copy.Style);
        Assert.Null(typeof(DateConfig).GetProperty("Size"));
    }

    [Fact]
    public void S10801_the_day_is_said_through_the_languages_format()
    {
        var says = DateWords.Says(Locale.En, Day, Region);
        Assert.Equal(("Wednesday", "23", "December"), (says.Weekday.Now, says.Day.Now, says.Month.Now));
        Assert.Equal(("Wednesday, December 23", "December 23, 2026"), (says.Line.Now, says.Full.Now));
        Assert.Equal(("12/23/2026", "12/23", "/2026", false), (says.Numeric.Now, says.NumericDay.Now, says.NumericYear.Now, says.YearFirst));
        var german = DateWords.Says(Locale.De, Day, Region);
        Assert.Equal(("23.12.2026", "23.12.", "2026"), (german.Numeric.Now, german.NumericDay.Now, german.NumericYear.Now));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ja)]
    public void S10801_every_part_of_the_date_reads_as_the_apps_formatter_writes_it(Locale locale)
    {
        var says = DateWords.Says(locale, Day, Region);
        Assert.Equal(LocaleFormat.Date(locale, Day, DateStyle.Long), says.Full.Now);
        Assert.Equal(LocaleFormat.Date(locale, Day, DateStyle.Short), says.Numeric.Now);
        Assert.Equal(LocaleFormat.WeekdayName(locale, Day.DayOfWeek, NameWidth.Wide), says.Weekday.Now);
        Assert.Equal(LocaleFormat.MonthName(locale, Day.Month, NameWidth.Wide), says.Month.Now);
        Assert.Contains(LocaleFormat.Date(locale, Day, DateStyle.MonthDay), says.Line.Now);
        Assert.Contains(LocaleFormat.Integer(locale, WeekOfYear.Of(Day, Region)), says.Week.Now);
        Assert.Contains(Strings.Plural(locale, Str.WidgetsB_Habits_Units_Days, WeekOfYear.DaysLeft(Day)), says.Left.Now);
    }

    [Fact]
    public void S21477_the_week_and_the_days_left_are_said_in_the_language()
    {
        var says = DateWords.Says(Locale.En, Day, Region);
        Assert.Equal(("Week 52", "2026, week 52", "Wednesday, week 52"), (says.Week.Now, says.YearWeek.Now, says.WeekdayWeek.Now));
        Assert.Equal(("8 days left this year", "Week 52, 8 days left this year"), (says.Left.Now, says.Rest.Now));
        Assert.Equal("1 day left this year", DateWords.Says(Locale.En, new(2026, 12, 30), Region).Left.Now);
        Assert.Equal("Woche 52, noch 8 Tage in diesem Jahr", DateWords.Says(Locale.De, Day, Region).Rest.Now);
    }

    [Fact]
    public void S21476_the_numeric_date_is_its_two_parts_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            var says = DateWords.Says(locale, Day, Region);
            Assert.Equal(says.Numeric.Now, says.YearFirst ? says.NumericYear.Now + says.NumericDay.Now : says.NumericDay.Now + says.NumericYear.Now);
            Assert.NotEmpty(says.NumericYear.Now);
        }
    }

    [Fact]
    public void S21482_the_shortest_weekday_tells_the_day_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            Assert.Equal(7, Enum.GetValues<DayOfWeek>().Select(d => DateWords.Brief(locale, d)).Distinct(StringComparer.Ordinal).Count());
        }

        Assert.Equal(("Tu", "Th"), (DateWords.Brief(Locale.En, DayOfWeek.Tuesday), DateWords.Brief(Locale.En, DayOfWeek.Thursday)));
        Assert.Equal("火", DateWords.Brief(Locale.Ja, DayOfWeek.Tuesday));
    }

    [Fact]
    public void S15804_every_text_is_held_to_its_widest_day_so_the_face_never_changes_with_the_day()
    {
        foreach (var locale in new[] { Locale.En, Locale.De, Locale.Ja })
        {
            var first = DateWords.Says(locale, new(2026, 1, 1), Region);
            for (var day = new DateOnly(2026, 1, 1); day.Year == 2026; day = day.AddDays(1))
            {
                var says = DateWords.Says(locale, day, Region);
                Assert.True(HeroFit.Ems(says.Weekday.Now) <= HeroFit.Ems(says.Weekday.Widest) + 1e-9, $"{locale} {day}");
                Assert.True(HeroFit.Ems(says.Full.Now) <= HeroFit.Ems(says.Full.Widest) + 1e-9, $"{locale} {day}");
                Assert.True(HeroFit.Ems(says.Rest.Now) <= HeroFit.Ems(says.Rest.Widest) + 1e-9, $"{locale} {day}");
                Assert.Equal(DateFace.Written(first, 300, 200, false, Wide).Size, DateFace.Written(says, 300, 200, false, Wide).Size);
            }
        }
    }

    [Fact]
    public void S15804_a_short_day_and_the_longest_have_the_same_parts_on_the_same_steps()
    {
        foreach (var locale in new[] { Locale.En, Locale.De, Locale.Ja })
        {
            var (brief, longest) = (DateWords.Says(locale, new(2026, 5, 1), Region), DateWords.Says(locale, new(2026, 9, 30), Region));
            for (var width = 20; width <= 400; width += 20)
            {
                for (var height = 20; height <= 300; height += 20)
                {
                    static IEnumerable<(string, double, double)> Drawn(DatePlan plan) => plan.Lines.Select(l => (l.Part, l.Y, l.Step.FontSize));
                    Assert.Equal(Drawn(DateFace.Written(longest, width, height, false, Wide)), Drawn(DateFace.Written(brief, width, height, false, Wide)));
                    Assert.Equal(Drawn(DateFace.Page(longest, width, height, false, Wide)), Drawn(DateFace.Page(brief, width, height, false, Wide)));
                    Assert.Equal(Drawn(DateFace.Numbers(longest, width, height, false, Wide)), Drawn(DateFace.Numbers(brief, width, height, false, Wide)));
                }
            }
        }
    }

    [Theory]
    [InlineData("numeric", DateWidgetStyle.Numbers)]
    [InlineData("page", DateWidgetStyle.Page)]
    public void S21479_a_saved_date_of_a_cut_style_loads_as_its_successor(string stored, DateWidgetStyle style)
    {
        var config = JsonSerializer.Deserialize($$"""{"style":"{{stored}}"}""", DateJsonContext.Default.DateConfig)!;
        WidgetStyles.Repair(config);
        Assert.Equal(style, config.Style);
    }
}
