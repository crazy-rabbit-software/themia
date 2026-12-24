using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.AirFacts.Tests;

/// <summary>[S-11135] [S-14680] The air's readings, a single metric each: their values, their hours and their menu.</summary>
public sealed class AirMetricTests
{
    private static AirReading Air(string body)
        => AirQualityWire.Parse("{\"current\":{\"time\":1760000400,\"interval\":3600" + body + "}}").Value!;

    [Fact]
    public void S11135_a_reading_is_its_number_and_one_not_sent_is_none()
    {
        var air = Air(",\"european_aqi\":25,\"pm2_5\":7.7,\"pm10\":11.9,\"uv_index\":2.5");

        Assert.Equal(11.9, AirFactRules.Now(AirFactKind.Pm10, air));
        Assert.Equal(2.5, AirFactRules.Now(AirFactKind.Uv, air));
        Assert.Equal(25, AirFactRules.Now(AirFactKind.Index, air));
        Assert.Null(AirFactRules.Now(AirFactKind.Ozone, air));
        Assert.Null(AirFactRules.Now(AirFactKind.Birch, air));
        Assert.Null(AirFactRules.Now(AirFactKind.Pollen, air));
    }

    [Fact]
    public void S11135_all_pollen_is_the_worst_s_count_not_the_largest()
    {
        var air = Air(",\"european_aqi\":25,\"alder_pollen\":0,\"birch_pollen\":40,\"grass_pollen\":0,\"mugwort_pollen\":0,\"olive_pollen\":0,\"ragweed_pollen\":25");

        Assert.Equal(25, AirFactRules.Now(AirFactKind.Pollen, air));
        Assert.Equal(40, AirFactRules.Now(AirFactKind.Birch, air));
        Assert.Equal(0, AirFactRules.Now(AirFactKind.Alder, air));
    }

    [Fact]
    public void S14685_the_index_and_the_pollutants_have_the_days_ahead()
    {
        Assert.Equal([AirFactKind.Pm25, AirFactKind.Pm10, AirFactKind.Ozone, AirFactKind.Index], AirFactRules.All.Where(AirFactRules.HasHours));
        Assert.All(AirFactRules.All.Where(fact => fact != AirFactKind.Uv), fact => Assert.Equal(AirFactRules.HasHours(fact) ? MetricHours.Air : null, AirKinds.Of(fact.ToString()).Hours));

        // [S-22407] The UV's hours are the weather's.
        Assert.Same(MetricHours.Weather, AirKinds.Of("Uv").Hours);
        Assert.Equal(7.7, AirFactRules.Hourly(AirFactKind.Pm25, new AirHour(DateTimeOffset.UnixEpoch) { Pm25 = 7.7 }));
    }

    [Fact]
    public void S14680_it_asks_for_the_index_s_air_answer_and_the_hours_only_for_a_fact_that_has_them()
    {
        var pm = new AirPm25Config { Latitude = 47.37, Longitude = 8.54 };
        Assert.Equal(new AirInterest(47.37, 8.54, OnlineCadence.Air(UpdateCadence.Current)), AirInterests.For(pm));
        Assert.Equal(new AirHoursInterest(47.37, 8.54, TimeSpan.FromHours(1)), pm.HoursInterest(TimeSpan.FromHours(1)));
        Assert.Null(new AirBirchConfig { Latitude = 47.37, Longitude = 8.54 }.HoursInterest(TimeSpan.FromHours(1)));
        Assert.Null(AirInterests.For(new AirPm25Config()));
        Assert.Null(new AirPm25Config().HoursInterest(TimeSpan.FromHours(1)));
    }

    [Fact]
    public void S14680_its_menu_is_the_place_and_the_hours_and_a_copy_keeps_both()
    {
        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new AirOzoneModule()).MenuLines(menu, new AirOzoneConfig());
        Assert.Contains(menu.Lines, l => l.Search is not null);
        Assert.Contains(menu.Lines.Concat(menu.StyleLines), l => l.Shares == SharedSettings.MetricSpan.Key);

        // The data's credit last (root [S-20393]).
        Assert.Contains("CAMS", Assert.IsType<SettingsNote>(menu.Lines[^1]).Text, StringComparison.Ordinal);

        var copy = Assert.IsType<AirOzoneConfig>(new AirOzoneConfig { Latitude = 1, Longitude = 2, Span = 48 }.Clone());
        Assert.Equal((1d, 48), (copy.Latitude!.Value, copy.Span));
    }
}
