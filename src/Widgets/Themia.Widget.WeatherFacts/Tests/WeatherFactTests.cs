using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.WeatherFacts.Tests;

/// <summary>[S-722] [S-13900]..[S-13903] [S-14608] The weather facts family: a kind a fact, its hours and its menu.</summary>
public sealed class WeatherFactTests
{
    private static readonly string[] Ids =
    [
        "weatherTemperature", "weatherHighLow", "weatherFeelsLike", "weatherHumidity", "weatherWind", "weatherPrecipitation", "weatherPressure",
        "weatherUv", "weatherCloudCover", "weatherGusts", "weatherSunrise", "weatherSunset",
    ];

    private static WidgetDescriptor Kind(string id) => ModuleCatalog.Of(new WidgetId(id));

    // ---- [S-13900] the family -----------------------------------------------------------------------

    [Fact]
    public void S13900_every_fact_is_a_kind_of_its_own_in_the_facts_order()
    {
        Assert.Equal(WeatherFactRules.All.Count, Ids.Length);
        for (var i = 0; i < Ids.Length; i++)
        {
            var kind = Kind(Ids[i]);
            var config = Assert.IsAssignableFrom<WeatherFactConfig>(kind.CreateDefault());
            Assert.Equal(WeatherFactRules.All[i], config.Fact);
            Assert.Equal(kind.ConfigType, config.GetType());
            Assert.Equal(WeatherFactKinds.Glyph(config.Fact), kind.Glyph);
            Assert.Contains("weather", kind.Keywords);
            Assert.Equal(new AddPlacement(AddFolderId.WeatherFacts, 0, i), kind.Add);
        }

        Assert.Equal(Ids.Length, Ids.Select(id => Kind(id).Label.Text(Locale.En)).Distinct().Count());
    }

    [Fact]
    public void S13900_the_kinds_are_named_after_their_fact()
    {
        Assert.Equal(
            ["Temperature", "High and low", "Feels like", "Humidity", "Wind", "Precipitation", "Pressure", "UV index", "Cloud cover", "Gusts", "Sunrise", "Sunset"],
            Ids.Select(id => Kind(id).Label.Text(Locale.En)));
        Assert.Equal(["Luftfeuchte", "Sonnenaufgang"], new[] { "weatherHumidity", "weatherSunrise" }.Select(id => Kind(id).Label.Text(Locale.De)));
    }

    [Fact]
    public void S13900_a_fact_card_keeps_its_place_and_its_span_through_the_state_file_and_a_copy()
    {
        WidgetConfig config = new WeatherWindConfig { Latitude = 47.3769, Longitude = 8.5417, LocationName = "Zurich, Switzerland", Span = 48 };
        var json = JsonSerializer.Serialize(config, StateJson.WidgetConfig);

        Assert.Contains("\"kind\": \"weatherWind\"", json, StringComparison.Ordinal);
        var plain = JsonSerializer.Serialize<WidgetConfig>(new WeatherWindConfig(), StateJson.WidgetConfig);
        Assert.DoesNotContain("span", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("style", plain, StringComparison.Ordinal);
        var back = Assert.IsType<WeatherWindConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal(("Zurich, Switzerland", WeatherFactKind.Wind, 48), (back.LocationName, back.Fact, back.Span));
        var copy = Assert.IsType<WeatherWindConfig>(config.Clone());
        Assert.NotSame(config, copy);
        Assert.Equal((47.3769, 48), (copy.Latitude, copy.Span));
    }

    // ---- [S-21973] the hours -------------------------------------------------------------------------

    [Fact]
    public void S13905_the_hourly_readings_have_the_hours_ahead_cloud_cover_and_the_day_s_facts_none()
    {
        Assert.Equal([WeatherFactKind.Today, WeatherFactKind.CloudCover, WeatherFactKind.Sunrise, WeatherFactKind.Sunset], WeatherFactRules.All.Where(f => !WeatherFactRules.HasHours(f)));
        Assert.All(WeatherFactRules.All, fact => Assert.Equal(WeatherFactRules.HasHours(fact), WeatherFactKinds.Of(fact).Hours is not null));
    }

    [Fact]
    public void S13903_the_place_s_hours_are_asked_for_a_fact_that_has_them_only()
    {
        Assert.Equal(new HoursInterest(47.37, 8.54, TimeSpan.FromMinutes(30)), new WeatherPressureConfig { Latitude = 47.37, Longitude = 8.54 }.HoursInterest(TimeSpan.FromMinutes(30)));
        Assert.Null(new WeatherPressureConfig().HoursInterest(TimeSpan.FromMinutes(30)));
        Assert.Null(new WeatherCloudCoverConfig { Latitude = 47.37, Longitude = 8.54 }.HoursInterest(TimeSpan.FromMinutes(30)));
    }

    // ---- [S-13903] the menu and the click ------------------------------------------------------------

    [Fact]
    public void S13903_the_menu_is_the_place_then_the_hours_where_the_fact_has_them()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new WeatherHumidityModule()).MenuLines(menu, new WeatherHumidityConfig());

        var place = WeatherPlaceRows.Lines(new WidgetMenuLines(() => { }), new WeatherHumidityConfig()).Select(l => l.Text).ToList();
        List<string> credit = [string.Empty, Str.Online_Source.Format(("name", "Open-Meteo"))]; // behind its divider, root [S-20393]
        Assert.Equal([.. place, .. credit], menu.Lines.Where(l => l.Shares != SharedSettings.MetricSpan.Key).Select(l => l.Text));
        Assert.Contains(menu.Lines.Concat(menu.StyleLines), l => l.Shares == SharedSettings.MetricSpan.Key);
        Assert.DoesNotContain(menu.Lines, l => l.LinkTo is not null);

        // [S-15560] A fact that means something for a day ahead has its Day after the place.
        var sunrise = new WidgetMenuLines(() => { });
        ((IWidgetModule)new WeatherSunriseModule()).MenuLines(sunrise, new WeatherSunriseConfig());
        Assert.Equal([.. place, "Day", .. credit], sunrise.Lines.Select(l => l.Text));
        Assert.Equal("day", sunrise.Lines[^3].Shares);
    }

    // ---- [S-15560] a day ahead --------------------------------------------------------------------

    [Fact]
    public void S15560_exactly_the_facts_that_mean_something_for_a_day_ahead_take_a_day()
    {
        Assert.Equal(
            [WeatherFactKind.Today, WeatherFactKind.Wind, WeatherFactKind.Precipitation, WeatherFactKind.Uv, WeatherFactKind.Sunrise, WeatherFactKind.Sunset],
            WeatherFactRules.All.Where(WeatherFactRules.TakesDay));
        Assert.True(new WeatherHighLowConfig().TakesDay);
        Assert.False(new WeatherHumidityConfig().TakesDay);
    }

    [Fact]
    public void S15560_a_day_survives_a_copy_and_a_day_a_fact_cannot_show_is_today_after_repair()
    {
        var config = new WeatherSunsetConfig { Day = 3 };
        Assert.Equal(3, ((WeatherSunsetConfig)config.Clone()).Day);

        var humidity = new WeatherHumidityConfig { Day = 2 };
        Assert.NotEmpty(humidity.Repair());
        Assert.Equal(0, humidity.Day);
    }

    [Fact]
    public void S13903_a_click_opens_the_forecast_for_its_place_and_nothing_without_one()
    {
        var config = new WeatherUvConfig { Latitude = 47.3769, Longitude = 8.5417, LocationName = "Zurich, Switzerland" };

        // [S-14706] Every fact's kind opens it, one target for the family.
        Assert.All(WeatherFactKinds.All, kind => Assert.Same(MetricOpens.Weather, kind.Opens));
        Assert.StartsWith("https://www.msn.com/", MetricOpens.Weather.Target(config)!.Value, StringComparison.Ordinal);
        Assert.Contains("/weather/forecast/in-Zurich?loc=", MetricOpens.Weather.Target(config)!.Value, StringComparison.Ordinal);
        Assert.Null(MetricOpens.Weather.Target(new WeatherUvConfig()));
    }
}
