using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Themia.Widget.WeatherFacts;
using Xunit;

namespace Themia.Widget.AirFacts.Tests;

/// <summary>
/// [S-22407] The UV index is the weather family's fact on another shelf: the two cards are the same card twice. Its words are held here against the
/// weather's own (<see cref="WeatherFactCards"/>), so a change of the one alone is red.
/// </summary>
public sealed class AirUvTests
{
    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    // 10:42.
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static CurrentWeather Reading(double? index) => new(9.4, 7.6, 84, 14, 3)
    {
        UvIndex = index,
        Days = [.. new[] { 2.0, 2, 3, 8, 11, 1, 6 }.Select((uv, i) => new ForecastDay(Wednesday.AddDays(i), 3, 5, 12, 0) { UvMax = uv })],
    };

    /// <summary>The hours from 9 AM on, each <paramref name="index"/> of its hour of the day; sun from 8:11 to 16:38.</summary>
    private static WeatherHours Hours(Func<int, double> index, int count = 72) => new(
        [.. Enumerable.Range(9, count).Select(h => new WeatherHour(new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero).AddHours(h)) { Uv = index(h % 24) })],
        [.. Enumerable.Range(0, 3).Select(d => new DaylightSpan(new DateTimeOffset(2026, 12, 23 + d, 8, 11, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 23 + d, 16, 38, 0, TimeSpan.Zero)))]);

    private static readonly Dictionary<string, (CurrentWeather Reading, WeatherHours? Hours, DateTimeOffset Now, TimeOnly? Stale)> States = new()
    {
        ["sample"] = (Reading(1.1), Hours(h => h is > 8 and < 17 ? 2.1 - (Math.Abs(13 - h) * 0.5) : 0), Now, null),
        ["nohours"] = (Reading(1.1), null, Now, null),
        ["dayalone"] = (Reading(null), null, Now, null),
        ["cream"] = (Reading(1.1), Hours(h => h is >= 12 and < 16 ? 6 : 0), Now, null),
        ["high"] = (Reading(6.6), Hours(h => h < 16 ? 7 : 1), Now, null),
        ["extreme"] = (Reading(11.4), Hours(h => h < 15 ? 12 : h < 17 ? 5 : 0), Now, null),
        ["noend"] = (Reading(8.2), Hours(_ => 9, 6), Now, null),
        ["night"] = (Reading(0), Hours(_ => 0), Now.AddHours(10), null),
        ["stale"] = (Reading(1.1), Hours(h => h == 13 ? 2.1 : 0), Now, new TimeOnly(9, 30)),
        ["tomorrow"] = (Reading(1.1), Hours(h => h == 13 ? 2.1 : 0), Now.AddDays(1), new TimeOnly(10, 38)),
    };

    public static TheoryData<string> All() => [.. States.Keys];

    private static AirUvRecord Uv(string state)
    {
        var (reading, hours, now, stale) = States[state];
        return new AirUvRecord(reading, hours, now, TimeZoneInfo.Utc) { ReadAt = Now, Stale = stale };
    }

    private static FactCard Weathers(string state)
    {
        var (reading, hours, now, stale) = States[state];
        return Assert.IsType<FactCard>(WeatherFactCards.Of(WeatherFactKind.Uv, new WeatherFactSky(reading, hours, TemperatureUnit.Celsius, now, TimeZoneInfo.Utc, Strings.Current) { ReadAt = Now, Stale = stale }));
    }

    [Theory]
    [MemberData(nameof(All))]
    public void S22407_it_stands_in_every_box_as_the_weather_s_card_does(string state)
    {
        var (own, weather) = (Assert.IsType<FactCard>(Uv(state).Card()), Weathers(state));
        FactPlans.Same(own, weather, text => text);

        // Its places, steps and colours too.
        foreach (var (width, height) in FactPlans.Sizes)
        {
            Assert.Equal(Drawn(weather), Drawn(own));

            string Drawn(FactCard card) => string.Join('\n', FactPlans.Of(card, width, height).Parts.Select(p => p is FactText t
                ? $"{t.Spot} {t.Box} {string.Join(" + ", t.Runs)}"
                : $"{p.GetType().Name} {p.Spot} {p.Box}"));
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void S22407_its_graph_and_its_rows_are_the_weather_s(string state)
    {
        var (own, weather) = (Uv(state).Card()!, Weathers(state));
        Assert.Equal(Rows(weather), Rows(own));
        Assert.Equal(weather.Awaits, own.Awaits);
        var (a, b) = (weather.Graph as FactCourse, own.Graph as FactCourse);
        Assert.Equal(a is null, b is null);
        if (a is not null)
        {
            Assert.Equal((a.Low, a.High, a.Limit, a.Now), (b!.Low, b.High, b.Limit, b.Now));
            Assert.Equal(a.Values, b.Values);
            Assert.Equal(a.Peaks, b.Peaks);
            Assert.Equal((a.Longer as FactCourse)?.Values, (b.Longer as FactCourse)?.Values);
        }

        static IEnumerable<string> Rows(FactCard card) => card.Rows.Select(r => $"{r.Row.Name}: {string.Join(" | ", r.Row.Values.Select(v => v.Text))}");
    }

    [Fact]
    public void S22407_without_an_index_there_is_no_card()
        => Assert.Null(new AirUvRecord(Reading(null) with { Days = [] }, null, Now, TimeZoneInfo.Utc).Card());

    [Fact]
    public void S22407_it_asks_for_the_weather_s_answers_at_its_place_and_none_of_the_air_s()
    {
        var config = new AirUvConfig { Latitude = 47.37, Longitude = 8.54 };
        var weather = new WeatherUvConfig { Latitude = 47.37, Longitude = 8.54 };
        Assert.Equal(Themia.Core.Sync.WeatherInterests.For(weather), Themia.Core.Sync.WeatherInterests.For(config));
        Assert.Equal(weather.HoursInterest(TimeSpan.FromHours(1)), config.WeatherHours(TimeSpan.FromHours(1)));
        Assert.Equal(weather.DataSource, config.DataSource);
        Assert.Null(config.HoursInterest(TimeSpan.FromHours(1)));
        Assert.Null(new AirUvConfig().WeatherHours(TimeSpan.FromHours(1)));
        Assert.Equal(48, Assert.IsType<AirUvConfig>(new AirUvConfig { Span = 48 }.Clone()).Span);
    }
}
