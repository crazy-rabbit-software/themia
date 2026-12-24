using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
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

    /// <summary>[S-22532] The one way to load again after a load that failed, in every widget: "Retry".</summary>
    public static ItemStateAction Retry(Action run) => new(Strings.Get(Strings.Current, Str.Common_Retry), run) { Glyph = Themia.App.Shell.Glyphs.Refresh };
}

/// <summary>
/// WR-44, WR-46, WR-47 (owner, 2026-12-10): the message base's record, what a widget with an error, not set up, or a list with
/// nothing to show (no radio, the radio off, a failed read, reading, nothing plugged in, no mail) says in place of its face. Its
/// tone (<see cref="Kind"/>: a problem in the caution role; set up neutral with the accent action; empty, turned off and loading
/// quiet, no warning look), the sentence, its one action where it has one, and the lines behind the
/// sentence (several sources' problems): with more than one they are its detail line, and the tooltip holds them whole.
/// </summary>
public sealed record ItemListState(StatusKind Kind, string Sentence, ItemStateAction? Action = null, IReadOnlyList<string>? Details = null)
{
    /// <summary>[S-22529] The state's own picture (no network, waiting for the location, paused); null: a failure's warning, else none (<c>MessageRules.Picture</c>).</summary>
    public string? Picture { get; init; }

    /// <summary>[S-22530] The sentence says what went wrong and not with what ("Can't reach the service"): a card without a title bar says its name too.</summary>
    public bool Nameless { get; init; }

    /// <summary>[S-22530] What stands over the sentence on a card that says <paramref name="subject"/> nowhere else (null: its title bar does); null: nothing, the sentence names it.</summary>
    public string? Name(string? subject) => Nameless && !string.IsNullOrWhiteSpace(subject) ? subject.Trim() : null;

    /// <summary>[S-22530] What is read out, every wording on a card that says <paramref name="subject"/> nowhere else (null: its title bar does): the sentence with it first, where it is <see cref="Nameless"/>.</summary>
    public IReadOnlyList<string> Said(Locale locale, string? subject)
        => Name(subject) is { } name && Wordings is [var sentence, ..] all
            ? [Strings.Format(locale, Str.Kit_OwnerProblem, ("name", name), ("reason", sentence)), .. all]
            : Wordings;

    /// <summary>[S-22523] The sentence said shorter, longest first ("No answer", "Failed"), for a card without the room for it.</summary>
    public IReadOnlyList<string> Shorter { get; init; } = [];

    /// <summary>[S-22523] Every wording as a card writes it (<see cref="MessageWriting.OnCard"/>), the sentence first; the tooltip has the sentence as it was given.</summary>
    public IReadOnlyList<string> Wordings
        => [.. new[] { Sentence }.Concat(Shorter).Select(w => MessageWriting.OnCard(w, Strings.Current)).Where(w => w.Length > 0).Distinct(StringComparer.Ordinal)];

    /// <summary>[S-22532] The one message of a widget that reads and holds nothing yet, whatever it reads: "Loading".</summary>
    public static ItemListState Loading() => new(StatusKind.Empty, FetchState.Message(FetchStatus.Loading));

    /// <summary>The secondary line under the sentence: the lines behind it where there are several; else none.</summary>
    public string? Detail => Details is { Count: > 1 } lines ? string.Join(" · ", lines) : null;

    /// <summary>The sentence and its lines whole.</summary>
    public string Tooltip => Details is { Count: > 1 } lines ? $"{Sentence}\n{string.Join("\n", lines)}" : Sentence;
}
