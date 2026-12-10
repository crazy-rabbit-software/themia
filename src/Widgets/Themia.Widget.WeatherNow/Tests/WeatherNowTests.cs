using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.WeatherNow.Tests;

/// <summary>[S-11100] [S-11101] The weather's reading: one item on its base, no Style choice.</summary>
public sealed class WeatherNowTests
{
    private static readonly WidgetDescriptor Kind = new WeatherNowModule().Descriptor;

    [Fact]
    public void S13904_it_is_called_weather_summary_in_every_language()
    {
        Assert.Equal(("Weather summary", "Wetterübersicht"), (Kind.Label.Text(Locale.En), Kind.Label.Text(Locale.De)));
        Assert.All(Enum.GetValues<Locale>(), locale => Assert.False(string.IsNullOrWhiteSpace(Kind.Label.Text(locale))));
    }

    [Fact]
    public void S11101_its_item_is_one_item_tall_from_its_least_width_to_a_relaxed_most()
    {
        var sizing = Kind.Sizing(new WeatherNowConfig());
        Assert.Equal(Themia.Sdk.Items.ItemLayout.Face(WeatherNowItems.Shape, 0, 0).Natural.Height, sizing.Natural.Height);
        Assert.True(sizing.FixedHeight);
        Assert.True(sizing.Min.Width >= Themia.Sdk.Items.ItemLayout.LeastWidth && sizing.Max.Width > sizing.Natural.Width);
        Assert.Empty(sizing.Problems());
    }

    [Fact]
    public void S11100_it_has_no_style_choice_and_offers_its_item_base()
    {
        // Owner, 2026-12-09 (WR-30): "no, either they are their own base or they get removed": Large icon and Minimal are gone.
        var config = new WeatherNowConfig();
        Assert.IsNotAssignableFrom<IStyled>(config);
        Assert.IsNotAssignableFrom<IContentAligned>(config);
        Assert.True(((Themia.Sdk.Bases.IItemBase)config).OffersBase);
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Tile, ((WeatherNowConfig)new WeatherNowConfig { Base = Themia.Sdk.Bases.ItemBase.Tile }.Clone()).Base);
    }

    [Fact]
    public void S723_its_item_is_the_kinds_name_over_the_condition_how_it_feels_and_today_and_the_temperature_at_its_end()
    {
        var reading = new CurrentWeather(7.4, 4.6, 80, 10, 3) { Days = [new ForecastDay(new DateOnly(2026, 12, 8), 3, 2.2, 9.6, 0)] };
        var item = WeatherNowItems.Item(Locale.En, reading, TemperatureUnit.Celsius);

        // The kind's own name is the title (the owner's single readings), the condition leads the line.
        Assert.Equal(Kind.Label.Text(Locale.En), item.Title);
        Assert.Equal($"{WeatherReport.Describe(3)} · Feels 5° · 10° / 2°", item.Subtitle);
        Assert.Equal(("7", "°C"), (item.End!.Value, item.End.Unit));
        Assert.Equal(WeatherGlyph.Of(WeatherReport.Look(3)), item.Lead!.Glyph);
        Assert.Null(item.Bar);

        // A part the reply has none of takes no room: no feels-like, no day.
        Assert.Equal(WeatherReport.Describe(3), WeatherNowItems.Line(Locale.En, new CurrentWeather(7, null, null, null, 3)));
    }

    [Fact]
    public void S723_with_no_reading_the_item_keeps_its_title_over_why_and_the_readings_unit()
    {
        // WR-10, WR-11: the same two-line item as a reading's, never a status line alone; the unit stays the reading's.
        var nothing = WeatherNowItems.Nothing(Locale.En, "No network", TemperatureUnit.Celsius);
        Assert.Equal(Kind.Label.Text(Locale.En), nothing.Title);
        Assert.Equal("No network", nothing.Subtitle);
        Assert.Equal(("--", "°C"), (nothing.End!.Value, nothing.End.Unit));
        Assert.Equal("°F", WeatherNowItems.Nothing(Locale.En, "No network", TemperatureUnit.Fahrenheit).End!.Unit);
    }
}
