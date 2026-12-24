using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.WeatherFacts.Tests;

/// <summary>[S-22361]..[S-22371] What each weather fact says: its record from a reading and its hours.</summary>
public sealed class WeatherFactCardsTests
{
    /// <summary>A Wednesday in December, 10:42 on a clock an hour ahead of UTC.</summary>
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(1), "test", "test");
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.FromHours(1));
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    private static IEnumerable<WeatherFactKind> Kinds => WeatherFactRules.All.Where(k => k is not (WeatherFactKind.Sunrise or WeatherFactKind.Sunset));

    /// <summary>No chance of rain ends in another's figures: the shared walk looks for a row's words in what stands.</summary>
    private static CurrentWeather Reading => new(9.4, 7.6, 84, 14, 3)
    {
        Precipitation = 0,
        Pressure = 1012,
        WindDirection = 240,
        WindGusts = 29,
        CloudCover = 92,
        UvIndex = 1.1,
        Days =
        [
            Day(0, 61, 6.2, 12.8, 2.6, 75, 21, 2), Day(1, 3, 5.4, 11.6, 0.2, 25, 15, 2), Day(2, 1, 3.8, 13.1, 0, 8, 9, 3), Day(3, 0, 3.1, 14.4, 0, 3, 7, 3),
            Day(4, 2, 5, 13.7, 0, 12, 11, 2), Day(5, 80, 7.3, 11.9, 5.8, 85, 27, 1), Day(6, 45, 4.6, 10.2, 0.1, 20, 6, 1),
        ],
    };

    private static ForecastDay Day(int ahead, int code, double low, double high, double rain, double chance, double wind, double uv)
        => new(Wednesday.AddDays(ahead), code, low, high, rain) { PrecipitationChance = chance, WindMax = wind, UvMax = uv, Sunrise = new TimeOnly(8, 11), Sunset = new TimeOnly(16, 38) };

    /// <summary>Value at an hour of the day, straight between the points (hours from today's midnight).</summary>
    private static double Between(double hour, params (double At, double Value)[] points)
    {
        for (var i = 1; i < points.Length; i++)
        {
            if (hour <= points[i].At)
            {
                var ((a, from), (b, to)) = (points[i - 1], points[i]);
                return from + ((to - from) * (Math.Max(hour, a) - a) / (b - a));
            }
        }

        return points[^1].Value;
    }

    /// <summary>The hours from 9 AM on, as the service sends them: in UTC, rain stamped at its end.</summary>
    private static WeatherHours Hours(int count = 50, Func<int, WeatherHour, WeatherHour>? change = null)
    {
        var first = new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);
        return new WeatherHours(
        [
            .. Enumerable.Range(0, count).Select(i =>
            {
                var h = 9 + i;
                var air = Between(h, (9, 9), (15, 12.8), (30, 5.4), (39, 11.6), (54, 3.8), (60, 9));
                var hour = new WeatherHour(first.AddHours(i))
                {
                    Temperature = air,
                    FeelsLike = air - 2,
                    Humidity = Between(h, (9, 85), (14, 76), (29, 94), (38, 78), (60, 94)),
                    Wind = Between(h, (9, 13), (15, 20), (24, 9), (33, 8), (39, 12), (60, 6)),
                    Gusts = Between(h, (9, 27), (15, 41), (33, 17), (39, 20), (60, 12)),
                    WindDirection = h < 12 ? 240 : 270,
                    Pressure = Between(h, (9, 1012.6), (24, 1007.6), (47, 1015), (60, 1018)),
                    Uv = Between(h, (8, 0), (13, 2.1), (17, 0), (31, 0), (37, 2), (41, 0), (60, 0)),
                    Precipitation = h is 12 or 13 ? 1.3 : 0,
                    PrecipitationChance = h is 12 or 13 ? 75 : 15,
                };
                return change is null ? hour : change(h, hour);
            }),
        ],
        [Light(0), Light(1), Light(2)]);

        static DaylightSpan Light(int day) => new(new DateTimeOffset(2026, 12, 23 + day, 8, 11, 0, TimeSpan.FromHours(1)), new DateTimeOffset(2026, 12, 23 + day, 16, 38, 0, TimeSpan.FromHours(1)));
    }

    private static WeatherFactSky Sky(CurrentWeather? reading = null, WeatherHours? hours = null, DateTimeOffset? now = null, Locale locale = Locale.En, TemperatureUnit unit = TemperatureUnit.Celsius)
        => new(reading ?? Reading, hours, unit, now ?? Now, Zone, locale);

    private static FactCard Card(WeatherFactKind fact, WeatherFactSky sky) => Assert.IsType<FactCard>(WeatherFactCards.Of(fact, sky));

    private static FactCard Full(WeatherFactKind fact) => Card(fact, Sky(hours: Hours()));

    private static string Plain(string text) => text.Replace('\u202F', ' ').Replace('\u00A0', ' ').Replace('\u2002', ' ');

    private static string? Longest(FactWords? words) => words is null ? null : Plain(words.Ways[0]);

    private static IReadOnlyList<string> Said(FactCard card) => [.. card.Context.Select(w => Plain(w.Ways[0]))];

    private static IReadOnlyList<string> Rows(FactCard card) => [.. card.Rows.Select(r => Plain($"{r.Row.Name}: {r.Row.Values[0].Text}"))];

    private static string Figure(FactCard card) => Plain(card.Figures[0].Text);

    // ---- each kind on the sample day -----------------------------------------------------------------------------------

    [Fact]
    public void S22362_the_temperature_says_how_it_feels_the_sky_and_where_it_goes()
    {
        var card = Full(WeatherFactKind.Temperature);
        Assert.Equal(("9 °C", "9°", "Feels 8°"), (Figure(card), card.Dot!.Text, Longest(card.Note)));
        Assert.Equal(["overcast", "up to 13° at 3 PM"], Said(card));
        Assert.Equal(["Tonight: Down to 5° at 6 AM", "Tomorrow: Overcast 12° 5°", "Friday: Mainly clear 13° 4°"], Rows(card).Take(3));
        var course = Assert.IsType<FactCourse>(card.Graph);
        Assert.Equal((0d, 20d, 9.4), (course.Low, course.High, course.Values[1]));
        Assert.Equal(["13°", "5°"], course.Peaks.Select(p => p.Label));
        Assert.True(((FactCourse)course.Longer!).Values.Count > course.Values.Count);
    }

    [Fact]
    public void S22362_past_the_high_it_says_the_low_and_the_night_is_no_row_of_the_same()
    {
        var card = Card(WeatherFactKind.Temperature, Sky(Reading with { Temperature = 12 }, Hours(), Now.AddHours(7)));
        Assert.Equal(["overcast", "down to 5° by 6 AM"], Said(card));
        Assert.DoesNotContain(Rows(card), r => r.StartsWith("Tonight", StringComparison.Ordinal));
    }

    [Fact]
    public void S22362_what_it_feels_like_says_the_air_and_the_facts_that_make_it()
    {
        var card = Full(WeatherFactKind.FeelsLike);
        Assert.Equal(("8 °C", "Air 9°"), (Figure(card), Longest(card.Note)));
        Assert.Equal(["up to 11° at 3 PM"], Said(card));
        Assert.Equal(["Tonight: Down to 3° at 6 AM", "Wind: 14 km/h", "Humidity: 84%", "Tomorrow: Up to 10° at 3 PM"], Rows(card));
        Assert.Equal(["Feels 11°", "Air 13°"], ((FactCourse)card.Graph!).Peaks.Select(p => p.Label));
    }

    [Fact]
    public void S22362_the_humidity_says_the_dew_point()
    {
        var card = Full(WeatherFactKind.Humidity);
        Assert.Equal(("84%", "Dew point 7°"), (Figure(card), Longest(card.Note)));
        Assert.Equal(["down to 76% by 2 PM"], Said(card));
        Assert.Equal(["Tonight: Up to 94% at 5 AM", "Tomorrow: 78% to 94%"], Rows(card));
    }

    [Theory]
    [InlineData(20, 50, 9.3)]
    [InlineData(0, 100, 0)]
    [InlineData(-10, 80, -12.8)]
    public void S22362_the_dew_point_is_magnus_formula_in_either_scale(double air, double humidity, double dew)
    {
        var celsius = WeatherFactCards.DewPoint(Sky(Reading with { Temperature = air, Humidity = humidity }));
        Assert.Equal(dew, Assert.NotNull(celsius), 0.15);
        var fahrenheit = WeatherFactCards.DewPoint(Sky(Reading with { Temperature = (air * 9 / 5) + 32, Humidity = humidity }, unit: TemperatureUnit.Fahrenheit));
        Assert.Equal((dew * 9 / 5) + 32, Assert.NotNull(fahrenheit), 0.3);
        Assert.Null(WeatherFactCards.DewPoint(Sky(Reading with { Humidity = 0 })));
    }

    [Fact]
    public void S22363_the_high_and_low_say_now_and_how_tomorrow_differs()
    {
        var card = Full(WeatherFactKind.Today);
        Assert.Equal((FigureKind.Pair, "13° 6°", "Now 9°"), (card.Kind, Figure(card), Longest(card.Note)));
        Assert.Equal(["tomorrow 1° colder, 12° 5°"], Said(card));
        Assert.Equal(["tomorrow 1° colder, 12° 5°", "tomorrow 12° 5°", "Thu 12° 5°"], card.Context[0].Ways);
        Assert.Equal(6, card.Rows.Count);
        Assert.Equal((0d, 1d), (card.Rows.Min(r => r.Range!.From), card.Rows.Max(r => r.Range!.To)));
        Assert.Equal([null, null, null, null, "85%", null], card.Rows.Select(r => r.Range!.Chance));
        Assert.Null(card.Graph);

        var same = Reading with { Days = [Reading.Days[0], Reading.Days[1] with { High = 13.2 }] };
        Assert.Equal(["tomorrow the same, 13° 5°"], Said(Card(WeatherFactKind.Today, Sky(same))));
    }

    [Fact]
    public void S22364_the_wind_says_its_strength_where_from_and_when_it_is_strongest()
    {
        var card = Full(WeatherFactKind.Wind);
        Assert.Equal(("14 km/h", "Light"), (Figure(card), card.Level!.Word));

        // Where it comes from is no part of a small figure: the next larger card has no room to say it.
        Assert.Empty(card.ShortFigures);
        Assert.Equal(["from the southwest", "gusts 29"], Said(card));
        Assert.Equal(["Strongest: 20 km/h at 3 PM", "Turning: West by noon", "Tomorrow: Up to 15 km/h"], Rows(card).Take(3));
        Assert.Equal(["Wind 20", "Gusts 41"], ((FactCourse)card.Graph!).Peaks.Select(p => p.Label));
    }

    [Fact]
    public void S22364_no_wind_comes_from_nowhere_and_a_gale_has_its_colour()
    {
        var calm = Card(WeatherFactKind.Wind, Sky(Reading with { WindKilometresPerHour = 0.3, WindGusts = 0.4 }));
        Assert.Equal(("0 km/h", "Calm"), (Figure(calm), calm.Level!.Word));
        Assert.Empty(calm.Context);
        Assert.Equal(ColourRole.Caution, Card(WeatherFactKind.Wind, Sky(Reading with { WindKilometresPerHour = 71 })).Level!.Colour);
        Assert.Equal(ColourRole.Critical, Card(WeatherFactKind.Gusts, Sky(Reading with { WindGusts = 112 })).Level!.Colour);
    }

    [Fact]
    public void S22365_the_gusts_are_measured_against_the_wind()
    {
        var card = Full(WeatherFactKind.Gusts);
        Assert.Equal(("29 km/h", "up to 41 at 3 PM"), (Figure(card), Longest(card.Note)));
        Assert.Equal(["twice the wind of 14 km/h"], Said(card));
        Assert.Equal(["Calmer: 17 km/h by 9 AM", "Direction: Southwest", "Tomorrow: Up to 29 km/h"], Rows(card));
        Assert.Equal(["three times the wind of 10 km/h"], Said(Card(WeatherFactKind.Gusts, Sky(Reading with { WindKilometresPerHour = 10 }))));
        Assert.Equal(["wind 25 km/h"], Said(Card(WeatherFactKind.Gusts, Sky(Reading with { WindKilometresPerHour = 25 }))));
        Assert.Equal("Wind SW", Longest(Card(WeatherFactKind.Gusts, Sky()).Note));
    }

    [Fact]
    public void S22366_the_pressure_says_which_way_it_goes_and_to_where()
    {
        var card = Full(WeatherFactKind.Pressure);
        Assert.Equal(("1012 hPa", "1012 ↓", "↓", "Low 1008"), (Figure(card), card.ShortFigures[0].Text, card.Dot!.Text, Longest(card.Note)));
        Assert.Equal(["falling until midnight, then rising"], Said(card));
        Assert.Equal(["In 3 hours: −1 hPa", "Tomorrow: Rising to 1015 hPa"], Rows(card));
        Assert.Equal((1000d, 1020d, "Normal 1013"), (((FactCourse)card.Graph!).Low, ((FactCourse)card.Graph!).High, ((FactCourse)card.Graph!).Limit!.Value.Label));

        var steady = Card(WeatherFactKind.Pressure, Sky(hours: Hours(change: (_, h) => h with { Pressure = 1012 })));
        Assert.Equal(("=", "Steady"), (steady.Dot!.Text, Longest(steady.Note)));
        Assert.Equal(["Tomorrow: Steady at 1012 hPa"], Rows(steady));
        Assert.Equal(["normal is 1013"], Said(Card(WeatherFactKind.Pressure, Sky())));

        // The least box: the arrow, or without the hours the glyph; "1012" cut to "101" is another pressure.
        Assert.Equal(["↓"], FactPlans.Texts(FactPlans.Of(card, 20, 20)));
        Assert.Empty(FactPlans.Texts(FactPlans.Of(Card(WeatherFactKind.Pressure, Sky()), 20, 20)));
        Assert.Equal(["1012"], FactPlans.Texts(FactPlans.Of(Card(WeatherFactKind.Pressure, Sky()), 40, 20)));
    }

    [Fact]
    public void S22367_the_rain_says_when_and_how_much_and_when_it_is_dry()
    {
        var card = Full(WeatherFactKind.Precipitation);
        Assert.Equal(("Rain today", "75%", "Light"), (card.Names[0], Figure(card), card.Level!.Word));
        Assert.Equal(["11 AM to 1 PM", "2.6 mm"], Said(card));
        Assert.Equal(["After that: Dry until Monday", "Tomorrow: 0.2 mm, 25% chance", "Friday: 8%"], Rows(card).Take(3));
        var course = Assert.IsType<FactCourse>(card.Graph);
        Assert.Equal((50d, "75%"), (course.Likely, course.Peaks[0].Label));

        // The hour stamped noon is the one from eleven: a bar after now.
        Assert.Equal((15d, 75d, 75d, 15d), (course.Values[1], course.Values[2], course.Values[3], course.Values[4]));
    }

    [Fact]
    public void S22367_while_it_rains_the_figure_is_the_last_hour_and_the_context_its_end()
    {
        var wet = Hours(change: (h, hour) => h == 11 ? hour with { Precipitation = 1.3, PrecipitationChance = 90 } : hour);
        var card = Card(WeatherFactKind.Precipitation, Sky(Reading with { Precipitation = 1.3, Code = 61 }, wet));
        Assert.Equal(("Rain, last hour", "1.3 mm", "Light"), (card.Names[0], Figure(card), card.Level!.Word));
        Assert.Equal(["dry from 1 PM", "2.6 mm today"], Said(card));

        var snow = Card(WeatherFactKind.Precipitation, Sky(Reading with { Precipitation = 9, Code = 75 }, wet));
        Assert.Equal(("Snow, last hour", "Heavy"), (snow.Names[0], snow.Level!.Word));
    }

    [Fact]
    public void S22367_a_dry_day_says_until_when_and_never_beside_a_likely_chance()
    {
        var days = Reading.Days.ToList();
        days[0] = days[0] with { Precipitation = 0, PrecipitationChance = 15 };
        var dry = Hours(change: (_, h) => h with { Precipitation = 0, PrecipitationChance = 15 });
        var card = Card(WeatherFactKind.Precipitation, Sky(Reading with { Days = days }, dry));
        Assert.Equal("15%", Figure(card));
        Assert.Null(card.Level);
        Assert.Equal(["dry until Monday"], Said(card));

        // Without hours a likely day says no hour and no "dry".
        Assert.Equal(["2.6 mm"], Said(Card(WeatherFactKind.Precipitation, Sky())));
    }

    [Fact]
    public void S22367_hours_that_end_in_the_rain_do_not_say_when_it_is_dry()
    {
        var card = Card(WeatherFactKind.Precipitation, Sky(hours: Hours(count: 5)));
        Assert.Equal("from 11 AM", Said(card)[0]);
        Assert.DoesNotContain(Rows(card), r => r.StartsWith("After that", StringComparison.Ordinal));
    }

    [Fact]
    public void S22368_the_uv_index_is_a_word_with_its_number_and_its_step()
    {
        var card = Full(WeatherFactKind.Uv);
        Assert.Equal((FigureKind.Text, "Low 1"), (card.Kind, Figure(card)));
        Assert.Null(card.Level!.Word);
        Assert.Equal(0, Assert.IsType<FactSteps>(card.SmallPicture).Now);
        Assert.Equal(["no protection needed", "up to 2 at 1 PM"], Said(card));
        Assert.Equal(["Highest today: 2 at 1 PM", "Tomorrow: Low, up to 2", "Friday: Moderate, up to 3"], Rows(card).Take(3));
        Assert.Equal(["no protection needed", "up to 2 today"], Said(Card(WeatherFactKind.Uv, Sky())));
    }

    [Theory]
    [InlineData(2.4, "no protection needed")]
    [InlineData(2.5, "sun cream until 6 PM")]
    [InlineData(7.4, "sun cream until 6 PM")]
    [InlineData(7.5, "stay in the shade until 4 PM")]
    public void S22369_the_care_goes_by_the_index_as_it_is_written(double index, string care)
    {
        var hours = Hours(change: (h, hour) => hour with { Uv = index < 2.5 ? 0 : h < 16 ? index : h < 18 ? Math.Min(index, 5) : 1 });
        Assert.Equal(care, Said(Card(WeatherFactKind.Uv, Sky(Reading with { UvIndex = index }, hours)))[0]);
    }

    [Fact]
    public void S22369_in_the_dark_there_is_no_sun_and_a_strong_noon_is_named_early()
    {
        Assert.Equal("no sun until 8:11 AM", Said(Card(WeatherFactKind.Uv, Sky(Reading with { UvIndex = 0 }, Hours(), Now.AddHours(10))))[0]);
        Assert.Equal("sun cream from noon", Said(Card(WeatherFactKind.Uv, Sky(hours: Hours(change: (h, hour) => hour with { Uv = h is >= 12 and < 16 ? 6 : 0 }))))[0]);
    }

    [Fact]
    public void S22370_the_clouds_hold_until_the_first_day_with_others()
    {
        var card = Full(WeatherFactKind.CloudCover);
        Assert.Equal("92%", Figure(card));
        Assert.Equal(["overcast until Friday, then mainly clear"], Said(card));
        Assert.Null(card.Note);
        Assert.Null(card.Graph);
        Assert.Equal(6, card.Rows.Count(r => r.Lead is FactGlyphLead));

        IReadOnlyList<ForecastDay> Alike(int count) => [.. Enumerable.Range(0, count).Select(i => Day(i, 3, 1, 2, 0, 0, 0, 0))];
        Assert.Equal(["overcast all week"], Said(Card(WeatherFactKind.CloudCover, Sky(Reading with { Days = Alike(7) }))));
        Assert.Equal(["overcast"], Said(Card(WeatherFactKind.CloudCover, Sky(Reading with { Days = Alike(3) }))));
    }

    // ---- any kind ---------------------------------------------------------------------------------------------------------

    public static TheoryData<int> Facts => [.. Kinds.Select(k => (int)k)];

    [Theory]
    [MemberData(nameof(Facts))]
    public void S22361_every_record_stands_in_every_box(int kind)
    {
        var fact = (WeatherFactKind)kind;
        var storm = Reading with { Temperature = -12.4, FeelsLike = -24.2, WindKilometresPerHour = 71, WindGusts = 112, Code = 67, Precipitation = 12.4, Humidity = 100, UvIndex = 11.4, CloudCover = 100, Pressure = 958 };
        FactPlans.Hold(Full(fact));
        FactPlans.Hold(Card(fact, Sky()));
        FactPlans.Hold(Card(fact, Sky(storm, Hours())));
        FactPlans.Hold(Card(fact, Sky(hours: Hours()) with { Stale = new TimeOnly(8, 12) }));
        FactPlans.Hold(FactCard.Unread(FactClass.Live, WeatherFactCards.Names(fact, Locale.En), WeatherFactCards.Tags(fact, Locale.En), "No connection"));
    }

    [Theory]
    [MemberData(nameof(Facts))]
    public void S22361_a_figure_not_sent_is_no_card_and_one_hour_names_no_hour(int kind)
    {
        var fact = (WeatherFactKind)kind;
        Assert.Null(WeatherFactCards.Of(fact, Sky(new CurrentWeather(null, null, null, null, null))));

        // One hour held: no turn is known, no graph is drawn.
        var one = Card(fact, Sky(hours: Hours(count: 3)));
        Assert.DoesNotContain(Said(one), w => w.Contains("up to", StringComparison.Ordinal) && !w.Contains("today", StringComparison.Ordinal));
        Assert.DoesNotContain(Rows(one), r => r.StartsWith("Tonight", StringComparison.Ordinal));
    }

    [Fact]
    public void S22361_a_missing_hour_is_a_gap_and_midnight_a_word()
    {
        var gap = Hours(change: (h, hour) => h == 13 ? hour with { Temperature = null } : hour);
        var card = Card(WeatherFactKind.Temperature, Sky(hours: gap));
        Assert.Equal("up to 13° at 3 PM", Said(card)[1]);
        Assert.True(double.IsNaN(((FactCourse)card.Graph!).Values[4]));
        Assert.Equal("midnight", Sky().Hour(new DateTimeOffset(2026, 12, 23, 23, 0, 0, TimeSpan.Zero)));
        Assert.Equal("Friday", Sky().Hour(new DateTimeOffset(2026, 12, 25, 14, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void S22361_a_week_has_no_hole_where_the_sentence_says_a_day_s_words()
    {
        foreach (var fact in new[] { WeatherFactKind.Temperature, WeatherFactKind.Wind, WeatherFactKind.Precipitation, WeatherFactKind.Uv, WeatherFactKind.CloudCover })
        {
            var days = Full(fact).Rows.Where(r => r.Row.Name is "Tomorrow" or "Friday" or "Saturday" or "Sunday" or "Monday" or "Tuesday").ToList();
            Assert.Equal(6, days.Count);
            Assert.All(days, r => Assert.True(r.Keeps, $"{fact}: {r.Row.Name}"));
        }
    }

    [Fact]
    public void S22361_a_card_keeps_its_graph_s_place_until_the_hours_are_here()
    {
        foreach (var fact in Kinds)
        {
            var (before, after) = (Card(fact, Sky()), Full(fact));
            Assert.Equal(after.Graph is null ? FactAwaits.None : FactAwaits.Graph, before.Awaits);
            Assert.Equal(FactAwaits.None, after.Awaits);
            Assert.Equal(FactAwaits.None, Card(fact, Sky() with { Day = WeatherFactRules.TakesDay(fact) ? 2 : 0, Hours = Hours() }).Awaits);
        }

        Assert.Equal(FactAwaits.None, Card(WeatherFactKind.Uv, Sky() with { Day = 2 }).Awaits);
    }

    [Fact]
    public void S22361_an_answer_kept_over_midnight_starts_with_today()
    {
        var card = Card(WeatherFactKind.Today, Sky(now: Now.AddDays(1)) with { ReadAt = Now });
        Assert.Equal("12° 5°", Figure(card));
        Assert.Equal("Tomorrow", card.Rows[0].Row.Name);
    }

    [Fact]
    public void S22361_fahrenheit_reads_the_hours_in_its_own_degrees()
    {
        var card = Card(WeatherFactKind.Temperature, Sky(Reading with { Temperature = 48.9, FeelsLike = 45.7 }, Hours(), unit: TemperatureUnit.Fahrenheit));
        Assert.Equal(("49 °F", "Feels 46°"), (Figure(card), Longest(card.Note)));
        Assert.Equal("up to 55° at 3 PM", Said(card)[1]);
        Assert.Equal((30d, 70d), (((FactCourse)card.Graph!).Low, ((FactCourse)card.Graph!).High));
    }

    [Fact]
    public void S22361_german_writes_its_own_numbers_and_clock()
    {
        var card = Card(WeatherFactKind.Precipitation, Sky(Reading with { Precipitation = 1.3 }, locale: Locale.De));
        Assert.Equal(WeatherReport.Precipitation(Locale.De, 1.3), card.Figures[0].Text);
        var warm = Card(WeatherFactKind.Temperature, Sky(hours: Hours(), locale: Locale.De));
        Assert.Contains(warm.Context[1].Ways, w => w.Contains(LocaleFormat.HourSaid(Locale.De, 15), StringComparison.Ordinal));
    }

    [Fact]
    public void S15560_a_day_ahead_is_in_the_name_and_holds_no_fact_of_the_present()
    {
        foreach (var fact in Kinds.Where(WeatherFactRules.TakesDay))
        {
            var card = Card(fact, Sky(hours: Hours()) with { Day = 2 });
            Assert.EndsWith(", Friday", card.Names[0], StringComparison.Ordinal);
            Assert.Null(card.Note);
            Assert.Null(card.Graph);
            Assert.All(card.Rows.Take(1), r => Assert.Equal("Saturday", r.Row.Name));
            FactPlans.Hold(card);
            Assert.Null(WeatherFactCards.Of(fact, Sky() with { Day = 9 }));
        }

        Assert.Equal("13° 4°", Figure(Card(WeatherFactKind.Today, Sky() with { Day = 2 })));
        Assert.Equal("9 km/h", Figure(Card(WeatherFactKind.Wind, Sky() with { Day = 2 })));
        Assert.Equal("8%", Figure(Card(WeatherFactKind.Precipitation, Sky() with { Day = 2 })));
        Assert.Equal("Moderate 3", Figure(Card(WeatherFactKind.Uv, Sky() with { Day = 2 })));
    }

    // ---- the sun's times -----------------------------------------------------------------------------------------------

    [Fact]
    public void S22372_the_sun_s_times_are_the_service_s_on_the_days_it_sent_and_the_sky_s_after_them()
    {
        var sky = Sky() with { Spot = (47.37, 8.54) };
        var days = WeatherSun.Days(sky, 47.37, 8.54);
        Assert.Same(Zone, days.Zone);
        Assert.Equal((new TimeOnly(8, 11), new TimeOnly(16, 38)), (days.Clock(days.On(Wednesday).Sun.Sunrise!.Value), days.Clock(days.On(Wednesday).Sun.Sunset!.Value)));
        Assert.NotEqual(new TimeOnly(8, 11), days.Clock(days.On(Wednesday.AddMonths(3)).Sun.Sunrise!.Value));

        // Today's sunrise is over at 10:42, its sunset is not.
        Assert.Equal((Wednesday.AddDays(1), Wednesday), (days.Date(days.Next(SunMoment.Sunrise)!.Value.At), days.Date(days.Next(SunMoment.Sunset)!.Value.At)));
        foreach (var fact in new[] { WeatherFactKind.Sunrise, WeatherFactKind.Sunset })
        {
            var card = Card(fact, sky);
            Assert.NotNull(card.Note);
            Assert.IsType<FactTrack>(card.Picture);
            FactPlans.Hold(card);
        }
    }

    [Fact]
    public void S22372_the_place_s_clock_is_read_off_its_sun()
    {
        TimeSpan Offset(double latitude, double longitude, TimeOnly rise, TimeOnly set, int ahead = 0) => WeatherSun.Clock(
            Sky(Reading with { Days = [new ForecastDay(Wednesday.AddDays(ahead), 0, 1, 2, 0) { Sunrise = rise, Sunset = set }] }), latitude, longitude).BaseUtcOffset;

        // It is 9:42 AM in UTC on the Wednesday.
        Assert.Equal(TimeSpan.FromHours(9), Offset(35.68, 139.69, new TimeOnly(6, 47), new TimeOnly(16, 32)));
        Assert.Equal(TimeSpan.FromHours(5.5), Offset(28.61, 77.21, new TimeOnly(7, 10), new TimeOnly(17, 29)));
        Assert.Equal(TimeSpan.FromHours(-5), Offset(40.71, -74.01, new TimeOnly(7, 17), new TimeOnly(16, 32)));

        // The two sides of the date line at the same sun.
        Assert.Equal(TimeSpan.FromHours(-11), Offset(-14.28, -170.70, new TimeOnly(5, 50), new TimeOnly(18, 51), ahead: -1));
        Assert.Equal(TimeSpan.FromHours(13), Offset(-13.83, -171.77, new TimeOnly(5, 55), new TimeOnly(18, 54)));

        // Without a rise and a set nothing tells it: the reader's own.
        Assert.Same(Zone, WeatherSun.Clock(Sky(Reading with { Days = [] }), 78.22, 15.65));
    }

    [Fact]
    public void S22372_a_day_ahead_is_that_day_s_time_and_those_after_it()
    {
        var later = Reading with { Days = [.. Reading.Days.Select((d, i) => d with { Sunset = new TimeOnly(16, 38 + i) })] };
        var card = Card(WeatherFactKind.Sunset, Sky(later) with { Day = 2, Spot = (47.37, 8.54) });
        Assert.Equal(("Sunset, Friday", "4:40 PM"), (card.Names[0], Figure(card)));
        Assert.Null(card.Note);
        Assert.Equal("Saturday: 4:41 PM", Rows(card)[0]);

        // The same minute two days running is a row of its own all the same.
        Assert.All(card.Rows, r => Assert.True(r.Keeps));
        FactPlans.Hold(card);
    }

    [Fact]
    public void S22372_a_polar_night_says_why_there_is_no_sunrise()
    {
        var dark = Reading with { Days = [.. Reading.Days.Select(d => d with { Sunrise = null, Sunset = null })] };
        var card = Card(WeatherFactKind.Sunrise, Sky(dark) with { Spot = (78.22, 15.65) });
        Assert.Equal(FactCard.None, card.Figures[0].Text);
        Assert.NotEmpty(card.Off!);
    }

    // ---- the room the words keep ---------------------------------------------------------------------------------------

    /// <summary>A level's word, a day and a full hour, then any number: every live value as one mark, so what is left is the card's form.</summary>
    private static readonly Regex Dated = new(
        @"\b(" + string.Join('|', Enumerable.Range(0, 200).Select(v => FactLevels.Wind(Locale.En, v).Word!).Concat(FactLevels.UvWords(Locale.En)).Distinct().OrderByDescending(w => w.Length).Select(Regex.Escape))
            + @"|\d+ [AP]M|noon|midnight|tomorrow|(Mon|Tues|Wednes|Thurs|Fri|Satur|Sun)day|Mon|Tue|Wed|Thu|Fri|Sat|Sun)\b",
        RegexOptions.IgnoreCase);

    private static readonly Regex Numbered = new(@"-?\d+(\.\d+)?");

    private static string Marked(string text) => Numbered.Replace(Dated.Replace(Plain(text), "@"), "#");

    private static WeatherHours Each(Func<WeatherHour, WeatherHour> change)
    {
        var hours = Hours();
        return hours with { Hours = [.. hours.Hours.Select(change)] };
    }

    [Fact]
    public void S22373_a_temperature_s_form_does_not_follow_its_figure()
    {
        const double By = -20;
        var cold = Sky(
            Reading with { Temperature = Reading.Temperature + By, FeelsLike = Reading.FeelsLike + By, Days = [.. Reading.Days.Select(d => d with { Low = d.Low + By, High = d.High + By })] },
            Each(h => h with { Temperature = h.Temperature + By, FeelsLike = h.FeelsLike + By }));
        foreach (var fact in new[] { WeatherFactKind.Temperature, WeatherFactKind.Today, WeatherFactKind.FeelsLike })
        {
            // The days of a week stand by the values they have [S-21966]: whether they have room is not compared.
            FactPlans.Same(Weekless(Card(fact, Sky(hours: Hours()))), Weekless(Card(fact, cold)), Marked);
        }

        static FactCard Weekless(FactCard card) => card with { Rows = [.. card.Rows.Where(r => r.Range is null)] };
    }

    [Fact]
    public void S22373_a_wind_s_form_follows_neither_its_figure_nor_where_it_comes_from()
    {
        var gale = Sky(
            Reading with { WindKilometresPerHour = 112, WindGusts = 232, WindDirection = 240, Days = [.. Reading.Days.Select(d => d with { WindMax = d.WindMax * 8 })] },
            Each(h => h with { Wind = h.Wind * 8, Gusts = h.Gusts * 8 }));
        FactPlans.Same(Full(WeatherFactKind.Wind), Card(WeatherFactKind.Wind, gale), Marked);
        FactPlans.Same(Full(WeatherFactKind.Gusts), Card(WeatherFactKind.Gusts, gale), Marked);

        // North is the shortest of the eight, northwest and its like the longest.
        string Pointless(string text) => Regex.Replace(Marked(text), @"\b(northeast|northwest|southeast|southwest|north|south|east|west|N|NW)\b", "%", RegexOptions.IgnoreCase);
        FactPlans.Same(Card(WeatherFactKind.Wind, Sky(Reading with { WindDirection = 0 })), Card(WeatherFactKind.Wind, Sky(Reading with { WindDirection = 315 })), Pointless);
    }

    [Fact]
    public void S22373_a_share_s_and_a_pressure_s_form_do_not_follow_their_figures()
    {
        var dry = Sky(Reading with { Humidity = 9, CloudCover = 5, Pressure = 962 }, Each(h => h with { Humidity = h.Humidity - 75, Pressure = h.Pressure - 50 }));
        FactPlans.Same(Full(WeatherFactKind.Humidity), Card(WeatherFactKind.Humidity, dry), Marked);
        FactPlans.Same(Full(WeatherFactKind.CloudCover), Card(WeatherFactKind.CloudCover, dry), Marked);
        FactPlans.Same(Full(WeatherFactKind.Pressure), Card(WeatherFactKind.Pressure, dry), Marked);
    }

    [Fact]
    public void S22373_a_uv_index_s_form_does_not_follow_its_word()
        => FactPlans.Same(Card(WeatherFactKind.Uv, Sky(Reading with { UvIndex = 3.2 })), Card(WeatherFactKind.Uv, Sky(Reading with { UvIndex = 6.5 })), Marked);

    [Fact]
    public void S22373_a_dated_phrase_s_form_does_not_follow_the_day_or_the_hour()
    {
        // The same dry sky, the first other day a Friday or a Sunday; the same rain, two hours or ten from now.
        CurrentWeather Until(int wet) => Reading with { Code = 1, Days = [.. Reading.Days.Select((d, i) => d with { Code = i == wet ? 61 : 1, Precipitation = i == wet ? 4.2 : 0, PrecipitationChance = i == wet ? 80 : 5 })] };
        foreach (var fact in new[] { WeatherFactKind.CloudCover, WeatherFactKind.Precipitation })
        {
            FactPlans.Same(Card(fact, Sky(Until(2))), Card(fact, Sky(Until(4))), Marked);
        }

        WeatherHours Rain(int from) => Hours(change: (h, hour) => hour with { Precipitation = h == from || h == from + 1 ? 1.3 : 0, PrecipitationChance = h == from || h == from + 1 ? 75 : 15 });
        FactPlans.Same(Card(WeatherFactKind.Precipitation, Sky(hours: Rain(13))), Card(WeatherFactKind.Precipitation, Sky(hours: Rain(21))), Marked);
    }

    [Fact]
    public void S22373_a_week_s_days_stand_together_or_not_at_all()
    {
        foreach (var fact in new[] { WeatherFactKind.CloudCover, WeatherFactKind.Precipitation })
        {
            var rows = Full(fact).Rows.Where(r => r.HeldNames.Count > 0).ToList();
            Assert.Single(rows.Select(r => r.Held).Distinct());
            Assert.All(rows, r => Assert.True(HeroFit.Ems(r.Held!) >= HeroFit.Ems(r.Row.Values[^1].Text) - 1e-9, $"{fact}: {r.Row.Values[^1].Text} is wider than {r.Held}"));
        }
    }

    [Fact]
    public void S22373_a_day_ahead_s_time_has_the_room_of_the_clock_s_widest()
    {
        CurrentWeather Sets(TimeOnly at) => Reading with { Days = [.. Reading.Days.Select(d => d with { Sunset = at })] };
        string Timed(string text) => Regex.Replace(Plain(text), @"\d+:\d\d [AP]M|\d+:\d\d", "@");
        FactPlans.Same(Card(WeatherFactKind.Sunset, Sky(Sets(new TimeOnly(16, 38))) with { Day = 2 }), Card(WeatherFactKind.Sunset, Sky(Sets(new TimeOnly(22, 48))) with { Day = 2 }), Timed);
    }

    [Fact]
    public void S22373_a_name_with_a_day_in_it_has_the_room_of_the_widest_day()
    {
        // The day after tomorrow of a Wednesday is a Friday, of a Monday a Wednesday.
        WeatherFactSky From(int later) => Sky(Reading with { Days = [.. Reading.Days.Select(d => d with { Day = d.Day.AddDays(later) })] }, now: Now.AddDays(later)) with { Day = 2 };
        foreach (var fact in new[] { WeatherFactKind.Today, WeatherFactKind.Wind, WeatherFactKind.Precipitation, WeatherFactKind.Uv })
        {
            var (friday, wednesday) = (Card(fact, From(0)), Card(fact, From(5)));
            Assert.Equal(friday.Names.Count, friday.HeldNames.Count);
            Assert.EndsWith(", Wednesday", friday.HeldNames[0], StringComparison.Ordinal);
            Assert.Equal([HeldTime.Weekday(Locale.En), HeldTime.Weekday(Locale.En, NameWidth.Short)], friday.Rows[0].HeldNames);
            FactPlans.Same(friday, wednesday, Marked);
        }
    }
}
