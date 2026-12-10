using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>[S-16959] A state's one way out, at the first item's end where an item's action button stands: its words and what it does.</summary>
public sealed record ItemStateAction(string Label, Action Run);

/// <summary>
/// [S-16959] Which state a list is in when it has nothing to list (no radio, the radio off, a failed read, reading, nothing
/// plugged in, no mail): the Status block's kind, the kind's glyph, the sentence that says why, its one way out where it has
/// one (Accounts, the grant page, Retry, Allow, Start a list) and the lines behind the sentence (several sources' problems).
/// </summary>
public sealed record ItemListState(StatusKind Kind, string Glyph, string Sentence, ItemStateAction? Action = null, IReadOnlyList<string>? Details = null);

/// <summary>
/// [S-16959] A list with nothing to show keeps its face and says why inside its first item at every size (WR-41: "Inside
/// first item"; WR-10: "it never swaps its face for a status line alone"; WR-18: no part appears, goes or moves when the card
/// is resized): the list draws its own items as placeholders, the kind's glyph and "--" where a name and a value would stand,
/// no bar (a part it has none of is not drawn), as many as the card reaches, the last cut by its edge (WR-4); the first of
/// them carries the state (<see cref="Carry"/>): its glyph in the caution role for a problem, the sentence as its detail line,
/// the state's action as the button at its end. No row of its own for the reason, anywhere in a list. The item base's lists
/// (<c>ItemList.ShowState</c>), the kit's state panel (<c>KitStatePanel</c>) and the forecast's days all draw by it.
/// </summary>
public static class ItemStateRows
{
    /// <summary>Lines enough for any card: the lay stops at the card's edge, so this only bounds the count it may reach.</summary>
    private const int MostItems = 4096;

    /// <summary>A placeholder item: the kind's glyph, "--" for the name and for the value, nothing else.</summary>
    public static Item Placeholder(string glyph)
    {
        ArgumentNullException.ThrowIfNull(glyph);
        return new Item(string.Empty, MetricRules.Default, new ItemLead(glyph, ColourRole.TextSecondary), End: ItemEnd.Text(MetricRules.Default), Muted: true);
    }

    /// <summary>
    /// [S-16959] <paramref name="first"/> (a placeholder, a forecast's first day) carrying <paramref name="state"/>: the state's
    /// glyph as its lead (the caution role for a problem), the sentence as its detail line, its action's button at its end where
    /// it has one (the button the end's whole block: no bar under it), else the item's own end; the sentence and its details in
    /// its tooltip.
    /// </summary>
    public static Item Carry(Item first, ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(state);
        var role = state.Kind == StatusKind.Problem ? ColourRole.Caution : ColourRole.TextSecondary;
        var details = state.Details is { Count: > 1 } lines ? $"{state.Sentence}\n{string.Join("\n", lines)}" : state.Sentence;
        return first with
        {
            Lead = new ItemLead(state.Glyph, role),
            Subtitle = state.Sentence,
            SubtitleRole = ColourRole.TextSecondary,
            Note = string.Empty,
            End = state.Action is { } action ? ItemEnd.Action(action.Label) : first.End,
            Bar = state.Action is null ? first.Bar : null,
            Tooltip = details,
        };
    }

    /// <summary>
    /// [S-16959] The parts a list in a state leaves out: the user's, but never the detail line, where the reason stands (WR-10:
    /// the face "says why").
    /// </summary>
    public static IReadOnlyCollection<ItemPart> Hidden(IReadOnlyCollection<ItemPart> hidden)
    {
        ArgumentNullException.ThrowIfNull(hidden);
        return [.. hidden.Where(p => p != ItemPart.Subtitle)];
    }

    /// <summary>
    /// [S-16959] The parts a list in a state draws, in order: <paramref name="shown"/> with the detail line put back after the
    /// title where the user left it out (a table's column for the reason), when the kind offers one.
    /// </summary>
    public static IReadOnlyList<ItemPart> Order(IReadOnlyList<ItemPart> shown, IReadOnlyList<ItemPart> offered)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(offered);
        if (shown.Contains(ItemPart.Subtitle) || !offered.Contains(ItemPart.Subtitle))
        {
            return shown;
        }

        var parts = shown.ToList();
        var title = parts.IndexOf(ItemPart.Title);
        parts.Insert(title < 0 ? parts.Count : title + 1, ItemPart.Subtitle);
        return parts;
    }

    /// <summary>
    /// The items of <paramref name="state"/> in a card that reaches <paramref name="reach"/> (at least one): the first a
    /// placeholder carrying the state, the rest plain placeholders.
    /// </summary>
    public static IReadOnlyList<Item> Rows(ItemListState state, int reach)
    {
        ArgumentNullException.ThrowIfNull(state);
        var placeholder = Placeholder(state.Glyph);
        var rows = new Item[Math.Max(1, reach)];
        rows[0] = Carry(placeholder, state);
        for (var i = 1; i < rows.Length; i++)
        {
            rows[i] = placeholder;
        }

        return rows;
    }

    /// <summary>[S-12835] The plain placeholders of a list's face with nothing to say (the card's own Set up line says it).</summary>
    public static IReadOnlyList<Item> Plain(string glyph, int reach)
    {
        var placeholder = Placeholder(glyph);
        return [.. Enumerable.Repeat(placeholder, Math.Max(0, reach))];
    }

    /// <summary>How many items a card <paramref name="width"/> × <paramref name="height"/> reaches in <paramref name="style"/> (at least one).</summary>
    public static int Reach(ItemStyle style, double width, double height, int gap, ItemShape shape, ItemCells cells, ItemGrid grid, bool titles = false)
        => Math.Max(1, ItemLayout.Lay(style, MostItems, width, height, gap, shape, cells, grid, 0, titles).Boxes.Count);
}
