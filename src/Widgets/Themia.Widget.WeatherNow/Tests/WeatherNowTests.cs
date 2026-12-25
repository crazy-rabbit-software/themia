using Themia.App.Shell;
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
            Code = rains.Contains(h) ? 61 : h % 24 > 12 ? 0 : 3,
            Temperature = cold + (h % 24 / 4.0),
            FeelsLike = cold,
            Precipitation = rains.Contains(h - 1) ? 1.3 : 0,
            PrecipitationChance = rains.Contains(h - 1) ? 75 : 5,
            Gusts = h == 17 ? gusts : 10,
        })];
        var reading = new CurrentWeather(9.4, 7.6, 80, 14, code) { WindDirection = 225, Days = days ?? [Day(0), Day(1, 12, 5)] };
        return new NowSky(reading, hours ? new WeatherHours(held, [new(At(8, 11), At(16, 38)), new(At(8, 11, 1), At(16, 39, 1))]) : null, TemperatureUnit.Celsius, At(hour, 40), TimeZoneInfo.Utc, locale);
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
        var facts = WeatherNowFacts.Of(Sky(), MeterWalk.Ruler);
        Assert.Equal(("Overcast", "9", " °C", "13° 6°"), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Detail!.Value));
        Assert.Null(facts.Stale);

        // An answer kept over midnight names no wrong day.
        Assert.Null(WeatherNowFacts.Of(Sky(days: [Day(-1)]), MeterWalk.Ruler).Detail);
        Assert.Equal("From 9:20 AM", WeatherNowFacts.Of(Sky(), MeterWalk.Ruler, new TimeOnly(9, 20)).Stale!.Replace('\u202f', ' '));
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
        MeterWalk.OneForm(_ => "#", WeatherNowFacts.Of(Sky(), MeterWalk.Ruler), WeatherNowFacts.Of(Sky(wet: [11, 12], cold: -20, days: [Day(0, -2, -14)]), MeterWalk.Ruler));

        // Without the hours a card with no title bar says the temperature: a form of its own, again whatever the weather.
        MeterWalk.OneForm(_ => "#", WeatherNowFacts.Of(Sky(hours: false), MeterWalk.Ruler), WeatherNowFacts.Of(Sky(hours: false, cold: -20, days: [Day(0, -2, -14)]), MeterWalk.Ruler));
    }

    private static MeterFramed Card(NowSky sky) => Assert.IsType<MeterFramed>(WeatherNowRound.Of(sky, MeterWalk.Ruler));

    private static string[] Words(IEnumerable<MeterMark> marks) => [.. marks.OfType<MeterName>().Select(m => m.Text.Replace('\u202f', ' '))];

    [Fact]
    public void S21195_over_the_graph_what_it_feels_like_the_rain_the_wind_and_the_humidity()
    {
        var round = Card(Sky()).Lay(500, 70).Round;
        Assert.Equal(["Feels like", "8°", "5%", "14 km/h", "80%"], Words(round));
        Assert.Equal(3, round.OfType<MeterIcon>().Count());

        // What the answer does not hold is not there, never a "--"; what has no room goes from the end.
        var bare = Sky(days: []);
        Assert.Equal(["Feels like", "14 km/h"], WeatherNowRound.Said(bare with { Reading = bare.Reading with { Humidity = null } }).Select(s => s.Glyph is null ? s.Name : s.Value));
        Assert.Equal(["Feels like", "8°", "5%"], Words(Card(Sky()).Lay(176, 70).Round));
    }

    [Fact]
    public void S21195_under_the_graph_hours_with_their_sky_and_temperature_each_at_its_bar()
    {
        var (graph, round) = Card(Sky(wet: [16])).Lay(276, 136);
        Assert.Equal(["9°", "10 AM", "9°", "4 PM", "11°", "10 PM", "6°", "4 AM"], Words(round.Where(m => m.Box.Y >= graph.Y + graph.Height)));
        var icons = round.OfType<MeterIcon>().Where(m => m.Box.Y >= graph.Y + graph.Height).ToList();
        Assert.Equal([Glyphs.Cloudy, Glyphs.Rain, Glyphs.Moon, Glyphs.Cloudy], icons.Select(m => m.Key));
        Assert.Equal([0, 6, 12, 18], icons.Select(m => Enumerable.Range(0, 24).Single(i => MeterPictures.From(i, 24, 276) == m.Box.X)));

        // An answer from before the skies were asked for says its temperatures alone.
        var old = Sky();
        old = old with { Reading = old.Reading with { Code = null }, Hours = old.Hours! with { Hours = [.. old.Hours.Hours.Select(h => h with { Code = null })] } };
        Assert.DoesNotContain(Card(old).Lay(276, 100).Round, m => m is MeterIcon && m.Box.Y > 40);
    }

    [Fact]
    public void S21195_nothing_stands_on_the_graph_and_a_low_card_is_the_graph_alone()
    {
        foreach (var sky in new[] { Sky(), Sky(cold: -30, days: [Day(0, -2, -14, chance: 100)]), Sky(hours: false), Sky(locale: Locale.De) })
        {
            foreach (var width in new[] { 14.0, 54, 90, 126, 176, 276, 436, 900 })
            {
                foreach (var height in new[] { 8.0, 40, 63, 64, 79, 80, 96, 136, 176, 500 })
                {
                    var (graph, round) = Card(sky).Lay(width, height);
                    var at = $"{width}x{height}";
                    Assert.True(graph.Height >= Math.Min(height, 36) && graph.Width == width, at);
                    Assert.All(round, m => Assert.True(m.Box.X >= 0 && m.Box.X + m.Box.Width <= width && m.Box.Y >= 0 && m.Box.Y + m.Box.Height <= height, $"{at}: {m}"));
                    Assert.All(round, m => Assert.True(m.Box.Y + m.Box.Height <= graph.Y || m.Box.Y >= graph.Y + graph.Height, $"{at}: {m} on the graph"));
                    for (var i = 0; i < round.Count; i++)
                    {
                        Assert.All(round.Skip(i + 1), other => Assert.False(
                            round[i].Box.X < other.Box.X + other.Box.Width && other.Box.X < round[i].Box.X + round[i].Box.Width && round[i].Box.Y < other.Box.Y + other.Box.Height && other.Box.Y < round[i].Box.Y + round[i].Box.Height,
                            $"{at}: {round[i]} over {other}"));
                    }
                }
            }
        }

        Assert.Empty(Card(Sky()).Lay(276, 40).Round);
    }

    [Fact]
    public void S21195_the_graph_in_a_frame_is_drawn_as_any_other_in_the_look_chosen()
    {
        var facts = WeatherNowFacts.Of(Sky(), MeterWalk.Ruler);
        var room = MeterWalk.Room(300, 200, facts: facts);
        var bars = Assert.Single(MeterLayout.Fit(facts, room, MeterWalk.Ruler).Parts.OfType<MeterDrawn>());
        var line = Assert.Single(MeterLayout.Fit(facts, room with { Chart = ChartType.Line }, MeterWalk.Ruler).Parts.OfType<MeterTraced>());
        Assert.Equal(bars.Box, line.Box);
        Assert.Equal(WeatherNowFacts.Span, bars.Pieces.Count);
        Assert.True(bars.Box.Y > 12 && bars.Box.Height < 100);
    }
}
