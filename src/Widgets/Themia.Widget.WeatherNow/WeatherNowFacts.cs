using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherNow;

/// <summary>What the card is told: the reading, where it is of, the scale, the moment, and since when an old reading holds (null: it is a new one).</summary>
public sealed record NowSky(CurrentWeather Reading, double Latitude, double Longitude, string? Place, TemperatureUnit Unit, DateTimeOffset Now, Locale Locale, TimeOnly? Stale = null);

/// <summary>A current value under or beside the weather.</summary>
/// <param name="Held">The widest it can be: whether it has room never turns on the reading of the moment.</param>
public sealed record NowFact(string Name, string Value, string Held);

/// <summary>[S-24910] What the card can say; <see cref="WeatherNowFace"/> says which of it a box shows, and where.</summary>
/// <param name="Glyph">The sky; null without a reading.</param>
/// <param name="Words">The sky in words, the longest first; without a reading why there is none.</param>
/// <param name="Stale">Since when an old reading holds: it stands in the place's line, with the warning.</param>
public sealed record NowSays(string? Glyph, string Degrees, IReadOnlyList<string> Words, string? Place, IReadOnlyList<NowFact> Facts, string? Stale, string Tooltip)
{
    /// <summary>The time alone, in a card too narrow for <see cref="Stale"/>.</summary>
    public string? StaleShort { get; init; }

    /// <summary>The line under the sky's words.</summary>
    public string? Under => Stale ?? Place;
}

/// <summary>[S-24910] The weather now in words and figures. Pure.</summary>
public static class WeatherNowFacts
{
    public static NowSays Of(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var (locale, reading) = (sky.Locale, sky.Reading);
        string[] words = [.. new[] { WeatherReport.Describe(locale, reading.Code), WeatherWords.Brief(locale, reading.Code) }.Distinct()];
        var (number, unit) = WeatherReport.TemperatureParts(reading.Temperature, sky.Unit);
        var (facts, stale) = (Facts(locale, reading), sky.Stale is { } at ? AnswerSay.From(locale, at) : null);
        IEnumerable<string?> tip = [sky.Place, $"{words[0]}, {number} {unit}", .. facts.Select(f => $"{f.Name} {f.Value}")];
        return new(
            WeatherGlyph.Of(WeatherReport.Look(reading.Code), DeskThings.IsDark(sky.Now, sky.Latitude, sky.Longitude)),
            WeatherReport.Degrees(reading.Temperature), words, sky.Place, facts, stale,
            string.Join('\n', tip.Where(t => !string.IsNullOrEmpty(t))))
        {
            StaleShort = sky.Stale is { } then ? LocaleFormat.Time(locale, then) : null,
        };
    }

    /// <summary>[S-24912] No reading yet: "--" and <paramref name="why"/>, no picture and no value.</summary>
    public static NowSays Nothing(IReadOnlyList<string> why, string? place)
    {
        ArgumentNullException.ThrowIfNull(why);
        return new(null, "--", why, place, [], null, why.Count > 0 ? why[0] : string.Empty);
    }

    /// <summary>What it feels like, the wind and the humidity; one the answer does not hold is not there.</summary>
    private static List<NowFact> Facts(Locale locale, CurrentWeather reading)
    {
        List<NowFact> facts = [];
        if (reading.FeelsLike is { } feels && double.IsFinite(feels))
        {
            facts.Add(new(WeatherNowStr.WeatherNow_FeelsLike.Text(locale), WeatherReport.Degrees(feels), WeatherNowFace.Widest[0]));
        }

        if (reading.WindKilometresPerHour is { } wind && double.IsFinite(wind))
        {
            facts.Add(new(WeatherNowStr.WeatherNow_Wind.Text(locale), WeatherReport.Wind(wind), WeatherReport.Wind(188)));
        }

        if (reading.Humidity is { } humid && double.IsFinite(humid))
        {
            facts.Add(new(WeatherNowStr.WeatherNow_Humidity.Text(locale), WeatherReport.Humidity(locale, humid), WeatherReport.Humidity(locale, 100)));
        }

        return facts;
    }
}
