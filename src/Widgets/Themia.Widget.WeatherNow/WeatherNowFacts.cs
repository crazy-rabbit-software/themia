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

/// <summary>One of the coming hours: its temperature in the card's unit, its sky (what falls where something does), and whether rain or snow falls in it.</summary>
public readonly record struct NowHour(DateTimeOffset At, double? Temperature, int? Code, bool Wet);

/// <summary>[S-21191] [S-21192] The weather now as the meters' facts: the sky, the day's high and low and the temperature in the title bar, the coming hours as bars. Pure.</summary>
public static class WeatherNowFacts
{
    /// <summary>The hours ahead the graph shows, the one under way with them.</summary>
    public const int Span = 24;

    /// <summary>What the title bar calls the card: the sky, in words, then in one.</summary>
    public static IReadOnlyList<string> Titles(Locale locale, int? code) => [.. new[] { WeatherReport.Describe(locale, code), WeatherWords.Brief(locale, code) }.Distinct()];

    /// <param name="ruler">How wide a text is drawn: what stands round the graph is there whole or not at all.</param>
    /// <param name="stale">Since when an old reading holds; null: it is a new one.</param>
    public static MeterFacts Of(NowSky sky, MeterRuler ruler, TimeOnly? stale = null)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(ruler);
        var (locale, reading) = (sky.Locale, sky.Reading);
        var titles = Titles(locale, reading.Code);
        var (number, unit) = WeatherReport.TemperatureParts(reading.Temperature, sky.Unit);
        var day = sky.Today is { High: { } high, Low: { } low } ? $"{WeatherReport.Degrees(high)} {WeatherReport.Degrees(low)}" : null;
        return new MeterFacts(titles[0], new MeterWord(number, " " + unit, Held: "-88"))
        {
            ShortTitles = [.. titles.Skip(1)],
            Role = stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Detail = day is null ? null : new MeterWord(day, Held: "-88° -88°"),
            Picture = WeatherNowRound.Of(sky, ruler),
            Stale = stale is { } at ? AnswerSay.From(locale, at) : null,
            StaleShort = stale is { } then ? LocaleFormat.Time(locale, then) : string.Empty,
            Tooltip = $"{titles[0]}, {number} {unit}{(day is null ? string.Empty : $"\n{day}")}\n{string.Join('\n', WeatherNowRound.Said(sky).Select(s => $"{s.Name} {s.Value}"))}",
        };
    }

    /// <summary>A bar for each of <paramref name="hours"/>, as high as its temperature; one with rain or snow in it in the accent, a dry one neutral.</summary>
    public static MeterColumns Bars(IReadOnlyList<NowHour> hours)
    {
        ArgumentNullException.ThrowIfNull(hours);
        return MeterColumns.Apart([.. hours.Select(h => new MeterColumn(h.Temperature ?? double.NaN, h.Wet ? ColourRole.Accent : ColourRole.TextTertiary))]) is { Empty: false } bars ? bars : MeterColumns.Awaited;
    }

    /// <summary>The coming hours, the one under way first, as the reading says it; none where they are not held or none of them is now.</summary>
    public static IReadOnlyList<NowHour> Ahead(NowSky sky)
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
            return [];
        }

        // What fell in an hour is stamped at its end: the rain of a bar is the next hour's.
        List<NowHour> ahead = [];
        for (var i = from; i < Math.Min(from + Span, held.Count); i++)
        {
            var value = (i == from ? sky.Reading.Temperature : null) ?? WeatherWords.In(sky.Unit, held[i].Temperature);
            var wet = i + 1 < held.Count && WeatherWords.IsWet(held[i + 1]);
            var code = i == from ? sky.Reading.Code : held[i].Code;

            // [S-23381] The sky is a moment's, the rain an hour's: a wet hour shows what falls in it, never a dry cloud over a blue bar.
            ahead.Add(new(held[i].At, value, wet && !Falls(code) && Falls(held[i + 1].Code) ? held[i + 1].Code : code, wet));
        }

        return ahead;
    }

    private static bool Falls(int? code) => WeatherReport.Look(code) is WeatherLook.Drizzle or WeatherLook.Rain or WeatherLook.Snow or WeatherLook.Thunderstorm;
}
