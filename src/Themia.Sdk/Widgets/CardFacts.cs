using Themia.Sdk.Cards;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21056] One way to say a fact. It stands where <paramref name="Held"/> fits, the widest it can get (another time, another state of the
/// same card), so a reading never changes a card's form; <paramref name="Text"/> is what is drawn.
/// </summary>
public sealed record FactWording(string Text, string Held)
{
    public FactWording(string text)
        : this(text, text)
    {
    }

    /// <summary>The part of <see cref="Text"/> the PC gave (a device's name): the only thing that may be cut; null: nothing.</summary>
    public string? Given { get; init; }

    /// <summary>What is drawn in <paramref name="room"/>, the given part cut where it is longer than the held one; null where the wording has no place.</summary>
    public string? In(double room, Func<string, double> width)
    {
        ArgumentNullException.ThrowIfNull(width);
        if (width(Held) > room)
        {
            return null;
        }

        if (width(Text) <= room)
        {
            return Text;
        }

        if (Given is { Length: > 1 } given && Text.IndexOf(given, StringComparison.Ordinal) is >= 0 and var at)
        {
            for (var left = given.Length - 1; left > 0; left--)
            {
                var cut = Text[..at] + given[..left].TrimEnd() + "\u2026" + Text[(at + given.Length)..];
                if (width(cut) <= room)
                {
                    return cut;
                }
            }
        }

        return null;
    }
}

/// <summary>
/// [S-21042] What a pressed card (a quick toggle, a power button) says beside its name: one fact in as many wordings as it has, and
/// rows for a larger card. No wording is drawn that does not fit whole: a card says nothing rather than "On", "Off", "--" or half a word.
/// </summary>
/// <param name="Words">The fact, the longest wording first, each saying the same shorter; empty: none.</param>
/// <param name="Brief">Which of them is the first a tile or a line's end takes: those before it are the 60 high line's alone.</param>
/// <param name="Said">How many of the first rows the longest wording says already: they stand only where the card shows another.</param>
/// <param name="RowsSay">The first row says what the longest wording adds: over a row the line says the brief one.</param>
public sealed record CardFacts(IReadOnlyList<FactWording> Words, int Brief, IReadOnlyList<FactRow> Rows, int Said = 0, bool RowsSay = false)
{
    /// <summary>Nothing to say: the name stands alone.</summary>
    public static CardFacts None { get; } = new([], 0, []);

    /// <summary>The longest wording's text; empty: none.</summary>
    public string Long => Words.Count > 0 ? Words[0].Text : string.Empty;

    /// <summary>The first wording a tile takes; empty: none.</summary>
    public string Short => Brief < Words.Count ? Words[Brief].Text : string.Empty;

    /// <summary>A sentence for the 60 high line alone: a tile has no room for it, and there is no shorter one.</summary>
    public static CardFacts Only(string text) => new([new(text)], 1, []);

    /// <summary>Fixed words: <paramref name="longText"/> for the 60 high line, <paramref name="brief"/> for a tile too, the longest first; one that is null, or said by the one before, is left out.</summary>
    public static CardFacts Of(string longText, params IReadOnlyList<string?> brief) => Of(new FactWording(longText), [.. brief.OfType<string>().Select(b => new FactWording(b))]);

    /// <summary><see cref="Of(string, IReadOnlyList{string?})"/> with what each wording is held by.</summary>
    public static CardFacts Of(FactWording longText, params IReadOnlyList<FactWording> brief)
    {
        ArgumentNullException.ThrowIfNull(longText);
        ArgumentNullException.ThrowIfNull(brief);
        var same = brief.Count == 0 || brief[0] == longText;
        return new(same && brief.Count > 0 ? brief : [longText, .. brief], same ? 0 : 1, []);
    }
}
