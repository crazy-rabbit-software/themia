using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.WeatherNow.Tests;

/// <summary>[S-21190]..[S-21194] The weather now: its one line of news, its forms, its facts and its hours.</summary>
public sealed class WeatherNowTests
{
    private static readonly WidgetDescriptor Kind = new WeatherNowModule().Descriptor;
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    private static DateTimeOffset At(int hour, int minute = 0, int days = 0) => new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero).AddDays(days).AddHours(hour).AddMinutes(minute);

    private static ForecastDay Day(int ahead, double high = 13, double low = 6, double rain = 0, double chance = 5, int code = 3)
        => new(Wednesday.AddDays(ahead), code, low, high, rain) { PrecipitationChance = chance, UvMax = 1, Sunrise = new TimeOnly(8, 11), Sunset = new TimeOnly(16, 38) };

    /// <summary>The weather at ten forty; <paramref name="wet"/>: the hours, from today's midnight, in which it rains.</summary>
    private static NowSky Sky(IEnumerable<int>? wet = null, int hour = 10, int code = 3, Locale locale = Locale.En, bool hours = true, double gusts = 20, double cold = 5, IReadOnlyList<ForecastDay>? days = null)
    {
        var rains = (wet ?? []).ToHashSet();
        WeatherHour[] held = [.. Enumerable.Range(hour - 1, 50).Select(h => new WeatherHour(At(h))
        {
            Temperature = cold + (h % 24 / 4.0),
            FeelsLike = cold,
            Precipitation = rains.Contains(h - 1) ? 1.3 : 0,
            PrecipitationChance = rains.Contains(h - 1) ? 75 : 5,
            Gusts = h == 17 ? gusts : 10,
        })];
        var reading = new CurrentWeather(9.4, 7.6, 80, 14, code) { WindDirection = 225, Days = days ?? [Day(0), Day(1, 12, 5)] };
        return new NowSky(reading, hours ? new WeatherHours(held, []) : null, TemperatureUnit.Celsius, At(hour, 40), TimeZoneInfo.Utc, locale);
    }

    private static string News(NowSky sky) => WeatherNowSay.News(sky).Full;

    [Fact]
    public void S13904_it_is_called_weather_summary_in_every_language()
    {
        Assert.Equal(("Weather summary", "Wetterübersicht"), (Kind.Label.Text(Locale.En), Kind.Label.Text(Locale.De)));
        Assert.All(Enum.GetValues<Locale>(), locale => Assert.False(string.IsNullOrWhiteSpace(Kind.Label.Text(locale))));
    }

    [Fact]
    public void S21190_it_has_one_look_a_title_bar_and_no_item_choice()
    {
        var config = new WeatherNowConfig();
        Assert.IsNotAssignableFrom<IStyled>(config);
        config.Head.Title = "Out";
        Assert.Equal("Out", ((WeatherNowConfig)config.Clone()).Head.Title);
        Assert.Equal((300, 200), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal((300, 170), (Kind.Sizing(config).Natural.Width, Kind.Sizing(config).Natural.Height));
        Assert.Empty(Kind.Sizing(config).Problems());
    }

    [Fact]
    public void S21190_only_a_clear_night_is_the_moon()
    {
        var today = Day(0);
        Assert.True(WeatherGlyph.IsNight(today, new TimeOnly(6, 0)));
        Assert.False(WeatherGlyph.IsNight(today, new TimeOnly(8, 11)));
        Assert.True(WeatherGlyph.IsNight(today, new TimeOnly(16, 38)));
        Assert.False(WeatherGlyph.IsNight(today with { Sunset = null }, new TimeOnly(23, 0)));
        Assert.False(WeatherGlyph.IsNight(null, new TimeOnly(23, 0)));
        Assert.NotEqual(WeatherGlyph.Of(WeatherLook.Clear), WeatherGlyph.Of(WeatherLook.Clear, night: true));
        Assert.Equal(WeatherGlyph.Of(WeatherLook.Rain), WeatherGlyph.Of(WeatherLook.Rain, night: true));
    }

    [Fact]
    public void S21191_rain_on_its_way_is_named_by_the_hour_it_starts()
    {
        Assert.Equal("Rain from 11 AM", News(Sky([11, 12])));
        var news = WeatherNowSay.News(Sky([11, 12]));
        Assert.Equal(("Rain 11 AM", "Rain at 11 AM", "Rain", "11 AM"), (news.Short, news.Pair, news.Top, news.Under));
        Assert.Equal("Snow from 11 AM", News(Sky([11], cold: -9)));
        Assert.Equal("Rain soon", News(Sky([10])));
    }

    [Fact]
    public void S21191_rain_now_says_until_when_over_midnight_too()
    {
        Assert.Equal("Rain until 1 PM", News(Sky([10, 11, 12], code: 63)));
        Assert.Equal("Rain until 2 AM", News(Sky([22, 23, 24, 25], hour: 22, code: 63)));
        Assert.Equal("Until 1 PM", WeatherNowSay.News(Sky([10, 11, 12], code: 63)).Pair);
        Assert.Equal("Snow until 1 PM", News(Sky([10, 11, 12], code: 73)));
        Assert.Equal("No end of rain in sight", News(Sky(Enumerable.Range(9, 60), code: 63)));
        Assert.Equal("Dry soon", News(Sky(code: 61)));
    }

    [Fact]
    public void S21191_rain_counts_for_twelve_hours_and_for_the_rest_of_today()
    {
        Assert.Equal("Rain from 11 PM", News(Sky([23], hour: 8)));
        Assert.Equal("Rain from 9 AM", News(Sky([33], hour: 22)));
        Assert.Equal("Dry until morning", News(Sky([40], hour: 22)));
    }

    [Fact]
    public void S21191_then_a_gust_then_another_temperature_then_dry()
    {
        Assert.Equal("Gusts of 62 km/h at 5 PM", News(Sky(gusts: 62)));
        Assert.Equal("Dry today", News(Sky(gusts: 49.9)));
        Assert.Equal("6° colder tomorrow", News(Sky(days: [Day(0, 13), Day(1, 7)])));
        Assert.Equal("5° warmer tomorrow", News(Sky(days: [Day(0, 13), Day(1, 18)])));
        Assert.Equal("Dry today", News(Sky(days: [Day(0, 13), Day(1, 9)])));
        Assert.Equal("Dry until morning", News(Sky(hour: 18)));
    }

    [Fact]
    public void S21191_with_no_hours_the_day_speaks()
    {
        Assert.Equal("Rain today, 75%", News(Sky(hours: false, days: [Day(0, rain: 2.6, chance: 75)])));
        Assert.Equal("Dry today", News(Sky(hours: false)));
        Assert.Equal(string.Empty, News(Sky(hours: false, days: [])));

        // An answer kept over midnight names no day that is not today's.
        Assert.Null(Sky(days: [Day(-1), Day(0)]).Day(1));
    }

    [Fact]
    public void S21191_an_hour_a_percent_and_a_degree_read_as_the_app_writes_them()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.EndsWith(" " + LocaleFormat.HourSaid(locale, 11), News(Sky([11], locale: locale)), StringComparison.Ordinal);
            var plot = WeatherNowHours.Of(Sky([11, 12], locale: locale), 300, 100, tall: true, Wide);
            Assert.Equal(LocaleFormat.Hour(locale, 12), plot.Labels[1].Text);
            Assert.EndsWith(LocaleFormat.Percent(locale, 75), News(Sky(hours: false, locale: locale, days: [Day(0, rain: 2.6, chance: 75)])), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void S21193_no_row_says_what_the_line_over_it_says()
    {
        List<FactRow> Rows(NowSky sky) => [.. WeatherNowSheet.Facts(sky, 1)[0]];
        FactRow Row(NowSky sky, string name) => Rows(sky).Single(f => f.Name == name);

        Assert.Equal(["14 km/h SW"], Row(Sky(gusts: 62), "Wind").Values.Select(v => v.Text));
        Assert.DoesNotContain(Row(Sky(days: [Day(0, 13), Day(1, 7)]), "Tomorrow").Values, v => v.Text.Contains("colder", StringComparison.Ordinal));
        Assert.Equal(["2.6 mm"], Row(Sky(hours: false, days: [Day(0, rain: 2.6, chance: 75)]), "Rain today").Values.Select(v => v.Text));
        Assert.DoesNotContain(WeatherNowSheet.Facts(Sky(hours: false, days: []), 1).SelectMany(c => c), f => f.Name == "Feels like");

        var sheet = WeatherNowSheet.Of(Sky([11, 12]), null);
        var facts = Rows(Sky([11, 12]));
        Assert.Contains("feels", sheet.LineOver!([.. facts.Take(2)])[0].Words, StringComparison.Ordinal);
        Assert.Equal(["Rain from 11 AM", "Rain 11 AM"], sheet.LineOver(facts).Select(l => l.Words));
    }

    [Fact]
    public void S21192_the_sentence_names_the_temperature_and_the_sky_and_the_line_the_news()
    {
        var sheet = WeatherNowSheet.Of(Sky([11, 12]), null);
        Assert.Equal(["9 °C, overcast"], sheet.Answer.Select(a => a.Words));
        Assert.Equal(["Rain from 11 AM, feels 8°", "Rain 11 AM, feels 8°", "Rain from 11 AM", "Rain 11 AM"], sheet.Line.Select(a => a.Words));
        Assert.Equal(("High 13°", "Low 6°", "13° 6°"), (sheet.Figure!.Words, sheet.FigureLine!.Words, sheet.StripFigure!.Words));
        Assert.Equal("9 °C, overcast\nRain from 11 AM, feels 8°\nFrom 8:12 AM", WeatherNowSheet.Tooltip(WeatherNowSheet.Of(Sky([11, 12]), "From 8:12 AM")));
    }

    [Fact]
    public void S21192_a_reading_with_nothing_beside_it_still_stands()
    {
        var bare = new NowSky(new CurrentWeather(7, null, null, null, null), null, TemperatureUnit.Fahrenheit, At(10), TimeZoneInfo.Utc, Locale.En);
        var sheet = WeatherNowSheet.Of(bare, null);
        Assert.StartsWith("7 °F", sheet.Answer[0].Words, StringComparison.Ordinal);
        Assert.Empty(sheet.Line);
        Assert.False(sheet.Graph);
        Assert.True(sheet.NoStripFigure);
        for (var columns = 1; columns <= 3; columns++)
        {
            Assert.Empty(sheet.Facts(columns));
        }
    }

    [Fact]
    public void S21193_more_columns_never_say_less_and_no_fact_twice()
    {
        var sky = Sky([11, 12], days: [.. Enumerable.Range(0, 7).Select(i => Day(i))]);
        List<string> last = [];
        for (var columns = 1; columns <= 3; columns++)
        {
            var names = WeatherNowSheet.Facts(sky, columns).SelectMany(c => c).Select(f => f.Name).ToList();
            Assert.Equal(names.Count, names.Distinct().Count());
            Assert.Subset(names.ToHashSet(), last.ToHashSet());
            last = names;
        }

        Assert.Equal(["Tomorrow", "Wind", "Rain today", "UV", "Sunset", "Feels like"], WeatherNowSheet.Facts(sky, 1)[0].Select(f => f.Name));
    }

    [Fact]
    public void S21193_the_facts_in_words()
    {
        var facts = WeatherNowSheet.Facts(Sky([11], gusts: 41, days: [Day(0, rain: 2.6, chance: 75), Day(1, 12, 5)]), 1)[0];
        Assert.Equal(["Overcast, 1° colder\u200212° 5°", "1° colder\u200212° 5°", "12° 5°"], facts[0].Values.Select(v => v.Text));
        Assert.Equal(["14 km/h SW, gusts 41 at 5 PM", "14 km/h SW, gusts 41", "14 km/h, gusts 41", "14 km/h SW"], facts[1].Values.Select(v => v.Text));
        Assert.Equal(["2.6 mm, 75% chance", "2.6 mm, 75%", "2.6 mm"], facts[2].Values.Select(v => v.Text));
        Assert.Equal("1, low all day", facts[3].Values[0].Text);
    }

    [Fact]
    public void S21193_after_sunset_the_next_edge_is_tomorrows_sunrise()
        => Assert.Contains("Sunrise", WeatherNowSheet.Facts(Sky(hour: 20), 1)[0].Select(f => f.Name));

    [Theory]
    [InlineData(160)]
    [InlineData(300)]
    [InlineData(800)]
    public void S21194_a_slot_of_two_hours_for_every_fifty(double width)
    {
        var plot = WeatherNowHours.Of(Sky([11, 12]), width, 100, tall: true, Wide);
        var slots = (int)(width / 50);
        Assert.Equal(slots, plot.Labels.Count);
        Assert.Equal(("Now", "12 PM"), (plot.Labels[0].Text, plot.Labels[1].Text));
        Assert.Equal("9°", plot.Figures[0].Words);
        Assert.Equal((0, width), (plot.Line[0].X, plot.Line[^1].X));
        Assert.All(plot.Line, p => Assert.InRange(p.Y, 24, 86));
        Assert.All(plot.Figures, f => Assert.True(f.Top >= 0));

        // Rain in the hours from eleven and twelve, each between its two hour marks, under the line.
        Assert.Equal(2, plot.Rain.Count);
        var half = width / slots / 2;
        Assert.Equal((2 * half) + 2, plot.Rain[0].Left, 6);
        Assert.All(plot.Rain, r => Assert.True(r.Height >= 5 && r.Height < 100 - plot.Line.Max(p => p.Y)));
    }

    private static double Wide(string words) => AnswerWalk.Measure(words, AnswerType.Caption);

    /// <summary>However steep the line climbs, it never runs through a figure.</summary>
    [Fact]
    public void S21194_a_figure_stands_clear_of_the_line_over_its_whole_width()
    {
        foreach (var (width, foot) in new[] { (110.0, 150.0), (300.0, 60.0), (400.0, 400.0), (800.0, 260.0) })
        {
            var plot = WeatherNowHours.Of(Sky([11, 12]), width, foot, tall: true, Wide);
            foreach (var figure in plot.Figures)
            {
                var side = Wide(figure.Words) / 2;
                Assert.True(figure.Top >= 0 && figure.Top + AnswerType.Caption.LineHeight < AnswerLineReach.Of(plot.Line, figure.X - side, figure.X + side, highest: true), $"{width}x{foot}: {figure}");
            }
        }
    }

    [Fact]
    public void S21192_the_reading_keeps_its_unit_from_a_tag_on_and_an_old_one_is_quiet()
    {
        foreach (var stale in new[] { null, "From 8:12 AM" })
        {
            var sheet = WeatherNowSheet.Of(Sky([11, 12]), stale);
            foreach (var (width, height) in from w in Enumerable.Range(4, 77) from h in new[] { 20, 30, 60, 100, 130, 200 } select (w * 10, h))
            {
                var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? 30 : 0), AnswerWalk.Measure);
                var said = plan.Pieces.First(p => p.Text?.Words.StartsWith('9') == true);
                Assert.True(plan.Form == AnswerForm.Stack || said.Text!.Words.StartsWith("9 °C", StringComparison.Ordinal), $"{width}x{height}: {said.Text}");
                if (stale is not null && said.Text!.Words.Length <= 4 && plan.Form != AnswerForm.Panel)
                {
                    Assert.True(said.Role != ColourRole.TextPrimary || plan.Form is AnswerForm.Strip or AnswerForm.Row or AnswerForm.Block, $"{width}x{height}: {said.Text}");
                    Assert.True(plan.Form is AnswerForm.Strip or AnswerForm.Row or AnswerForm.Block || said.Text.Runs.All(r => r.Role != ColourRole.TextPrimary), $"{width}x{height}: {said.Text}");
                }
            }
        }
    }

    [Fact]
    public void S21194_a_low_graph_has_figures_and_rain_but_no_line_and_midnight_names_the_day()
    {
        var plot = WeatherNowHours.Of(Sky([11]), 800, 23, tall: false, Wide);
        Assert.Empty(plot.Line);
        Assert.Equal(5, Assert.Single(plot.Rain).Height);
        Assert.Contains("Thu", plot.Labels.Select(l => l.Text));
    }

    [Fact]
    public void S21194_hours_that_are_not_todays_any_more_draw_nothing()
    {
        Assert.False(WeatherNowHours.Draws(Sky(hours: false)));
        var old = Sky() with { Now = At(10, days: 5) };
        Assert.False(WeatherNowHours.Draws(old));
        Assert.Empty(WeatherNowHours.Of(old, 300, 100, tall: true, Wide).Line);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21192_a_larger_box_says_what_the_smaller_one_said(Locale locale)
    {
        ForecastDay[] week = [.. Enumerable.Range(0, 7).Select(i => Day(i))];
        string[] lost =
        [
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky([13, 14], locale: locale, days: week), null), "9", "13°", "6°"),
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky(locale: locale, days: week), null), "9", "13°", "6°"),
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky([13, 14], locale: locale, days: week), "From 8:12"), "9", "13°"),
        ];
        Assert.True(lost.Length == 0, $"{lost.Length}: " + string.Join("\n", lost.Take(40)));
    }

    [Fact]
    public void S21192_a_larger_box_keeps_the_sky_how_it_feels_and_the_chance()
    {
        ForecastDay[] week = [.. Enumerable.Range(0, 7).Select(i => Day(i))];
        ForecastDay[] rainy = [Day(0, rain: 2.6, chance: 75), .. week.Skip(1)];
        string[] lost =
        [
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky([13, 14], days: week), null), "vercast", "8°", "Rain"),
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky(days: week), null), "vercast", "8°"),
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky(hour: 22, code: 0, days: week), null), "lear"),
            .. AnswerWalk.Losses(WeatherNowSheet.Of(Sky(hours: false, days: rainy), null), "75%", "vercast"),
        ];
        Assert.True(lost.Length == 0, $"{lost.Length}: " + string.Join("\n", lost.Take(40)));
    }

    /// <summary>The high and the low arrive in a strip beside a line that still says how it feels, never in its place.</summary>
    [Fact]
    public void S21192_a_strips_high_and_low_never_cost_how_it_feels()
    {
        var sheet = WeatherNowSheet.Of(Sky([13, 14], days: [.. Enumerable.Range(0, 7).Select(i => Day(i))]), null);
        var (feels, both) = (false, false);
        for (var width = 160; width <= 800; width += 10)
        {
            var said = AnswerPlan.Lay(sheet, new AnswerBox(width, 30), AnswerWalk.Measure).Pieces.Where(p => p.Text is not null).Select(p => p.Text!.Words).ToList();
            var now = said.Any(t => t.Contains("feels", StringComparison.Ordinal));
            Assert.True(now || !feels, $"{width}: {string.Join(" | ", said)}");
            (feels, both) = (now, both || said.Contains("13° 6°"));
        }

        Assert.True(feels && both);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21192_the_two_sides_of_a_line_are_one_size(Locale locale)
    {
        ForecastDay[] week = [.. Enumerable.Range(0, 7).Select(i => Day(i))];
        CardWalk.Level(WeatherNowSheet.Of(Sky([13, 14], locale: locale, days: week), null));
        CardWalk.Level(WeatherNowSheet.Of(Sky(hour: 22, code: 0, locale: locale, days: week), null));
    }

    [Fact]
    public void S21192_the_form_is_the_same_on_a_mild_morning_and_a_cold_night()
    {
        var mild = Sky([9], hour: 7);
        var cold = Sky([23], hour: 21);
        cold = cold with { Reading = cold.Reading with { Temperature = -12.4, FeelsLike = -17.6 } };
        var differ = AnswerWalk.Differences(WeatherNowSheet.Of(mild, null), WeatherNowSheet.Of(cold, null), s => [.. s.Answer, .. s.AnswerElse, .. s.Line]);
        Assert.True(differ.Count == 0, $"{differ.Count}: " + string.Join("\n", differ.Take(20)));
    }

    [Fact]
    public void S21192_every_box_says_its_reading_and_a_larger_one_no_less()
    {
        var sheet = WeatherNowSheet.Of(Sky([11, 12], days: [.. Enumerable.Range(0, 7).Select(i => Day(i))]), null);
        static double Measure(AnswerText text, TypeStep step) => text.Runs.Sum(r => r.Text.Length * r.On(step).FontSize * 0.55);
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var bar = AnswerPlan.FormOf(width, height) == AnswerForm.Panel ? 30 : 0;
                var plan = AnswerPlan.Lay(sheet, new AnswerBox(width, height, bar), Measure);
                Assert.Contains(plan.Pieces, p => p.Text?.Words.StartsWith('9') == true);
                Assert.All(plan.Pieces, p => Assert.True(p.X >= 0 && p.Right <= width && p.Bottom <= height - bar, $"{width}x{height} {p.Part} {p.Text}"));
            }
        }
    }
}
