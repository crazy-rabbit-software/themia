using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22400] The level segments: one a band of an index, the lowest first, the present one lit. The bands, their words and which one holds are
/// <see cref="FactLevels"/>' alone, so the segment, the word and the colour never disagree. Given as a card's small picture they are the bar 60
/// wide under the figure and at a tile's foot; as its picture, the slot with the bands' words. Pure.
/// </summary>
public static class FactSegments
{
    /// <summary>The five steps of the UV index, for a card whose level is <see cref="FactLevels.Uv"/>.</summary>
    public static FactSteps Uv(Locale locale, double index) => new(FactLevels.UvWords(locale), (int)FactLevels.UvStep(index));

    /// <summary>The six bands of an air quality index, for a card whose level is <see cref="FactLevels.Air"/>.</summary>
    public static FactSteps Air(Locale locale, AirQualityScale scale, double index)
        => new(FactLevels.AirWords(locale, scale), (int)AirQualityRules.Band(scale, Math.Round(index, MidpointRounding.AwayFromZero)));

    /// <summary>The four steps of a pollen, for a card whose level is <see cref="FactLevels.Pollen"/>. None in the air lights nothing: its step is grey.</summary>
    public static FactSteps Pollen(Locale locale, PollenType type, double grains)
    {
        var level = AirQualityRules.Level(type, grains);
        return new FactSteps(FactLevels.PollenWords(locale), (int)level, Quiet: level == PollenLevel.None);
    }
}
