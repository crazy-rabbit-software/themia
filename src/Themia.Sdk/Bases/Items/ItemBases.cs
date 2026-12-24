using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18640] The item bases (owner, 2026-12-09: "a base for me should be just the basic layout of an individual item designed in
/// a way that individual components can be used or left out but that it still looks very similar"; "also add a thinner version
/// of the "row item/normal item""; the column items gone, WR-40: "remove the column design"): one item's layout,
/// its parts (<see cref="Item"/>'s lead, title, subtitle, end, bar, note) each drawn or left out. A list is one base several
/// times (WR-26); the base is what a single-item widget draws alone and what each of its list's items draws.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ItemBase>))]
public enum ItemBase
{
    /// <summary>[S-18641] The row item, the normal item: lead, title over subtitle, the value block at the end; 60 tall.</summary>
    Row = 0,

    /// <summary>[S-18642] The thin row item: the row item on one line (the Compact row), a 16 lead, the subtitle after the title; 30 tall.</summary>
    Thin = 1,

    /// <summary>[S-18646] The tile: the grid's cell as a Fluent card, the lead top left, the end top right, the texts under, the bar along the foot; 110 × 100.</summary>
    Tile = 3,
}

/// <summary>
/// [S-18640]..[S-18644] What each item base is, in one place: the arrangement of the item base's machinery that draws it
/// (the WinUI <c>ItemView</c>'s face) and its size on a grid. Pure.
/// </summary>
public static class ItemBases
{
    /// <summary>Every item base, the row item first (the default).</summary>
    public static IReadOnlyList<ItemBase> All { get; } = [ItemBase.Row, ItemBase.Thin, ItemBase.Tile];

    /// <summary>
    /// [S-18644] The arrangement whose items are this base: the row item's is the List, the thin row item's the Column list (its
    /// one-line rows down), the tile's the Grid.
    /// </summary>
    public static ItemStyle Style(ItemBase itemBase) => itemBase switch
    {
        ItemBase.Thin => ItemStyle.ColumnList,
        ItemBase.Tile => ItemStyle.Grid,
        _ => ItemStyle.List,
    };

    /// <summary>
    /// [S-18644] The base an arrangement repeats; null for the Dense list (the two-line Dense row: a list density, no base since
    /// the owner's "the thin row should not show the text in two rows", WR-32), the Table (the special case of WR-26: each part
    /// a column across every row) and the Row list (a kind's own columns, the forecast's days; no base since the owner's "remove
    /// the column design", WR-40).
    /// </summary>
    public static ItemBase? Of(ItemStyle style) => style switch
    {
        ItemStyle.List => ItemBase.Row,
        ItemStyle.ColumnList => ItemBase.Thin,
        ItemStyle.Grid => ItemBase.Tile,
        _ => null,
    };

    /// <summary>
    /// [S-18641] [S-18642] [S-18646] A base's natural box for <paramref name="shape"/>'s parts, in DIPs: a row's width is its
    /// card's (300 a new one), its height the row's (60, 30); the tile 110 × 100 whatever the parts.
    /// </summary>
    public static (double Width, double Height) Natural(ItemBase itemBase, ItemShape shape) => itemBase switch
    {
        ItemBase.Thin => (ItemLayout.NaturalWidth, ItemLayout.CompactNatural(shape)),
        ItemBase.Tile => (TileLayout.Width, TileLayout.Natural),
        _ => (ItemLayout.NaturalWidth, ItemLayout.ListNatural(shape)),
    };

    /// <summary>
    /// [S-18644] A base's box on <paramref name="grid"/>: its natural in whole cells.
    /// </summary>
    public static (double Width, double Height) Size(ItemBase itemBase, ItemShape shape, ItemGrid grid)
    {
        var (w, h) = Natural(itemBase, shape);
        return (ItemSize.Optimal(w, grid), ItemSize.Optimal(h, grid));
    }
}
