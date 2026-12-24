using System.Text.Json.Serialization;
using Themia.Core.Widgets;

namespace Themia.Widget.WeatherFacts;

/// <summary>[S-722] [S-13900] One weather reading, and so one widget of the weather facts family: a kind per fact, in this order.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WeatherFactKind>))]
public enum WeatherFactKind
{
    /// <summary>[S-14714] The temperature now, "14°": the temperature graph's metric ([S-14713]).</summary>
    Temperature,

    /// <summary>[S-722] Today's high and low, "13° 6°".</summary>
    Today,
    FeelsLike,
    Humidity,
    Wind,
    Precipitation,
    Pressure,
    Uv,
    CloudCover,
    Gusts,
    Sunrise,
    Sunset,
}

/// <summary>
/// [S-722] [S-13900] The weather facts in their order: which have hours, which take a day. What each says is <see cref="WeatherFactCards"/>.
/// </summary>
public static class WeatherFactRules
{
    /// <summary>Every fact, in the kind's order.</summary>
    public static IReadOnlyList<WeatherFactKind> All { get; } = Enum.GetValues<WeatherFactKind>();

    /// <summary>
    /// [S-21973] Whether the service sends a fact hour by hour, so its card can have the hours ahead as its graph: all but cloud cover, the
    /// day's high and low and the sun's times.
    /// </summary>
    public static bool HasHours(WeatherFactKind kind) => kind is WeatherFactKind.Temperature or WeatherFactKind.FeelsLike or WeatherFactKind.Humidity
        or WeatherFactKind.Wind or WeatherFactKind.Precipitation or WeatherFactKind.Pressure or WeatherFactKind.Uv or WeatherFactKind.Gusts;

    /// <summary>
    /// [S-15513] Whether a fact means something for a day ahead, and so takes a repeater's day: the day's high and low, its
    /// rain, its strongest wind, its UV, and its sun's times (a day's name and sky are day parts, [S-13919]). The present's readings (feels like, humidity,
    /// pressure, cloud cover, gusts) do not.
    /// </summary>
    public static bool TakesDay(WeatherFactKind kind) => kind is WeatherFactKind.Today or WeatherFactKind.Precipitation
        or WeatherFactKind.Wind or WeatherFactKind.Uv or WeatherFactKind.Sunrise or WeatherFactKind.Sunset;
}
