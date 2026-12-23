using Themia.App.Shell;

namespace Themia.Core.Widgets;

/// <summary>
/// The Segoe glyph for a condition, the one both weather widgets draw, so a day reads the same in
/// the current conditions and in the forecast. [S-652] One glyph per kind of weather.
/// </summary>
public static class WeatherGlyph
{
    public static string Of(WeatherLook look) => look switch
    {
        WeatherLook.Clear => Glyphs.Sun,
        WeatherLook.PartlyCloudy or WeatherLook.Overcast => Glyphs.Cloudy,
        WeatherLook.Fog => Glyphs.Fog,
        WeatherLook.Drizzle or WeatherLook.Rain => Glyphs.Rain,
        WeatherLook.Snow => Glyphs.Snow,
        WeatherLook.Thunderstorm => Glyphs.Thunderstorm,
        _ => Glyphs.Weather,
    };

    /// <summary>[S-21190] The sky now: a clear one at <paramref name="night"/> is the moon.</summary>
    public static string Of(WeatherLook look, bool night) => night && look == WeatherLook.Clear ? Glyphs.Moon : Of(look);

    /// <summary>[S-21190] Whether <paramref name="now"/> (the place's clock) is before the day's sunrise or after its sunset; a day that names neither is day.</summary>
    public static bool IsNight(ForecastDay? today, TimeOnly now)
        => today is { Sunrise: { } rise, Sunset: { } set } && (now < rise || now >= set);
}
