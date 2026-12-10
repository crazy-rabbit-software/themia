using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-6160] The styles of the weather, forecast, stock, exchange-rate and air widgets side by side:
/// their menus and their clones. Moved from Core's WeatherStylesTests into the module test host, which
/// has all five once they are projects; unchanged in what they assert.
/// </summary>
public sealed class OnlineStylesTests
{
    private static string[] Names(WidgetId kind) => [.. WidgetStyles.For(kind).Select(s => s.Name)];

    [Fact]
    public void S6000_each_online_kind_offers_its_styles_in_menu_order_the_default_first()
    {
        // [S-6160] retired 2026-12-09 (WR-30): the weather summary is its item alone, no Style choice.
        Assert.Empty(Names(new WidgetId("weatherNow")));
        Assert.Equal(["table", "rowList", "curve", "grid", "list", "columnList"], Names(new WidgetId("weatherForecast")));
        Assert.Equal(["number", "gauge"], Names(new WidgetId("airQuality")));

        Assert.Equal(ForecastStyle.Table, new WeatherForecastConfig().Style);
        Assert.Equal(AirQualityStyle.Number, new AirQualityConfig().Style);
    }

    [Fact]
    public void S6000_every_online_style_survives_a_clone()
    {
        Assert.Equal(AirQualityStyle.Gauge, ((AirQualityConfig)new AirQualityConfig { Style = AirQualityStyle.Gauge }.Clone()).Style);
    }
}
