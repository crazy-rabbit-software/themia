using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18640] The item bases (owner, 2026-12-09: "a base for me should be just the basic layout of an individual item designed in
/// a way that individual components can be used or left out but that it still looks very similar"; "also as an item base add
/// column item which is aranged in column form. also add a thinner version of the "row item/normal item""): one item's layout,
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

    /// <summary>[S-18643] The column item: the same parts stacked in a column, centred across it; 140 × 170.</summary>
    Column = 2,

    /// <summary>[S-18646] The tile: the grid's cell as a Fluent card, the lead top left, the end top right, the texts under, the bar along the foot; 110 × 100.</summary>
    Tile = 3,
}

/// <summary>[S-18645] A single-item widget whose item is drawn in one of the item bases: the one shared setting <c>itemBase</c>.</summary>
public interface IItemBase
{
    /// <summary>The base its item is drawn in.</summary>
    ItemBase Base { get; set; }

    /// <summary>Whether the base is the user's to choose now (a look that draws its own face, a graph, keeps the row item).</summary>
    bool OffersBase => true;
}

/// <summary>
/// [S-18640]..[S-18644] What each item base is, in one place: the arrangement of the item base's machinery that draws it
/// (the WinUI <c>ItemView</c>'s face), its size on a grid and a single item's sizing. Pure.
/// </summary>
public static class ItemBases
{
    /// <summary>Every item base, the row item first (the default).</summary>
    public static IReadOnlyList<ItemBase> All { get; } = [ItemBase.Row, ItemBase.Thin, ItemBase.Column, ItemBase.Tile];

    /// <summary>
    /// [S-18644] The arrangement whose items are this base: the row item's is the List, the thin row item's the Column list (its
    /// one-line rows down), the column item's the Row list (its columns side by side), the tile's the Grid.
    /// </summary>
    public static ItemStyle Style(ItemBase itemBase) => itemBase switch
    {
        ItemBase.Thin => ItemStyle.ColumnList,
        ItemBase.Column => ItemStyle.RowList,
        ItemBase.Tile => ItemStyle.Grid,
        _ => ItemStyle.List,
    };

    /// <summary>
    /// [S-18644] The base an arrangement repeats; null for the Dense list (the two-line Dense row: a list density, no base since
    /// the owner's "the thin row should not show the text in two rows", WR-32) and the Table (the special case of WR-26: each part
    /// a column across every row).
    /// </summary>
    public static ItemBase? Of(ItemStyle style) => style switch
    {
        ItemStyle.List => ItemBase.Row,
        ItemStyle.ColumnList => ItemBase.Thin,
        ItemStyle.RowList => ItemBase.Column,
        ItemStyle.Grid => ItemBase.Tile,
        _ => null,
    };

    /// <summary>[S-18640] A base's parts, in the order it lays them: every one is optional.</summary>
    public static IReadOnlyList<ItemPart> Parts(ItemBase itemBase) => itemBase switch
    {
        // The column stacks the note on a line of its own; the rows carry it after the subtitle on its line.
        ItemBase.Column => [ItemPart.Title, ItemPart.Lead, ItemPart.End, ItemPart.Bar, ItemPart.Subtitle, ItemPart.Note],
        _ => [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End, ItemPart.Bar],
    };

    /// <summary>
    /// [S-18641]..[S-18643] [S-18646] A base's natural box for <paramref name="shape"/>'s parts, in DIPs: a row's width is its card's (300 a
    /// new one), its height the row's (60, 30); the column item is the base's one column (140 × 170, WR-19), the tile 110 × 100.
    /// </summary>
    public static (double Width, double Height) Natural(ItemBase itemBase, ItemShape shape) => itemBase switch
    {
        ItemBase.Thin => (ItemLayout.NaturalWidth, ItemLayout.CompactNatural(shape)),
        ItemBase.Column => (ItemLayout.ColumnWidth, ItemLayout.ColumnOne),
        ItemBase.Tile => (TileLayout.Width, TileLayout.Natural),
        _ => (ItemLayout.NaturalWidth, ItemLayout.ListNatural(shape)),
    };

    /// <summary>[S-18644] A base's box on <paramref name="grid"/>: its natural in whole cells.</summary>
    public static (double Width, double Height) Size(ItemBase itemBase, ItemShape shape, ItemGrid grid)
    {
        var (w, h) = Natural(itemBase, shape);
        return (ItemSize.Optimal(w, grid), ItemSize.Optimal(h, grid));
    }

    /// <summary>[S-18642] A base's lead slot: the row item's 36, the thin row item's 16, the column item's 32, the tile's 28.</summary>
    public static double LeadSide(ItemBase itemBase) => itemBase switch
    {
        ItemBase.Thin => ItemLayout.LeadSide(ItemDensity.Compact),
        ItemBase.Column => FamilyShape.IconLarge,
        ItemBase.Tile => TileLayout.LeadSide,
        _ => ItemLayout.LeadSide(ItemDensity.Regular),
    };

    /// <summary>
    /// [S-18645] A single item's card in <paramref name="itemBase"/> (content decides the size): a row item or a thin one is one
    /// item tall and 220..520 wide, a new one 300, never narrower than its lead, the start of its subtitle
    /// (<paramref name="widestLine"/> up to 96) and its <paramref name="end"/>; the column item and the tile are their one cell, the card
    /// neither wider nor taller (WR-19: one size for every single item of the base). <paramref name="count"/> such items (a
    /// price and its holding) stand down in a row base, side by side in the column item's and the tile's.
    /// </summary>
    public static WidgetSizing Face(ItemBase itemBase, ItemShape shape, double widestLine, double end, int count = 1)
    {
        count = Math.Max(1, count);
        if (itemBase == ItemBase.Row)
        {
            return ItemLayout.Face(shape, widestLine, end, count);
        }

        var grid = ItemGrid.Default();
        var (w, h) = Size(itemBase, shape, grid);
        if (itemBase != ItemBase.Thin)
        {
            return WidgetSizing.Fixed(new(w * count, h)) with { KeepsHeight = true, KeepsWidth = true };
        }

        h *= count;

        var lead = shape.Lead ? LeadSide(itemBase) + FamilySpace.GlyphGap : 0;
        var least = Math.Max(ItemLayout.LeastWidth, Math.Ceiling(Math.Min(widestLine, FamilySpace.ColumnGap * 8) + lead + FamilySpace.S3 + end + (2 * FamilySpace.Inset)));
        return WidgetSizing.Range(new(least, h), new(Math.Max(ItemLayout.NaturalWidth, least), h), new(Math.Max(ItemLayout.MostWidth, least), h)) with { KeepsHeight = true };
    }
}
