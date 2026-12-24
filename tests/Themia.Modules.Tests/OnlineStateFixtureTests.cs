using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Model;
using Themia.Core.Storage;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-44] The online widgets' settings as users have them, generated once with the build from before
/// they became projects (`011bda01`; Fixtures/state-online-configured.json, ids w00.., not anyone's
/// real file): a place's coordinates and name, the location-name switch, every style, the air index,
/// the pair, the instrument with its holding and colours, and the shared Fahrenheit scale. Each widget
/// now reads it from its own module's JSON context; this pins that the file still loads with no repair,
/// reads the same values and writes back byte for byte.
/// </summary>
public sealed class OnlineStateFixtureTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-online-configured.json"));

    [Fact]
    public void S44_the_online_widgets_configured_state_loads_without_a_repair_and_writes_back_unchanged()
    {
        var json = Fixture();
        var parsed = StateDocument.Parse(json);

        Assert.NotNull(parsed.State);
        Assert.Empty(parsed.Repairs);
        var written = JsonSerializer.Serialize(parsed.State, StateJson.AppState);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(written)), "the online widgets' state does not write back as it was read");
    }

    [Fact]
    public void S44_the_online_widgets_configured_state_reads_the_places_and_choices_it_holds()
    {
        var state = StateDocument.Parse(Fixture()).State!;
        var configs = Assert.Single(state.Views).Widgets.Select(w => w.Config).ToList();

        var now = Assert.IsType<WeatherNowConfig>(configs[0]);
        Assert.Equal((47.3667, 8.55, "Zürich, Zurich, Switzerland"), (now.Latitude, now.Longitude, now.LocationName));

        var forecast = Assert.IsType<WeatherForecastConfig>(configs[1]);
        Assert.Equal((-33.8688, 151.2093, false, ForecastStyle.Curve), (forecast.Latitude, forecast.Longitude, forecast.DrawsPrecipitation, forecast.Style));

        var air = Assert.IsType<AirQualityConfig>(configs[2]);
        Assert.Equal((40.7128, -74.006, AirQualityScale.Us), (air.Latitude, air.Longitude, air.Scale));

        var rain = Assert.IsType<RainNextHourConfig>(configs[3]);
        Assert.Equal((52.52, 13.405, "Berlin, Land Berlin, Germany"), (rain.Latitude, rain.Longitude, rain.LocationName));

        var rates = Assert.IsType<StockConfig>(configs[4]);
        Assert.Equal((StockShows.ExchangeRate, "CHF", "JPY"), (rates.Shows, rates.BaseCurrency, rates.QuoteCurrency));

        var stocks = Assert.IsType<StockConfig>(configs[5]);
        Assert.Equal(("bitcoin", QuoteMarket.Crypto, QuoteRange.Month), (stocks.Symbol, stocks.Market, stocks.Range));
        Assert.Equal((0.25, true), (stocks.SharesOwned, stocks.ShowExtendedHours));

        Assert.Equal(TemperatureScale.Fahrenheit, state.Preferences.Region.Temperature);
    }

    [Fact]
    public void S21239_a_saved_gauge_loads_as_the_one_look_with_its_choices_kept_and_the_log_says_so()
    {
        var json = JsonNode.Parse(Fixture())!;
        json["views"]![0]!["widgets"]![2]!["config"]!["style"] = "gauge";

        var parsed = StateDocument.Parse(json.ToJsonString());

        Assert.Contains("dropped the unknown config key 'style'", Assert.Single(parsed.Repairs), StringComparison.Ordinal);
        var air = Assert.IsType<AirQualityConfig>(parsed.State!.Views[0].Widgets[2].Config);
        Assert.Equal((AirQualityScale.Us, 40.7128), (air.Scale, air.Latitude));
    }
}
