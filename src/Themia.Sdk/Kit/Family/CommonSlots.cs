using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Sdk.Kit;

/// <summary>[S-24921] The colour slots several widgets have, each named once: a graph is "Graph" and a full drive "Nearly full" wherever one is drawn.</summary>
public static class CommonSlots
{
    /// <summary>A graph, a gauge or a bar of one value.</summary>
    public static ColourSlot Graph { get; } = Main(Str.Chart_Graph);

    /// <summary>A bar that runs with the time.</summary>
    public static ColourSlot Progress { get; } = Main(Str.Parts_Group_Progress);

    /// <summary>A control's level (a volume).</summary>
    public static ColourSlot Level { get; } = Main(Str.Widget_Colours_Level);

    /// <summary>What is done of a list or a habit.</summary>
    public static ColourSlot Done { get; } = Main(Str.Widget_Colours_Done);

    /// <summary>Rain in a graph.</summary>
    public static ColourSlot Rain { get; } = Main(Str.Widget_Colours_Rain);

    /// <summary>A calendar's own marks: its events where no calendar has a colour of its own.</summary>
    public static ColourSlot Events { get; } = Main(Str.Widget_Colours_Events);

    /// <summary>A low charge.</summary>
    public static ColourSlot Low { get; } = new(ColourRole.Critical, Str.Facts_Level_Low.Local());

    /// <summary>A load past its first and its second limit.</summary>
    public static IReadOnlyList<ColourSlot> Load { get; } = Limits(Str.Widget_Colours_High, Str.Widget_Colours_VeryHigh);

    /// <summary>A store filling up.</summary>
    public static IReadOnlyList<ColourSlot> Filling { get; } = Limits(Str.Facts_Level_Tight, Str.Facts_Level_NearlyFull);

    /// <summary>A temperature past its limits.</summary>
    public static IReadOnlyList<ColourSlot> Heat { get; } = Limits(Str.Facts_Level_Warm, Str.Facts_Level_Hot);

    /// <summary>The words of a reading whose scale has colours of its own, where they warn.</summary>
    public static IReadOnlyList<ColourSlot> Warnings { get; } = Limits(Str.Widget_Colours_Warning, Str.Widget_Colours_Severe);

    /// <summary>The five steps of the UV index.</summary>
    public static IReadOnlyList<ColourSlot> Uv { get; } =
    [
        new(ColourRole.LevelGood, Str.Facts_Level_Uv_Low.Local()),
        new(ColourRole.LevelModerate, Str.Facts_Level_Uv_Moderate.Local()),
        new(ColourRole.LevelPoor, Str.Facts_Level_Uv_High.Local()),
        new(ColourRole.LevelBad, Str.Facts_Level_Uv_VeryHigh.Local()),
        new(ColourRole.LevelExtreme, Str.Facts_Level_Uv_Extreme.Local()),
    ];

    /// <summary>A widget's one accented part, under the name it has there.</summary>
    public static ColourSlot Main(Str label) => new(ColourRole.Accent, label.Local());

    /// <summary>A reading past its first limit and past its second.</summary>
    public static IReadOnlyList<ColourSlot> Limits(Str first, Str second) => [new(ColourRole.Caution, first.Local()), new(ColourRole.Critical, second.Local())];

    /// <summary>[S-24921] The six bands of an air quality index, by the names of the scale in force.</summary>
    public static IReadOnlyList<ColourSlot> Air(bool us)
    {
        Str[] words = us
            ? [Str.Facts_Level_Us_Band0, Str.Facts_Level_Us_Band1, Str.Facts_Level_Us_Band2, Str.Facts_Level_Us_Band3, Str.Facts_Level_Us_Band4, Str.Facts_Level_Us_Band5]
            : [Str.Facts_Level_Eu_Band0, Str.Facts_Level_Eu_Band1, Str.Facts_Level_Eu_Band2, Str.Facts_Level_Eu_Band3, Str.Facts_Level_Eu_Band4, Str.Facts_Level_Eu_Band5];
        ColourRole[] roles = [ColourRole.LevelGood, ColourRole.LevelFair, ColourRole.LevelModerate, ColourRole.LevelPoor, ColourRole.LevelBad, ColourRole.LevelExtreme];
        return [.. roles.Zip(words, (role, word) => new ColourSlot(role, word.Local()))];
    }

    /// <summary>A system meter's: its graph unless it shows the metrics alone, then <paramref name="levels"/>, which its figure is drawn in too.</summary>
    public static IReadOnlyList<ColourSlot> Meter(WidgetConfig config, params IEnumerable<ColourSlot> levels)
        => config is IMeterStyle { Style: MeterStyle.Values } ? [.. levels] : [Graph, .. levels];
}
