using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16959] Which state an item list is in when it has nothing to list (no radio, the radio off, a failed read, reading,
/// nothing plugged in): the Status block's kind, the kind's glyph and the sentence that says why.
/// </summary>
public sealed record ItemListState(StatusKind Kind, string Glyph, string Sentence);

/// <summary>
/// [S-16959] An item list with nothing to list keeps its face (WR-10: "it never swaps its face for a status line alone"):
/// the state's line is its first item ([S-14260], the Status block's row at the item's one height), and under it the list's
/// own items stand as placeholders, the kind's glyph and "--" where a name and a value would stand, no bar (a part it has
/// none of is not drawn, WR-10's second word), as many as the card reaches, the last cut by its edge (WR-4). A card that
/// reaches one item shows that placeholder with the sentence as its line, so the face stays and says why.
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

    /// <summary>Whether a card that reaches <paramref name="reach"/> items stands the state's line as its first.</summary>
    public static bool Lined(int reach) => reach >= 2;

    /// <summary>
    /// The items of <paramref name="state"/> in a card that reaches <paramref name="reach"/>: with the line, the first is the
    /// line's place (its sentence, drawn by the Status block) and the rest placeholders; with one, that one placeholder with
    /// the sentence as its line (a problem's glyph in the caution role).
    /// </summary>
    public static IReadOnlyList<Item> Rows(ItemListState state, int reach)
    {
        ArgumentNullException.ThrowIfNull(state);
        var placeholder = Placeholder(state.Glyph);
        if (!Lined(reach))
        {
            var role = state.Kind == StatusKind.Problem ? ColourRole.Caution : ColourRole.TextSecondary;
            return [placeholder with { Lead = new ItemLead(state.Glyph, role), Subtitle = state.Sentence, Tooltip = state.Sentence }];
        }

        var rows = new Item[reach];
        rows[0] = new Item(string.Empty, string.Empty, Subtitle: state.Sentence, Tooltip: state.Sentence);
        for (var i = 1; i < reach; i++)
        {
            rows[i] = placeholder;
        }

        return rows;
    }

    /// <summary>How many items a card <paramref name="width"/> × <paramref name="height"/> reaches in <paramref name="style"/> (at least one).</summary>
    public static int Reach(ItemStyle style, double width, double height, int gap, ItemShape shape, ItemCells cells, ItemGrid grid, bool titles = false)
        => Math.Max(1, ItemLayout.Lay(style, MostItems, width, height, gap, shape, cells, grid, 0, titles).Boxes.Count);
}
