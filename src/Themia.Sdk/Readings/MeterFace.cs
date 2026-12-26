using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-20958] The steps a meter's texts stand on: the family's, and no other size.</summary>
public enum MeterStep
{
    /// <summary>9/16 semibold: a figure alone in a card 20 wide, where 12 has no room for three digits.</summary>
    Least,
    Caption,
    CaptionStrong,
    Body,
    BodyStrong,
    Title,
    Big,
}

/// <summary>A stretch of a text on one step in one role.</summary>
/// <param name="AtEnd">Whether it stands at the end of the room it is held in, as a figure does: what is free is before it.</param>
/// <param name="AfterName">[S-23960] Whether it stands right after the title bar's name, apart from the rest of its wording, which stands at the bar's end.</param>
public readonly record struct MeterRun(string Text, MeterStep Step, ColourRole Role, bool AtEnd = false, bool AfterName = false);

/// <summary>[S-20958] One thing drawn, where it stands in the body, in whole DIPs.</summary>
/// <param name="Box">Its box; a text's is its ink's width.</param>
public abstract record MeterPart(GraphBox Box);

/// <param name="Runs">Its stretches, on one baseline.</param>
/// <param name="Cut">Whether it may end in an ellipsis: a name alone.</param>
/// <param name="AtEnd">Whether its end is what stands on a line: it is drawn against its box's end.</param>
public sealed record MeterText(GraphBox Box, IReadOnlyList<MeterRun> Runs, bool Cut = false, bool AtEnd = false) : MeterPart(Box);

/// <param name="Radius">Its corners' radius, along the band's middle.</param>
/// <summary>[S-22606] The gauge layout's band, along three edges of its box (<see cref="MeterArches"/>), filled to <paramref name="Share"/> in <paramref name="Role"/>, or (null) in each of its <paramref name="Regions"/> in that one's ([S-22609]).</summary>
public sealed record MeterArch(GraphBox Box, double Share, ColourRole? Role, double Stroke, double Radius, IReadOnlyList<GaugeSegment> Regions) : MeterPart(Box)
{
    /// <summary>[S-22612] It lies straight along its box: the bar style's, not the gauge's.</summary>
    public bool Straight { get; init; }

    /// <summary>[S-22709] A straight one that fills from its foot up.</summary>
    public bool Upright { get; init; }

    /// <summary>[S-22609] Its regions are a scale of colours (the UV index), seen where nothing is filled too; else the track is neutral, only divided.</summary>
    public bool Scale { get; init; }

    /// <summary>[S-23390] The step of a scale that is lit, its share a point on the steps, each in its colour. Null: it is filled up to its share.</summary>
    public int? Held { get; init; }

    /// <summary>[S-22606] What the second of two directions fills after <see cref="Share"/>, in the accent's other step.</summary>
    public double Then { get; init; }
}

/// <summary>[S-20958] What a card draws under its title bar.</summary>
/// <param name="Parts">In reading order.</param>
public sealed record MeterFace(IReadOnlyList<MeterPart> Parts);

/// <summary>[S-20958] The card a face is laid for.</summary>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height, the title bar's with it.</param>
/// <param name="Bar">The title bar's height where it stands; 0 where it gave way or is hidden.</param>
/// <param name="Named">Whether the body may say the name: not where the user hid the title bar.</param>
/// <param name="Edgeless">On a transparent card what is written reaches the edges (WR-127).</param>
/// <param name="Style">Which of the three styles it is laid in ([S-22600]).</param>
/// <param name="Chart">[S-22966] How its graph over time is drawn.</param>
public readonly record struct MeterRoom(double Width, double Height, double Bar, bool Named = true, bool Edgeless = false, MeterStyle Style = MeterStyle.Bars, ChartType Chart = ChartType.Bars);

/// <summary>How wide a text is on a step.</summary>
public delegate double MeterRuler(string text, MeterStep step);

public static class MeterSteps
{
    /// <summary>The family's step.</summary>
    public static TypeStep Of(MeterStep step) => step switch
    {
        MeterStep.Least => FamilyType.Caption with { FontSize = FamilyType.Caption.FontSize * 0.75, SemiBold = true },
        MeterStep.Caption => FamilyType.Caption,
        MeterStep.CaptionStrong => FamilyType.Caption with { SemiBold = true },
        MeterStep.Body => FamilyType.Body,
        MeterStep.BodyStrong => FamilyType.BodyStrong,
        MeterStep.Title => FamilyType.Title,
        _ => FamilyType.Big28,
    };

    /// <summary>The step's line, in whole DIPs.</summary>
    public static double Line(MeterStep step) => Math.Ceiling(Of(step).LineHeight);
}
