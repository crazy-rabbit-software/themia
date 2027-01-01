using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.WeatherNow.Tests;

/// <summary>[S-24910]..[S-24914] The weather now: what it says, and where in each box.</summary>
public sealed class WeatherNowTests
{
    private static readonly WidgetDescriptor Kind = new WeatherNowModule().Descriptor;

    private static NowSky Sky(double temperature = 9.4, int? code = 3, Locale locale = Locale.En, int hour = 10, string? place = "Zürich", TimeOnly? stale = null, double longitude = 8.54)
        => new(new CurrentWeather(temperature, 7.6, 80, 14, code), 47.37, longitude, place, TemperatureUnit.Celsius, new DateTimeOffset(2026, 12, 23, hour, 40, 0, TimeSpan.Zero), locale, stale);

    /// <summary>Letters as wide as the family's own on average.</summary>
    private static double Ruler(string text, TypeStep step) => text.Length * step.FontSize * 0.56;

    private static IReadOnlyList<NowPart> Lay(NowSays says, double width, double height, bool bare = false) => WeatherNowFace.Lay(says, width, height, bare, Ruler);

    private static string? Text(IReadOnlyList<NowPart> parts, NowSlot slot) => parts.FirstOrDefault(p => p.Slot == slot)?.Text;

    private static double Size(IReadOnlyList<NowPart> parts, NowSlot slot) => parts.Where(p => p.Slot == slot).Select(p => slot == NowSlot.Sky ? p.Box.Width : p.Step.FontSize).FirstOrDefault();

    public static IReadOnlyList<(string Name, NowSays Says)> States { get; } =
    [
        ("sample", WeatherNowFacts.Of(Sky())),
        ("bitter", WeatherNowFacts.Of(Sky(-18, 67, place: "San Carlos de Bariloche"))),
        ("German", WeatherNowFacts.Of(Sky(locale: Locale.De))),
        ("no place", WeatherNowFacts.Of(Sky(place: null))),
        ("stale", WeatherNowFacts.Of(Sky(stale: new TimeOnly(9, 20)))),
        ("loading", WeatherNowFacts.Nothing(["Loading"], "Zürich")),
        ("bare reading", WeatherNowFacts.Of(Sky() with { Reading = new CurrentWeather(9.4, null, null, null, 3) })),
    ];

    [Fact]
    public void S13904_it_is_called_weather_summary_in_every_language()
    {
        Assert.Equal(("Weather summary", "Wetterübersicht"), (Kind.Label.Text(Locale.En), Kind.Label.Text(Locale.De)));
        Assert.All(Enum.GetValues<Locale>(), locale => Assert.False(string.IsNullOrWhiteSpace(Kind.Label.Text(locale))));
    }

    [Fact]
    public void S24910_a_new_card_says_the_sky_the_temperature_the_place_and_the_values_now()
    {
        var size = Kind.Sizing(new WeatherNowConfig()).Natural;
        var parts = Lay(WeatherNowFacts.Of(Sky()), size.Width, size.Height);
        Assert.Equal((Glyphs.Cloudy, "9°", "Overcast", "Zürich"), (Text(parts, NowSlot.Sky), Text(parts, NowSlot.Degrees), Text(parts, NowSlot.Words), Text(parts, NowSlot.Under)));
        Assert.Equal(["Feels like", "Wind", "Humidity"], parts.Where(p => p.Slot == NowSlot.Name).Select(p => p.Text));
        Assert.Equal(["8°", "14 km/h", "80%"], parts.Where(p => p.Slot == NowSlot.Value).Select(p => p.Text));
        Assert.Equal((96, 68), (Size(parts, NowSlot.Sky), Size(parts, NowSlot.Degrees)));
    }

    [Fact]
    public void S24910_a_value_the_answer_does_not_hold_is_not_there()
    {
        var says = WeatherNowFacts.Of(Sky() with { Reading = new CurrentWeather(9.4, double.NaN, 80, null, null) });
        Assert.Equal(["Humidity"], says.Facts.Select(f => f.Name));
        Assert.DoesNotContain("--", says.Tooltip);
    }

    [Fact]
    public void S24910_long_words_stand_in_smaller_type_before_they_say_less()
    {
        var says = WeatherNowFacts.Of(Sky(-18, 67));
        Assert.Equal("Heavy freezing rain", Text(Lay(says, 300, 200), NowSlot.Words));
        Assert.Equal("Rain", Text(Lay(says, 100, 100), NowSlot.Words));
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(40, 20)]
    [InlineData(20, 40)]
    [InlineData(60, 60)]
    public void S24911_the_smallest_card_says_the_temperature(double width, double height)
        => Assert.Equal("9°", Text(Lay(WeatherNowFacts.Of(Sky()), width, height), NowSlot.Degrees));

    [Fact]
    public void S24911_a_larger_card_never_says_less_nor_smaller()
    {
        foreach (var (name, says) in States)
        {
            foreach (var bare in new[] { false, true })
            {
                // A size by every step it has reached, so a figure drawn smaller is a fact lost.
                BoxWalk.Contain($"{name} {bare}", (w, h) =>
                {
                    var parts = Lay(says, w, h, bare);
                    return [
                        .. parts.Where(p => p.Slot is not NowSlot.Under).Select(p => $"{p.Slot}{p.Fact}"),
                        .. new[] { NowSlot.Sky, NowSlot.Degrees }.SelectMany(s => new[] { 9, 12, 14, 16, 20, 28, 32, 40, 48, 68, 96, 136 }.Where(step => step <= Size(parts, s)).Select(step => $"{s} at {step}")),
                    ];
                });
            }
        }
    }

    [Fact]
    public void S24911_every_part_stands_in_the_card_and_none_on_another()
    {
        foreach (var (name, says) in States)
        {
            foreach (var bare in new[] { false, true })
            {
                foreach (var width in BoxSides.Of(name))
                {
                    foreach (var height in BoxSides.Of(name))
                    {
                        var parts = Lay(says, width, height, bare);
                        var at = $"{name} {width}x{height} {bare}";
                        Assert.NotEmpty(parts);
                        foreach (var p in parts)
                        {
                            Assert.True(p.Box.X >= 0 && p.Box.X + p.Box.Width <= width && (width <= 20 || height <= 20 || (p.Box.Y >= 0 && p.Box.Y + p.Box.Height <= height)) && p.Box.Width > 0, $"{at}: {p}");
                        }

                        for (var i = 0; i < parts.Count; i++)
                        {
                            Assert.All(parts.Skip(i + 1), o => Assert.False(
                                parts[i].Box.X < o.Box.X + o.Box.Width && o.Box.X < parts[i].Box.X + parts[i].Box.Width && parts[i].Box.Y < o.Box.Y + o.Box.Height && o.Box.Y < parts[i].Box.Y + parts[i].Box.Height,
                                $"{at}: {parts[i]} over {o}"));
                        }

                        // Only a name is ever cut: a temperature, a time and a figure stand whole.
                        foreach (var p in parts.Where(p => p.Slot is NowSlot.Degrees or NowSlot.Value || (p.Slot == NowSlot.Under && says.Stale is not null)))
                        {
                            Assert.True(Ruler(p.Text, p.Step) <= p.Box.Width + 0.5 || width <= 20, $"{at}: {p} is cut");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S24911_no_weather_changes_the_layout()
    {
        foreach (var (width, height) in new[] { (300, 200), (190, 130), (330, 60), (160, 300), (590, 200), (100, 100) })
        {
            static IEnumerable<(NowSlot, double)> Form(IReadOnlyList<NowPart> parts) => parts.Select(p => (p.Slot, p.Slot is NowSlot.Words ? 0 : p.Step.FontSize));
            Assert.Equal(Form(Lay(WeatherNowFacts.Of(Sky(3, 0)), width, height)), Form(Lay(WeatherNowFacts.Of(Sky(-28, 67)), width, height)));
        }
    }

    [Fact]
    public void S24912_an_old_reading_says_since_when_in_the_places_line()
    {
        var says = WeatherNowFacts.Of(Sky(stale: new TimeOnly(9, 20)));
        string? Under(double width, double height) => Text(Lay(says, width, height), NowSlot.Under)?.Replace('\u202f', ' ');
        Assert.Equal("From 9:20 AM", Under(300, 200));
        Assert.Contains("Zürich", says.Tooltip);

        // Too narrow for the sentence: the time; for that too: the warning alone.
        Assert.Equal("9:20 AM", Under(110, 140));
        Assert.Null(Under(70, 140));
        Assert.Contains(Lay(says, 70, 140), p => p.Slot == NowSlot.Mark);
    }

    [Fact]
    public void S24912_without_a_reading_it_says_why_and_draws_no_picture()
    {
        var parts = Lay(WeatherNowFacts.Nothing(["Loading"], "Zürich"), 300, 200);
        Assert.Equal(("--", "Loading", "Zürich"), (Text(parts, NowSlot.Degrees), Text(parts, NowSlot.Words), Text(parts, NowSlot.Under)));
        Assert.DoesNotContain(parts, p => p.Slot is NowSlot.Sky or NowSlot.Name);
    }

    [Fact]
    public void S24913_only_a_clear_night_is_the_moon_by_the_sun_at_the_place()
    {
        Assert.Equal(Glyphs.Sun, WeatherNowFacts.Of(Sky(code: 0)).Glyph);
        Assert.Equal(Glyphs.Moon, WeatherNowFacts.Of(Sky(code: 0, hour: 21)).Glyph);
        Assert.Equal(WeatherGlyph.Of(WeatherLook.Rain), WeatherNowFacts.Of(Sky(code: 61, hour: 21)).Glyph);

        // The same moment on the other side of the earth.
        Assert.Equal(Glyphs.Moon, WeatherNowFacts.Of(Sky(code: 0, longitude: -171)).Glyph);
    }

    [Fact]
    public void S24914_a_saved_title_bar_and_graph_type_are_left_behind_and_the_place_stays()
    {
        var config = Assert.IsType<WeatherNowConfig>(ConfigJson.Read("WeatherNow",
            """{ "kind": "weatherNow", "latitude": 1, "longitude": 2, "locationName": "Accra", "chart": "line", "head": { "place": "bottom", "title": "Out", "rollUp": true, "rolled": true } }"""));
        Assert.Equal((1, 2, "Accra"), (config.Latitude, config.Longitude, config.LocationName));
        Assert.IsNotAssignableFrom<IHeaded>(config);
        Assert.IsNotAssignableFrom<IGraphLook>(config);
    }
}
