using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.WeatherNow;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-723] The Standard style's reading as one item of the item base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device
/// widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"): the sky's glyph, the condition as its
/// name ("Overcast"), how it feels and today's high and low as its line ("Feels 9° · 14° / 6°"), the temperature with its unit
/// at its end. The place is never named ([S-12801]: the Header widget's). No bar: a temperature is no share.
/// </summary>
public static class WeatherNowItems
{
    /// <summary>[S-723] The line: "Feels 9°" where the reply has it, today's "14° / 6°" where it has them; empty for neither.</summary>
    public static string Line(Locale locale, CurrentWeather reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var parts = new List<string>(2);
        if (reading.FeelsLike is { } feels && double.IsFinite(feels))
        {
            parts.Add(WeatherNowStr.WidgetsC_Weather_FeelsShort.Format(locale, ("temperature", WeatherReport.Degrees(feels))));
        }

        if (reading.Today is { High: { } high, Low: { } low } && double.IsFinite(high) && double.IsFinite(low))
        {
            parts.Add($"{WeatherReport.Degrees(high)} / {WeatherReport.Degrees(low)}");
        }

        return string.Join(" · ", parts);
    }

    /// <summary>[S-723] The reading as its item, the temperature in <paramref name="unit"/>.</summary>
    public static Item Item(Locale locale, CurrentWeather reading, TemperatureUnit unit)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var (number, degrees) = WeatherReport.TemperatureParts(reading.Temperature, unit);
        var condition = WeatherReport.Describe(reading.Code);
        var line = Line(locale, reading);
        return new Item(
            "now",
            condition,
            new ItemLead(WeatherGlyph.Of(WeatherReport.Look(reading.Code)), ColourRole.TextPrimary),
            line,
            ItemEnd.Reading(number, degrees),
            Tooltip: line.Length > 0 ? $"{condition} · {number}{degrees} · {line}" : $"{condition} · {number}{degrees}");
    }

    /// <summary>[S-12813] No reading: the unknown sky, "--" at its end and why (<paramref name="why"/>; empty while not set up).</summary>
    public static Item Nothing(string why)
        => new("now", string.Empty, new ItemLead(Glyphs.Weather, ColourRole.TextSecondary), why, ItemEnd.Reading("--", "°"), Tooltip: why);
}
