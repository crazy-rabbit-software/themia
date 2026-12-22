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

/// <summary>[S-18645] A single-item widget whose item is drawn in one of the item bases: the one shared setting <c>itemBase</c>.</summary>
public interface IItemBase : ITileValue
{
    /// <summary>The base its item is drawn in.</summary>
    ItemBase Base { get; set; }

    /// <summary>The base it draws on now; null for a gauge or a face of its own, whose <see cref="Base"/> is only what a pick starts from.</summary>
    ItemBase? OnBase => Base;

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

    /// <summary>[S-18642] A base's lead slot: the row item's 36, the thin row item's 16, the tile's 28.</summary>
    public static double LeadSide(ItemBase itemBase) => itemBase switch
    {
        ItemBase.Thin => ItemLayout.LeadSide(ItemDensity.Compact),
        ItemBase.Tile => TileLayout.LeadSide,
        _ => ItemLayout.LeadSide(ItemDensity.Regular),
    };

    /// <summary>
    /// [S-18645] A single item's card in <paramref name="itemBase"/> (content decides the size): a row item or a thin one is one
    /// item tall and 220..520 wide, a new one 300, never narrower than its lead, the start of its subtitle
    /// (<paramref name="widestLine"/> up to 96) and its <paramref name="end"/>; [S-18685] the tile is at first its one cell and
    /// scales as one (WR-60), [S-19408] in its shape on both axes and down to its least (WR-90). <paramref name="count"/> such items (a price and
    /// its holding) stand down in a row base, side by side in the tile. [S-19403] <paramref name="whole"/>: the line is held
    /// whole, its title and subtitle (<paramref name="widestLine"/> their room, uncut).
    /// </summary>
    public static WidgetSizing Face(ItemBase itemBase, ItemShape shape, double widestLine, double end, int count = 1, bool whole = false)
    {
        count = Math.Max(1, count);
        if (itemBase == ItemBase.Row)
        {
            return ItemLayout.Face(shape, widestLine, end, count, whole);
        }

        var grid = ItemGrid.Default();
        var (w, h) = Size(itemBase, shape, grid);
        if (itemBase != ItemBase.Thin)
        {
            // [S-18685] WR-60: the tile changes its size, scaled as one (TileLayout.Scale), its natural its tiles at 110 × 100.
            // [S-19408] WR-90: it keeps that shape on both axes, the inset kept, and scales down too to where its smallest text
            // is 9 DIP (WR-14, TileLayout.Least).
            var tiles = new SizeDip(w * count, h);
            var floor = TileLayout.Least;
            var inset = 2 * FamilySpace.Inset;
            var smallest = new SizeDip(Math.Ceiling(((tiles.Width - inset) * floor) + inset), Math.Ceiling(((tiles.Height - inset) * floor) + inset));
            return WidgetSizing.Range(smallest, tiles, tiles).ScalesAsOne().KeepsShape();
        }

        h *= count;

        var lead = shape.Lead ? LeadSide(itemBase) + FamilySpace.GlyphGap : 0;
        var least = Math.Max(ItemLayout.LeastWidth, Math.Ceiling(ItemSliders.Middle(itemBase, shape.Slider, ItemLayout.LineRoom(widestLine, whole)) + lead + FamilySpace.S3 + end + (2 * FamilySpace.Inset)));
        return WidgetSizing.Range(new(least, h), new(Math.Max(ItemLayout.NaturalWidth, least), h), new(Math.Max(ItemLayout.MostWidth, least), h)) with { KeepsHeight = true };
    }

    /// <summary>
    /// [S-18656] A single thin row whose words give way: <see cref="Face"/>'s thin row, its least only its lead and what stands
    /// after the name in the inset, the title (and a line after it) cut by its ellipsis and then gone as the card narrows. A slider
    /// keeps its least travel (<see cref="ItemSliders.Least"/>) and the 12 before the value block (<paramref name="end"/>); with
    /// the name gone the 12 before the controls gives way too (<see cref="BaseStyles.BeforeControls"/>: <paramref name="end"/>
    /// holds them as <see cref="BaseStyles.Beside"/> gives them, that 12 in it), so they stand the glyph gap after the lead.
    /// </summary>
    public static WidgetSizing ThinGivingWay(ItemShape shape, double widestLine, double end)
    {
        var face = Face(ItemBase.Thin, shape, widestLine, end);
        var lead = shape.Lead ? LeadSide(ItemBase.Thin) + FamilySpace.GlyphGap : 0;
        var after = shape.Slider ? ItemSliders.Least + FamilySpace.S3 + end : shape.Controls > 0 ? Math.Max(0, end - FamilySpace.S3) : end;
        return face with { Min = face.Min with { Width = Math.Ceiling(lead + after + (2 * FamilySpace.Inset)) } };
    }
}
