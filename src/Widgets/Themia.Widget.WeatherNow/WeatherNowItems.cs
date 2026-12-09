using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.WeatherNow;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-723] [S-11101] The reading as one item of the item base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device
/// widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"; a single reading's title is "the kind's
/// own name ... over one detail line"): the sky's glyph, the kind's own name as its title, the condition leading its line with
/// how it feels and today's high and low ("Overcast · Feels 9° · 14° / 6°"), the temperature with its unit at its end. The
/// place is never named ([S-12801]: the Header widget's). No bar: a temperature is no share.
/// </summary>
public static class WeatherNowItems
{
    /// <summary>The parts its item has.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End];

    /// <summary>[S-723] What its face draws: the parts, the temperature a reading at the end. The one place its item's shape is said.</summary>
    public static ItemShape Shape { get; } = ItemShape.Of(Parts, [], reading: true);

    /// <summary>[S-11101] The widest temperature at 28 with its unit ("-18°F"), for the least width.</summary>
    public static double EndWidth => Math.Ceiling((HeroFit.Ems("-18") * FamilyType.Big28.FontSize) + (HeroFit.Ems("°F") * FamilyType.Unit(FamilyType.Big28).FontSize));

    /// <summary>
    /// [S-11101] The reading's sizing: its item on its base (the item base's one face), from the least that holds the sky, the
    /// start of its line and "-18°F" to a relaxed most.
    /// </summary>
    public static Themia.Sdk.WidgetSizing Sizing(WeatherNowConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Themia.Sdk.Bases.ItemBases.Face(config.Base, Shape, ItemLayout.WidestLine(["Feels -18° · -10° / -22°"]), EndWidth);
    }

    /// <summary>[S-723] The item's title: the kind's own name in <paramref name="locale"/>.</summary>
    public static string Title(Locale locale) => WeatherNowStr.Widget_WeatherCurrent_Label.Text(locale);

    /// <summary>
    /// [S-723] The line: the condition first, then "Feels 9°" where the reply has it and today's "14° / 6°" where it has them.
    /// </summary>
    public static string Line(Locale locale, CurrentWeather reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var parts = new List<string>(3) { WeatherReport.Describe(reading.Code) };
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
        var title = Title(locale);
        var line = Line(locale, reading);
        return new Item(
            "now",
            title,
            new ItemLead(WeatherGlyph.Of(WeatherReport.Look(reading.Code)), ColourRole.TextPrimary),
            line,
            ItemEnd.Reading(number, degrees),
            Tooltip: $"{title} · {number}{degrees} · {line}");
    }

    /// <summary>
    /// [S-12813] No reading (WR-10, WR-11): the same two-line item, the unknown sky, the kind's name over why
    /// (<paramref name="why"/>; empty while not set up), "--" at its end with the unit a reading has in <paramref name="unit"/>.
    /// </summary>
    public static Item Nothing(Locale locale, string why, TemperatureUnit unit)
    {
        var title = Title(locale);
        return new(
            "now",
            title,
            new ItemLead(Glyphs.Weather, ColourRole.TextSecondary),
            why,
            ItemEnd.Reading("--", WeatherReport.UnitSymbol(unit)),
            Tooltip: why.Length > 0 ? $"{title} · {why}" : title);
    }
}
