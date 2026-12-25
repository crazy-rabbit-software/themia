using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22400] The level segments: one a band of an index, the lowest first, the present one lit. The bands, their words and which one holds are
/// <see cref="FactLevels"/>' alone, so the segment, the word and the colour never disagree. Given as a card's small picture they are the bar 60
/// wide under the figure and at a tile's foot; as its picture, the slot with the bands' words. Pure.
/// </summary>
public static class FactSegments
{
    /// <summary>The top of the UV scale as drawn: its last step is open.</summary>
    private const double UvTop = 12;

    /// <summary>Where the steps of the UV index begin (WHO), as rounded: 3, 6, 8 and 11.</summary>
    private static readonly double[] UvFrom = [3, 6, 8, 11];

    private static readonly ColourRole[] UvColours = [ColourRole.LevelGood, ColourRole.LevelModerate, ColourRole.LevelPoor, ColourRole.LevelBad, ColourRole.LevelExtreme];

    private static readonly ColourRole[] AirColours = [ColourRole.LevelGood, ColourRole.LevelFair, ColourRole.LevelModerate, ColourRole.LevelPoor, ColourRole.LevelBad, ColourRole.LevelExtreme];

    /// <summary>The five steps of the UV index, for a card whose level is <see cref="FactLevels.Uv"/>.</summary>
    public static FactSteps Uv(Locale locale, double index) => new(FactLevels.UvWords(locale), (int)FactLevels.UvStep(index))
    {
        At = Math.Clamp(Math.Round(index, MidpointRounding.AwayFromZero) / UvTop, 0, 1),
        Regions = Regions([.. UvFrom.Select(f => f / UvTop)], UvColours),
    };

    /// <summary>The six bands of an air quality index, for a card whose level is <see cref="FactLevels.Air"/>; each is as wide as the others.</summary>
    public static FactSteps Air(Locale locale, AirQualityScale scale, double index)
    {
        var read = Math.Round(index, MidpointRounding.AwayFromZero);
        return new(FactLevels.AirWords(locale, scale), (int)AirQualityRules.Band(scale, read))
        {
            At = AirQualityRules.ScalePosition(scale, read),
            Regions = Regions([.. Enumerable.Range(1, 5).Select(i => i / 6.0)], AirColours),
        };
    }

    /// <summary>The four steps of a pollen, for a card whose level is <see cref="FactLevels.Pollen"/>. None in the air lights nothing: its step is grey, and the scale has no part for it.</summary>
    public static FactSteps Pollen(Locale locale, PollenType type, double grains)
    {
        var level = AirQualityRules.Level(type, grains);
        return new FactSteps(FactLevels.PollenWords(locale), (int)level, Quiet: level == PollenLevel.None)
        {
            At = AirQualityRules.PollenPosition(type, grains),
            Regions = Regions([1 / 3.0, 2 / 3.0], [ColourRole.LevelGood, ColourRole.LevelModerate, ColourRole.LevelBad]),
        };
    }

    private static IReadOnlyList<GaugeSegment> Regions(double[] from, ColourRole[] roles)
        => [.. roles.Select((role, i) => new GaugeSegment(i == 0 ? 0 : from[i - 1], i < from.Length ? from[i] : 1, role))];
}
