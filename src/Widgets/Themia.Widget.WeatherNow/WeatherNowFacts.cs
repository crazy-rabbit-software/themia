using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.WeatherNow;

/// <summary>[S-21191] What the card is told: the reading, the hours where they are held, the scale, the moment and the clock it is read by.</summary>
public sealed record NowSky(CurrentWeather Reading, WeatherHours? Hours, TemperatureUnit Unit, DateTimeOffset Now, TimeZoneInfo Zone, Locale Locale)
{
    /// <summary>Today as it is held, or null; by its date, so an answer kept over midnight names no wrong day.</summary>
    public ForecastDay? Today => Reading.Days.FirstOrDefault(d => d.Day == DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime));
}

/// <summary>[S-21191] [S-21192] The weather now as the meters' facts: the sky, the day's high and low and the temperature in the title bar, the coming hours as bars. Pure.</summary>
public static class WeatherNowFacts
{
    /// <summary>The hours ahead the graph shows, the one under way with them.</summary>
    public const int Span = 24;

    /// <summary>What the title bar calls the card: the sky, in words, then in one.</summary>
    public static IReadOnlyList<string> Titles(Locale locale, int? code) => [.. new[] { WeatherReport.Describe(locale, code), WeatherWords.Brief(locale, code) }.Distinct()];

    /// <param name="stale">Since when an old reading holds; null: it is a new one.</param>
    public static MeterFacts Of(NowSky sky, TimeOnly? stale = null)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var (locale, reading) = (sky.Locale, sky.Reading);
        var titles = Titles(locale, reading.Code);
        var (number, unit) = WeatherReport.TemperatureParts(reading.Temperature, sky.Unit);
        var day = sky.Today is { High: { } high, Low: { } low } ? $"{WeatherReport.Degrees(high)} {WeatherReport.Degrees(low)}" : null;
        return new MeterFacts(titles[0], new MeterWord(number, " " + unit, Held: "-88"))
        {
            ShortTitles = [.. titles.Skip(1)],
            Role = stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Detail = day is null ? null : new MeterWord(day, Held: "-88° -88°"),
            Picture = Bars(sky),
            Stale = stale is { } at ? AnswerSay.From(locale, at) : null,
            StaleShort = stale is { } then ? LocaleFormat.Time(locale, then) : string.Empty,
            Tooltip = $"{titles[0]}, {number} {unit}{(day is null ? string.Empty : $"\n{day}")}",
        };
    }

    /// <summary>A bar an hour from the one under way, as high as its temperature; one with rain or snow in it in the accent, a dry one neutral.</summary>
    public static MeterColumns Bars(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var held = sky.Hours?.Hours ?? [];
        var from = -1;
        for (var i = 0; i < held.Count && held[i].At <= sky.Now; i++)
        {
            from = i;
        }

        if (from < 0 || sky.Now - held[from].At >= TimeSpan.FromHours(1))
        {
            return MeterColumns.Awaited;
        }

        // What fell in an hour is stamped at its end: the rain of a bar is the next hour's.
        List<MeterColumn> bars = [];
        for (var i = from; i < Math.Min(from + Span, held.Count); i++)
        {
            var value = (i == from ? sky.Reading.Temperature : null) ?? WeatherWords.In(sky.Unit, held[i].Temperature) ?? double.NaN;
            var wet = i + 1 < held.Count && WeatherWords.IsWet(held[i + 1]);
            bars.Add(new(value, wet ? ColourRole.Accent : ColourRole.TextTertiary));
        }

        return MeterColumns.Apart(bars);
    }
}
