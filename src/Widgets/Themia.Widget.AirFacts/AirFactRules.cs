using System.Text.Json.Serialization;
using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.App.Shell;

namespace Themia.Widget.AirFacts;

/// <summary>[S-11135] One row the air facts can show; the order is the kind's own (what a taller card adds next).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AirFactKind>))]
public enum AirFactKind
{
    /// <summary>[S-5105] The UV index and its WHO category.</summary>
    Uv,
    Pm25,

    /// <summary>[S-5106] The worst pollen in the air and its level.</summary>
    Pollen,
    Pm10,
    Ozone,
    Alder,
    Birch,
    Grass,
    Mugwort,
    Olive,
    Ragweed,

    /// <summary>[S-14714] The air quality index and its band, "Fair 25", on the place's scale ([S-5103]: European or US).</summary>
    Index,
}

/// <summary>[S-11135] [S-14680] Which reading of the air answer a kind shows, and its number as the card writes it.</summary>
public static class AirFactRules
{
    public static IReadOnlyList<AirFactKind> All { get; } = Enum.GetValues<AirFactKind>();

    /// <summary>The unit of the pollutants and of the pollens, with the space before it where it has one.</summary>
    public const string Dust = " µg/m³", Grains = "/m³";

    /// <summary>The air's glyph (U+EC0A, a leaf): the index's, the pollen's.</summary>
    public static readonly string Leaf = Glyphs.EnergySaver;

    /// <summary>[S-21973] Whether the service sends a reading hour by hour, so its card can say what comes: the index and the pollutants.</summary>
    public static bool HasHours(AirFactKind kind) => kind is AirFactKind.Index || Guide(kind) is not null;

    /// <summary>[S-22405] The WHO's guide for a pollutant, in µg/m³ (<see cref="FactLevels"/>); null: it has none here.</summary>
    public static double? Guide(AirFactKind kind) => kind switch
    {
        AirFactKind.Pm25 => FactLevels.Pm25Guide,
        AirFactKind.Pm10 => FactLevels.Pm10Guide,
        AirFactKind.Ozone => FactLevels.OzoneGuide,
        _ => null,
    };

    /// <summary>The pollen a kind of one pollen shows; null: it is no such kind.</summary>
    public static PollenType? Pollen(AirFactKind kind) => kind switch
    {
        AirFactKind.Alder => PollenType.Alder,
        AirFactKind.Birch => PollenType.Birch,
        AirFactKind.Grass => PollenType.Grass,
        AirFactKind.Mugwort => PollenType.Mugwort,
        AirFactKind.Olive => PollenType.Olive,
        AirFactKind.Ragweed => PollenType.Ragweed,
        _ => null,
    };

    /// <summary>[S-14603] A reading's figure in one of the service's hours, null where the hours carry none; the index on <paramref name="scale"/>.</summary>
    public static double? Hourly(AirFactKind kind, AirHour hour, AirQualityScale scale = AirQualityScale.European)
    {
        ArgumentNullException.ThrowIfNull(hour);
        return kind switch
        {
            AirFactKind.Index => scale == AirQualityScale.Us ? hour.UsAqi : hour.EuropeanAqi,
            AirFactKind.Pm25 => hour.Pm25,
            AirFactKind.Pm10 => hour.Pm10,
            AirFactKind.Ozone => hour.Ozone,
            _ => null,
        };
    }

    /// <summary>[S-11135] The number a kind shows now, the index's on <paramref name="scale"/>; null where the service sent none. All pollens: the worst one's.</summary>
    public static double? Now(AirFactKind kind, AirReading air, AirQualityScale scale = AirQualityScale.European)
    {
        ArgumentNullException.ThrowIfNull(air);
        return kind switch
        {
            AirFactKind.Index => AirQualityRules.Index(air, scale),
            AirFactKind.Uv => air.Uv,
            AirFactKind.Pm25 => air.Pm25,
            AirFactKind.Pm10 => air.Pm10,
            AirFactKind.Ozone => air.Ozone,
            AirFactKind.Pollen => !AirQualityRules.HasPollen(air) ? null
                : AirQualityRules.Pollen(air) is [var worst, ..] ? air.Pollen[worst.Type] : 0,
            _ => air.Pollen.TryGetValue(Pollen(kind)!.Value, out var grains) ? grains : null,
        };
    }

    /// <summary>[S-11135] A number as the card writes it: a pollutant with one decimal under 10, every other whole.</summary>
    public static string Number(Locale locale, AirFactKind kind, double value)
    {
        var tenth = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        return Guide(kind) is not null && tenth < 10
            ? LocaleFormat.Number(locale, tenth, 1)
            : LocaleFormat.Integer(locale, (long)Math.Round(value, MidpointRounding.AwayFromZero));
    }
}
