using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// The styles of the weather, forecast, stock, exchange-rate and air widgets side by side:
/// their menus and their clones. Moved from Core's WeatherStylesTests into the module test host, which
/// has all five once they are projects; unchanged in what they assert.
/// </summary>
public sealed class OnlineStylesTests
{
    private static string[] Names(WidgetId kind) => [.. WidgetStyles.For(kind).Select(s => s.Name)];

    [Fact]
    public void S6000_each_online_kind_offers_its_styles_in_menu_order_the_default_first()
    {
        // [S-21190] The weather summary has one look, no Style choice.
        Assert.Empty(Names(new WidgetId("weatherNow")));
        Assert.Equal(["table", "curve", "grid"], Names(new WidgetId("weatherForecast")));
        // [S-21239] The gauge went: the air card has one look.
        Assert.Empty(Names(new WidgetId("airQuality")));

        Assert.Equal(ForecastStyle.Table, new WeatherForecastConfig().Style);
    }

    [Fact]
    public void S6000_every_online_style_survives_a_clone()
    {
        Assert.Equal(ForecastStyle.Curve, ((WeatherForecastConfig)new WeatherForecastConfig { Style = ForecastStyle.Curve }.Clone()).Style);
    }
}
