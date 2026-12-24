using Themia.Sdk.Kit;

// The message base's record keeps the namespace its users read it from (files moved keep theirs).
namespace Themia.Sdk.Items;

/// <summary>WR-44: a message's one action (Accounts, Set up, Retry, Open settings, Allow, Start a list): its words and what it does.</summary>
public sealed record ItemStateAction(string Label, Action Run)
{
    /// <summary>[S-22526] The same in fewer words, for a card too narrow for <see cref="Label"/>; null: none.</summary>
    public string? Shorter { get; init; }

    /// <summary>[S-22526] What a button with no room for words shows; null: the action waits for the room of its words.</summary>
    public string? Glyph { get; init; }
}

/// <summary>
/// WR-44, WR-46, WR-47 (owner, 2026-12-10): the message base's record, what a widget with an error, not set up, or a list with
/// nothing to show (no radio, the radio off, a failed read, reading, nothing plugged in, no mail) says in place of its face. Its
/// tone (<see cref="Kind"/>: a problem in the caution role; set up neutral with the accent action; empty, turned off and loading
/// quiet, no warning look), the kind's own glyph, the sentence, its one action where it has one, and the lines behind the
/// sentence (several sources' problems): with more than one they are its detail line, and the tooltip holds them whole.
/// </summary>
public sealed record ItemListState(StatusKind Kind, string Glyph, string Sentence, ItemStateAction? Action = null, IReadOnlyList<string>? Details = null)
{
    /// <summary>[S-22523] The sentence said shorter, longest first ("No answer", "Failed"), for a card without the room for it.</summary>
    public IReadOnlyList<string> Shorter { get; init; } = [];

    /// <summary>[S-22523] Every wording, the sentence first, each on one line of its own (a sentence's line break is a space).</summary>
    public IReadOnlyList<string> Wordings
        => [.. new[] { Sentence }.Concat(Shorter).Select(w => string.Join(' ', w.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).Where(w => w.Length > 0).Distinct(StringComparer.Ordinal)];

    /// <summary>The secondary line under the sentence: the lines behind it where there are several; else none.</summary>
    public string? Detail => Details is { Count: > 1 } lines ? string.Join(" · ", lines) : null;

    /// <summary>The sentence and its lines whole.</summary>
    public string Tooltip => Details is { Count: > 1 } lines ? $"{Sentence}\n{string.Join("\n", lines)}" : Sentence;
}
