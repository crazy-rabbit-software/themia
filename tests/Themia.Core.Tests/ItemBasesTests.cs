using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-18640]..[S-18645] The item bases as code of their own: which arrangement repeats which base, each base's size on the
/// default grid whatever parts a kind draws, and a single item's card in each base.
/// </summary>
public sealed class ItemBasesTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    private static readonly ItemShape[] Kinds =
    [
        DeviceItems.Shape([]),
        ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End], [], action: true),
        ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle], []),
        DeviceItems.Shape([ItemPart.Bar, ItemPart.Subtitle]),
    ];

    [Fact]
    public void S18644_a_list_is_one_base_several_times()
    {
        foreach (var itemBase in ItemBases.All.Where(b => b != ItemBase.NarrowColumn))
        {
            Assert.Equal(itemBase, ItemBases.Of(ItemBases.Style(itemBase)));
            Assert.Equal(ItemCells.Base, ItemBases.Cells(itemBase));
        }

        // [S-18647] The narrow column is the Row list on its own narrow column, no arrangement of its own.
        Assert.Equal(ItemStyle.RowList, ItemBases.Style(ItemBase.NarrowColumn));
        Assert.Equal(ItemBases.NarrowWidth, ItemBases.Cells(ItemBase.NarrowColumn).AcrossWidth);
        Assert.Equal(ItemBase.Column, ItemBases.Of(ItemStyle.RowList));

        // [S-18642] The thin row item is the one-line Compact row; the two-line Dense row is a list density and the table the
        // special case: no base. The grid repeats the tile.
        Assert.Equal(ItemBase.Tile, ItemBases.Of(ItemStyle.Grid));
        Assert.Equal(ItemBase.Thin, ItemBases.Of(ItemStyle.ColumnList));
        Assert.Null(ItemBases.Of(ItemStyle.DenseList));
        Assert.Null(ItemBases.Of(ItemStyle.Table));
        Assert.Equal(ItemBase.Row, ItemBases.All[0]);
    }

    [Fact]
    public void S18641_S18642_S18643_S18647_each_base_has_its_size_in_whole_cells()
    {
        // The rows and the tile: one size whatever the parts.
        Assert.All(Kinds, shape => Assert.Equal(60, ItemBases.Size(ItemBase.Row, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal(30, ItemBases.Size(ItemBase.Thin, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal((110.0, 100.0), ItemBases.Size(ItemBase.Tile, shape, Grid)));

        // The columns: one width, as tall as the parts the kind draws, whole cells.
        Assert.All(Kinds, shape => Assert.Equal(140, ItemBases.Size(ItemBase.Column, shape, Grid).Width));
        Assert.All(Kinds, shape => Assert.Equal(90, ItemBases.Size(ItemBase.NarrowColumn, shape, Grid).Width));
        Assert.All(Kinds, shape => Assert.Equal(0, ItemBases.Size(ItemBase.Column, shape, Grid).Height % Grid.Pitch));

        // The base's size is the size its arrangement lays every item at.
        foreach (var itemBase in ItemBases.All.Where(b => b != ItemBase.Row))
        {
            var shape = ItemBases.Drawn(itemBase, Kinds[0]);
            var (w, h) = ItemBases.Size(itemBase, Kinds[0], Grid);
            var (lw, lh) = ItemLayout.Size(ItemBases.Style(itemBase), shape, ItemBases.Cells(itemBase), Grid);
            Assert.Equal(h, lh);
            Assert.True(lw == 0 || lw == w);
        }
    }

    [Fact]
    public void S18643_the_column_item_is_as_tall_as_its_parts_on_one_axis()
    {
        var device = DeviceItems.Shape([]);
        var meeting = ItemShape.Of([ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End], [], action: true);

        // No empty room at the foot: the parts it draws and the insets, in whole cells (a device 180, a meeting without lead 130).
        Assert.Equal(180, ColumnLayout.Size(device, Grid).Height);
        Assert.Equal(130, ColumnLayout.Size(meeting, Grid).Height);
        Assert.True(ColumnLayout.Natural(device) > ColumnLayout.Natural(device with { Lead = false }));
        Assert.True(ColumnLayout.Natural(device) > ColumnLayout.Natural(device with { Bar = false }));
        Assert.True(ColumnLayout.Size(device, Grid).Height - ColumnLayout.Natural(device) < Grid.Pitch);

        // Top down: the lead, the value's line, the title, the subtitle, the note; the bar at the foot, every box across the inset.
        var (w, h) = ColumnLayout.Size(device, Grid);
        var slots = ColumnLayout.Slots(device, w, h, titleLines: 1);
        Assert.Equal((12.0, 12.0, ColumnLayout.LeadSide), (slots.Lead.X, slots.Lead.Y, slots.Lead.Height));
        Assert.True(slots.End.Y >= slots.Lead.Bottom);
        Assert.True(slots.Title.Y >= slots.End.Bottom);
        Assert.Equal(slots.Title.Bottom, slots.Subtitle.Y);
        Assert.All(new[] { slots.Lead, slots.End, slots.Title, slots.Subtitle, slots.Bar }, b => Assert.Equal((12.0, w - 24), (b.X, b.Width)));
        Assert.Equal(h - 12, slots.Bar.Bottom);
        Assert.True(slots.Bar.Y >= slots.Subtitle.Bottom + ColumnLayout.BarGap);

        // A one-line title leaves the subtitle two lines; a two-line title one. The value and the bar never move with them.
        Assert.Equal(2, slots.SubtitleLines);
        var two = ColumnLayout.Slots(device, w, h, titleLines: 2);
        Assert.Equal(1, two.SubtitleLines);
        Assert.Equal(slots.Title.Bottom + FamilyType.Body.LineHeight, two.Title.Bottom);
        Assert.Equal((slots.End, slots.Bar), (two.End, two.Bar));
        Assert.True(two.Subtitle.Bottom <= two.Bar.Y);

        // The note follows the subtitle's last line.
        var noted = ColumnLayout.Slots(meeting, 140, 130, titleLines: 1, subtitleLines: 1);
        Assert.Equal(noted.Subtitle.Y + FamilyType.Caption.LineHeight, noted.Note.Y);
        Assert.True(ColumnLayout.Slots(meeting, 140, 130, titleLines: 1).Note.Bottom <= 130 - 12);

        // A part the kind does not draw takes no room.
        var bare = ColumnLayout.Slots(ItemShape.Of([ItemPart.Title], []), 140, 100, titleLines: 1);
        Assert.Equal(12, bare.Title.Y);
        Assert.Equal(0, bare.Lead.Height + bare.End.Height + bare.Subtitle.Height + bare.Note.Height + bare.Bar.Height);
    }

    [Fact]
    public void S18647_the_narrow_column_leaves_out_the_sentences_of_a_single_item()
    {
        var device = DeviceItems.Shape([]);
        Assert.Equal([ItemPart.Subtitle, ItemPart.Note], ItemBases.LeavesOut(ItemBase.NarrowColumn));
        Assert.All(ItemBases.All.Where(b => b != ItemBase.NarrowColumn), b => Assert.Empty(ItemBases.LeavesOut(b)));
        var drawn = ItemBases.Drawn(ItemBase.NarrowColumn, device);
        Assert.False(drawn.Subtitle || drawn.Note);
        Assert.Equal(device, ItemBases.Drawn(ItemBase.Column, device));

        // The narrow column's height is the forecast day's stack of the parts it draws: a device 120.
        Assert.Equal((90.0, 120.0), ItemBases.Size(ItemBase.NarrowColumn, device, Grid));
        var face = ItemBases.Face(ItemBase.NarrowColumn, device, 100, 40);
        Assert.Equal(face.Min, face.Max);
    }

    [Fact]
    public void S18646_the_tile_lays_its_parts_from_its_top_left_and_its_bar_along_the_foot()
    {
        var (w, h) = TileLayout.Size(Grid);
        Assert.Equal((110.0, 100.0), (w, h));
        Assert.Equal(100, TileLayout.Natural);
        Assert.Equal(0, w % Grid.Pitch);
        Assert.Equal(0, h % Grid.Pitch);

        var slots = TileLayout.Slots(w, h);

        // The lead at the top left in the inset; the band (the end at its right) as wide as the inset.
        Assert.Equal((12.0, 12.0), (slots.Lead.X, slots.Lead.Y));
        Assert.Equal(w - 24, slots.Band.Width);

        // The title under the band, the subtitle under it, nothing centred: every text from the inset's left.
        Assert.True(slots.Title.Y >= slots.Band.Bottom);
        Assert.Equal(slots.Title.Bottom, slots.Subtitle.Y);
        Assert.All(new[] { slots.Title, slots.Subtitle, slots.Bar }, b => Assert.Equal(12, b.X));

        // The bar along the foot, one inset over it; a taller tile leaves its room over the bar, never moving the texts.
        Assert.Equal(h - 12, slots.Bar.Bottom);
        Assert.True(slots.Bar.Y > slots.Subtitle.Bottom);
        var taller = TileLayout.Slots(w, h + 40);
        Assert.Equal(slots.Subtitle, taller.Subtitle);
        Assert.Equal(h + 40 - 12, taller.Bar.Bottom);

        // Squeezed under its natural, the bar keeps its place under the texts.
        Assert.True(TileLayout.Slots(w, 40).Bar.Y > slots.Subtitle.Bottom);
    }

    [Fact]
    public void S18646_a_tile_name_takes_the_subtitle_line_where_there_is_none_and_the_value_its_room()
    {
        var slots = TileLayout.Slots(110, 100);

        // Without a subtitle the title has two lines: its own, the subtitle's and the gap over the bar hold them, the bar untouched.
        Assert.Equal(1, TileLayout.TitleLines(subtitle: true));
        Assert.Equal(2, TileLayout.TitleLines(subtitle: false));
        Assert.Equal(slots.Title.Y, slots.Texts.Y);
        Assert.True(slots.Texts.Height >= 2 * Themia.Sdk.Kit.FamilyType.Body.LineHeight);
        Assert.True(slots.Texts.Bottom <= slots.Bar.Y);

        // The end's room in the band: right of the lead's slot and its gap, or the whole band without a lead.
        Assert.Equal(110 - 24 - 28 - 8, TileLayout.EndRoom(110, lead: true));
        Assert.Equal(110 - 24, TileLayout.EndRoom(110, lead: false));
        Assert.Equal(0, TileLayout.EndRoom(10, lead: true));
    }

    [Fact]
    public void S18645_a_single_item_card_is_its_base_size()
    {
        var shape = DeviceItems.Shape([]);
        var row = ItemBases.Face(ItemBase.Row, shape, 100, 40);
        Assert.Equal(ItemLayout.Face(shape, 100, 40), row);

        var thin = ItemBases.Face(ItemBase.Thin, shape, 100, 40);
        Assert.Equal((30.0, 30.0, 30.0), (thin.Min.Height, thin.Natural.Height, thin.Max.Height));
        Assert.Equal(row.Natural.Width, thin.Natural.Width);
        Assert.True(thin.KeepsHeight);

        var column = ItemBases.Face(ItemBase.Column, shape, 100, 40);
        Assert.Equal(column.Min, column.Max);
        Assert.Equal((140.0, 180.0), (column.Natural.Width, column.Natural.Height));

        // Two items (a price and its holding) stand side by side in the column.
        Assert.Equal(280, ItemBases.Face(ItemBase.Column, shape, 100, 40, count: 2).Natural.Width);
    }
}
