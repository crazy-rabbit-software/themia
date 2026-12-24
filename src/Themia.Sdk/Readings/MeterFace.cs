using Themia.Core.Widgets;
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
public readonly record struct MeterRun(string Text, MeterStep Step, ColourRole Role);

/// <summary>[S-20958] One thing drawn, where it stands in the body, in whole DIPs.</summary>
/// <param name="Box">Its box; a text's is its ink's width.</param>
public abstract record MeterPart(GraphBox Box);

/// <param name="Runs">Its stretches, on one baseline.</param>
/// <param name="Cut">Whether it may end in an ellipsis: a program's, a drive's or a connection's name alone.</param>
/// <param name="AtEnd">Whether its end is what stands on a line: it is drawn against its box's end.</param>
public sealed record MeterText(GraphBox Box, IReadOnlyList<MeterRun> Runs, bool Cut = false, bool AtEnd = false) : MeterPart(Box);

/// <param name="Marked">Whether the peak's mark stands on it: it has a legend.</param>
/// <param name="Second">Whether it is the second of two directions: drawn in the accent's other step (<see cref="ColourRole.AccentSecond"/>).</param>
/// <param name="Hanging">Whether it hangs from its top edge: the second of two directions in one graph, under the line both start from.</param>
public sealed record MeterGraph(GraphBox Box, MeterPlot Plot, bool Marked, bool Second = false, bool Hanging = false) : MeterPart(Box);

/// <summary>[S-20963] The dot before a direction's label, in the shade of its graph.</summary>
public sealed record MeterDot(GraphBox Box, bool Second) : MeterPart(Box);

public sealed record MeterTrack(GraphBox Box, double Share, ColourRole Role) : MeterPart(Box);

/// <summary>The hairline between two directions.</summary>
public sealed record MeterRule(GraphBox Box) : MeterPart(Box);

/// <summary>[S-20953] A run of rows, drawn by the cards' one view of them (<see cref="Themia.Sdk.Cards.FactRows"/>); each name in the wording that fits.</summary>
public sealed record MeterLines(GraphBox Box, IReadOnlyList<MeterRow> Rows) : MeterPart(Box);

/// <summary>[S-20958] What a card draws under its title bar.</summary>
/// <param name="Parts">In reading order.</param>
/// <param name="Programs">How many of its programs stand: they are read only while one does.</param>
public sealed record MeterFace(IReadOnlyList<MeterPart> Parts, int Programs);

/// <summary>[S-20958] The card a face is laid for.</summary>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height, the title bar's with it.</param>
/// <param name="Bar">The title bar's height where it stands; 0 where it gave way or is hidden.</param>
/// <param name="Named">Whether the body may say the name: not where the user hid the title bar.</param>
/// <param name="Edgeless">On a transparent card what is written reaches the edges (WR-127).</param>
public readonly record struct MeterRoom(double Width, double Height, double Bar, bool Named = true, bool Edgeless = false);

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
