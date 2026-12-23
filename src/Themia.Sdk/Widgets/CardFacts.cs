using Themia.Sdk.Cards;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21042] What a pressed card (a quick toggle, a power button) says beside its name: a short fact for a tile, a long one for a line,
/// rows for a larger card. Empty texts are not drawn: a card says nothing rather than "On", "Off" or "--".
/// </summary>
/// <param name="Said">How many of the first rows the long fact says already: they stand only where the card shows the short one.</param>
/// <param name="RowsSay">The first row says what the long fact adds to the short one: over a row the line says the short one.</param>
public sealed record CardFacts(string Short, string Long, IReadOnlyList<FactRow> Rows, int Said = 0, bool RowsSay = false)
{
    /// <summary>Nothing to say: the name stands alone.</summary>
    public static CardFacts None { get; } = new(string.Empty, string.Empty, []);

    /// <summary>The same words, short and long, and no rows.</summary>
    public static CardFacts Of(string text) => new(text, text, []);

    /// <summary>A long text alone: a tile has no room for it, and there is no shorter one.</summary>
    public static CardFacts Only(string text) => new(string.Empty, text, []);

    public static CardFacts Of(string shortText, string longText) => new(shortText, longText, []);
}
