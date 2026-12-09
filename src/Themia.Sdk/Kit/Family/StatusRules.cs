namespace Themia.Sdk.Kit;

/// <summary>[S-6714] The three states a Status says.</summary>
public enum StatusKind
{
    /// <summary>Nothing to show right now: the widget's glyph, tertiary; an action when the widget has one (a standard button).</summary>
    Empty,

    /// <summary>Something went wrong: the caution warning; Try again or Open Accounts as a standard button.</summary>
    Problem,

    /// <summary>The widget waits to be set up: its glyph, tertiary; Set up as the one accent main action ([S-1862]).</summary>
    Setup,
}

/// <summary>[S-6714] How a Status of a kind is drawn: its glyph's role and whether its action is the accent main action.</summary>
public readonly record struct StatusLook(ColourRole Glyph, bool MainAction);

/// <summary>
/// [S-6714] The Status block (empty, problem, set up): one Row where the content's first row would
/// be, under the header, so a list with nothing in it looks like itself with one line and nothing
/// jumps when data arrives. [state glyph 16] 8 [one sentence, Body secondary, ellipsis, its whole
/// text in the tooltip] 12 [its one action]. Tile widgets show their state in the tile instead.
/// <para>
/// [S-17940] The sentence is never dropped: a narrow row cuts it with its ellipsis beside the action (WR-10, WR-18).
/// </para>
/// </summary>
public static class StatusRules
{
    /// <summary>
    /// The least room words are worth drawing in: about twelve characters of Body (a tile's name and state,
    /// <see cref="TileRules"/>; a face's why line, WhyLine).
    /// </summary>
    public const double MinSentence = 96;

    /// <summary>A kind's look.</summary>
    public static StatusLook Look(StatusKind kind) => kind switch
    {
        StatusKind.Problem => new StatusLook(ColourRole.Caution, MainAction: false),
        StatusKind.Setup => new StatusLook(ColourRole.TextTertiary, MainAction: true),
        _ => new StatusLook(ColourRole.TextTertiary, MainAction: false),
    };

    /// <summary>The room the sentence has: the row less the glyph and its gap, and the action and its gap.</summary>
    public static double Room(double width, double actionWidth)
        => width - (FamilyShape.Icon + FamilySpace.GlyphGap) - (actionWidth > 0 ? actionWidth + FamilySpace.ColumnGap : 0);
}
