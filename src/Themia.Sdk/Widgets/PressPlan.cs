using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21050] The three steps a pressed card writes in.</summary>
public enum PressStep
{
    Caption,
    CaptionStrong,
    Body,
}

/// <summary>[S-21050] A text of a pressed card: its words, step and place. <paramref name="Lines"/> 2: broken between two words.</summary>
/// <param name="Whole">Whether its words fit the box; else they end in an ellipsis.</param>
public sealed record PressText(string Text, PressStep Step, GraphBox Box, bool Centred = false, bool Whole = true, int Lines = 1);

/// <summary>[S-21050] The names a pressed card has, longest first: which one is drawn is measured.</summary>
/// <param name="Name">On a line.</param>
/// <param name="Tile">In a tile, where it is another ("Display off"); null: <paramref name="Name"/>.</param>
/// <param name="Small">Where neither fits ("Quiet"); null: none, the glyph then stands alone.</param>
public sealed record PressNames(string Name, string? Tile = null, string? Small = null)
{
    /// <summary>[S-21064] What a tile says under its name in place of the short fact (armed: "to shut down").</summary>
    public string? TileFact { get; init; }
}

/// <summary>[S-21050] What a pressed card holds, for its layout.</summary>
/// <param name="Disc">The glyph stands in a round button (a toggle), not bare (a power button).</param>
/// <param name="WordFirst">[S-21061] A box too low for glyph and name says the name (a power button at rest) rather than the glyph.</param>
/// <param name="Runs">[S-21065] A line runs out at its foot (an armed power button).</param>
public sealed record PressCard(PressNames Names, CardFacts Facts, bool Disc, bool WordFirst = false, bool Runs = false);

/// <summary>[S-21050] What a pressed card's layout asks of the text: how wide a text is on a step, and its line's height.</summary>
/// <param name="Bare">The card is Transparent: nothing keeps an inset ([S-20055]).</param>
public sealed record PressMeasures(Func<string, PressStep, double> Width, bool Bare = false)
{
    public double Inset => CardForms.Side(Bare);

    /// <summary>The Caption line's height at the user's text size.</summary>
    public static double Caption => Math.Ceiling(FamilyType.Caption.LineHeight);

    /// <summary>The Body line's height at the user's text size.</summary>
    public static double Body => Math.Ceiling(FamilyType.Body.LineHeight);

    /// <summary>The first of <paramref name="names"/> that fits <paramref name="room"/> whole on <paramref name="step"/>.</summary>
    public string? First(PressStep step, double room, params ReadOnlySpan<string?> names)
    {
        foreach (var name in names)
        {
            if (name is { Length: > 0 } && Width(name, step) <= room)
            {
                return name;
            }
        }

        return null;
    }
}

/// <summary>[S-21050] Where everything on a pressed card stands. A part that is null is not drawn.</summary>
public sealed record PressPlan
{
    /// <summary>The glyph's box: the round button's, or for a bare glyph the box it is centred in.</summary>
    public GraphBox? Mark { get; init; }

    /// <summary>The round button fills the whole card, in its corners.</summary>
    public bool Fills { get; init; }

    public PressText? Name { get; init; }

    public PressText? Fact { get; init; }

    /// <summary>Windows' own switch (the Switch style).</summary>
    public GraphBox? Switch { get; init; }

    /// <summary>The warning sign beside the switch after a refusal.</summary>
    public GraphBox? Warning { get; init; }

    /// <summary>The rows' box, the card's (or a half's) whole width: they keep their own sides. Its rows are <see cref="RowsShown"/>.</summary>
    public GraphBox? Rows { get; init; }

    public IReadOnlyList<FactRow> RowsShown { get; init; } = [];

    /// <summary>[S-21065] The line that runs out.</summary>
    public GraphBox? Run { get; init; }
}
