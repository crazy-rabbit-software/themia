using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.WeatherNow.Tests;

/// <summary>[S-21190]..[S-21192] The weather now: its title bar and its hours.</summary>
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
    public void S21191_the_bar_says_the_sky_the_day_and_the_temperature()
    {
        var facts = WeatherNowFacts.Of(Sky());
        Assert.Equal(("Overcast", "9", " °C", "13° 6°"), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Detail!.Value));
        Assert.Null(facts.Stale);

        // An answer kept over midnight names no wrong day.
        Assert.Null(WeatherNowFacts.Of(Sky(days: [Day(-1)])).Detail);
        Assert.Equal("From 9:20 AM", WeatherNowFacts.Of(Sky(), new TimeOnly(9, 20)).Stale!.Replace('\u202f', ' '));
    }

    [Fact]
    public void S21192_a_bar_an_hour_from_the_one_under_way_the_wet_ones_in_the_accent()
    {
        // What fell in an hour is stamped at its end: rain from 12 to 14 are the bars of 12 and 13.
        var bars = WeatherNowFacts.Bars(Sky(wet: [12, 13]));
        Assert.Equal(WeatherNowFacts.Span, bars.Bars.Count);
        Assert.Equal([2, 3], Enumerable.Range(0, bars.Bars.Count).Where(i => bars.Bars[i].Role == ColourRole.Accent));
        Assert.All(bars.Bars, b => Assert.InRange(b.Value, bars.Low, bars.High));

        // The first is the reading the title bar says, the others the forecast's.
        Assert.Equal((9.4, 5 + (11 / 4.0)), (bars.Bars[0].Value, bars.Bars[1].Value));
    }

    [Fact]
    public void S21192_hours_that_are_missing_or_over_draw_nothing()
    {
        Assert.Same(MeterColumns.Awaited, WeatherNowFacts.Bars(Sky(hours: false)));
        var old = Sky();
        Assert.Same(MeterColumns.Awaited, WeatherNowFacts.Bars(old with { Now = old.Now.AddDays(3) }));
        Assert.Same(MeterColumns.Awaited, WeatherNowFacts.Bars(old with { Now = old.Now.AddDays(-1) }));
    }

    [Fact]
    public void S21191_every_box_keeps_its_parts_apart_and_one_form_whatever_the_weather()
    {
        MeterWalk.OneForm(_ => "#", WeatherNowFacts.Of(Sky()), WeatherNowFacts.Of(Sky(wet: [11, 12], cold: -20, days: [Day(0, -2, -14)])));

        // Without the hours a card with no title bar says the temperature: a form of its own, again whatever the weather.
        MeterWalk.OneForm(_ => "#", WeatherNowFacts.Of(Sky(hours: false)), WeatherNowFacts.Of(Sky(hours: false, cold: -20, days: [Day(0, -2, -14)])));
    }
}
