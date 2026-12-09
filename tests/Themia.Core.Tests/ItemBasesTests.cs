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

        // [S-18647] The narrow column is the Row list on the narrow column's cells, no arrangement of its own.
        Assert.Equal(ItemStyle.RowList, ItemBases.Style(ItemBase.NarrowColumn));
        Assert.Equal(ItemCells.NarrowColumn, ItemBases.Cells(ItemBase.NarrowColumn));
        Assert.True(ItemCells.NarrowColumn.Narrow);
        Assert.Null(ItemCells.NarrowColumn.AcrossWidth);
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

        // The columns: one size whatever the parts, tall and narrow, whole cells.
        Assert.All(Kinds, shape => Assert.Equal((80.0, 240.0), ItemBases.Size(ItemBase.Column, shape, Grid)));
        Assert.All(Kinds, shape => Assert.Equal((40.0, 240.0), ItemBases.Size(ItemBase.NarrowColumn, shape, Grid)));
        foreach (var itemBase in new[] { ItemBase.Column, ItemBase.NarrowColumn })
        {
            var (w, h) = ItemBases.Size(itemBase, Kinds[0], Grid);
            Assert.Equal((0.0, 0.0), (w % Grid.Pitch, h % Grid.Pitch));
            Assert.True(h >= 3 * w, $"{itemBase} reads as a column, not a tile");
        }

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

    /// <summary>Every box inside the column and none overlapping another.</summary>
    private static void Apart(ColumnSlots slots, double w, double h)
    {
        var boxes = new[] { slots.Lead, slots.End, slots.Title, slots.Subtitle, slots.Bar }.Where(b => b.Width > 0 && b.Height > 0).ToArray();
        Assert.All(boxes, b => Assert.True(b.X >= 0 && b.Y >= 0 && b.Right <= w && b.Bottom <= h, $"{b} inside {w} × {h}"));
        for (var i = 0; i < boxes.Length; i++)
        {
            for (var j = i + 1; j < boxes.Length; j++)
            {
                var (a, b) = (boxes[i], boxes[j]);
                Assert.False(a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom, $"{a} overlaps {b}");
            }
        }
    }

    [Fact]
    public void S18643_the_column_item_stands_the_row_item_upright_its_texts_turned_along_the_column()
    {
        var device = DeviceItems.Shape([]);
        var (w, h) = ColumnLayout.Size(Grid);
        var slots = ColumnLayout.Slots(device, w, h);

        // The lead upright at the top, the value upright at the foot, across the inset.
        Assert.Equal((12.0, 12.0, ColumnLayout.LeadSide), (slots.Lead.X, slots.Lead.Y, slots.Lead.Height));
        Assert.Equal(h - 12, slots.End.Bottom);
        Assert.False(slots.Lead.Turned || slots.End.Turned);

        // The title and the subtitle turned along the run between them, a line's height across; the bar standing beside them.
        Assert.True(slots.Title.Turned && slots.Subtitle.Turned);
        Assert.Equal(FamilyType.Body.LineHeight, slots.Title.Width);
        Assert.Equal(FamilyType.Caption.LineHeight, slots.Subtitle.Width);
        Assert.Equal(slots.Lead.Bottom + ColumnLayout.Gap, slots.Title.Y);
        Assert.Equal(slots.End.Y - ColumnLayout.Gap, slots.Title.Bottom);
        Assert.Equal(ColumnLayout.Run(device, h), slots.Title.Length);
        Assert.Equal((slots.Title.Y, slots.Title.Height), (slots.Bar.Y, slots.Bar.Height));
        Assert.True(slots.Bar.Height > slots.Bar.Width);
        Assert.True(slots.Subtitle.X >= slots.Title.Right && slots.Bar.X >= slots.Subtitle.Right);
        Apart(slots, w, h);

        // The group stands centred on the column's axis.
        Assert.Equal(w / 2, (slots.Title.X + slots.Bar.Right) / 2, 3);

        // A name of about twenty Body letters runs along the run before its ellipsis: far longer than the column is wide.
        Assert.True(slots.Title.Length >= 6 * w / 4);
    }

    [Fact]
    public void S18643_a_part_the_kind_does_not_draw_gives_its_room_to_the_run_the_size_stays()
    {
        var (w, h) = ColumnLayout.Size(Grid);
        var meeting = ItemShape.Of([ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End], [], action: true);
        var contact = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle], []);
        var bare = ItemShape.Of([ItemPart.Title], []);

        // No lead (a meeting): the run starts at the inset; its button at the foot.
        var m = ColumnLayout.Slots(meeting, w, h);
        Assert.Equal(12, m.Title.Y);
        Assert.Equal(0, m.Lead.Height);
        Assert.Equal(FamilyShape.Button, m.End.Height);
        Apart(m, w, h);

        // No value (a contact): the run reaches the inset at the foot.
        var c = ColumnLayout.Slots(contact, w, h);
        Assert.Equal(h - 12, c.Title.Bottom);
        Assert.Equal(0, c.End.Height);
        Apart(c, w, h);

        // A title alone: the whole height less the insets; no subtitle line, no bar, the title on the axis.
        var t = ColumnLayout.Slots(bare, w, h);
        Assert.Equal(h - 24, t.Title.Length);
        Assert.Equal(0, t.Subtitle.Height + t.Bar.Height + t.Lead.Height + t.End.Height);
        Assert.Equal(w / 2, t.Title.X + (t.Title.Width / 2), 3);

        // A note without a subtitle still has the subtitle's line (it rides it, as in the row).
        Assert.True(ColumnLayout.Slots(ItemShape.Of([ItemPart.Title, ItemPart.Note], []), w, h).Subtitle.Height > 0);

        // The size never follows the parts; a squeezed column keeps no negative run.
        Assert.Equal((80.0, 240.0), ColumnLayout.Size(Grid));
        Assert.Equal(0, ColumnLayout.Run(DeviceItems.Shape([]), 60));
        Assert.True(ColumnLayout.Slots(DeviceItems.Shape([]), w, 60).Title.Height >= 0);
    }

    [Fact]
    public void S18647_the_narrow_column_turns_its_title_and_leaves_out_the_sentences()
    {
        var device = DeviceItems.Shape([]);
        Assert.Equal([ItemPart.Subtitle, ItemPart.Note], ItemBases.LeavesOut(ItemBase.NarrowColumn));
        Assert.All(ItemBases.All.Where(b => b != ItemBase.NarrowColumn), b => Assert.Empty(ItemBases.LeavesOut(b)));
        var drawn = ItemBases.Drawn(ItemBase.NarrowColumn, device);
        Assert.False(drawn.Subtitle || drawn.Note);
        Assert.Equal(device, ItemBases.Drawn(ItemBase.Column, device));

        // One size, the column item's height: the two stand side by side.
        Assert.Equal((40.0, 240.0), ItemBases.Size(ItemBase.NarrowColumn, device, Grid));
        Assert.Equal(ColumnLayout.Height, NarrowLayout.Height);
        var face = ItemBases.Face(ItemBase.NarrowColumn, device, 100, 40);
        Assert.Equal(face.Min, face.Max);

        // The lead upright at the top, the title turned along the run, the bar standing beside it, nothing overlapping.
        var (w, h) = NarrowLayout.Size(Grid);
        var up = NarrowLayout.Slots(drawn, w, h, endTurned: false);
        Assert.Equal((4.0, 12.0, 32.0), (up.Lead.X, up.Lead.Y, up.Lead.Width));
        Assert.True(up.Title.Turned);
        Assert.Equal(NarrowLayout.Run(drawn, h), up.Title.Length);
        Assert.Equal(0, up.Subtitle.Width);
        Assert.True(up.Bar.X >= up.Title.Right && up.Bar.Height == up.Title.Height);
        Apart(up, w, h);

        // The value upright at the foot where it fits the column's width, turned along the foot where it does not; the run is the same.
        Assert.True(NarrowLayout.Upright(32));
        Assert.False(NarrowLayout.Upright(33));
        Assert.Equal(h - 12, up.End.Bottom);
        Assert.False(up.End.Turned);
        var turned = NarrowLayout.Slots(drawn, w, h, endTurned: true);
        Assert.True(turned.End.Turned);
        Assert.Equal((NarrowLayout.Foot, h - 12), (turned.End.Length, turned.End.Bottom));
        Assert.Equal(up.Title, turned.Title);
        Apart(turned, w, h);

        // No lead, no value: the title's run takes the whole height less the insets.
        Assert.Equal(h - 24, NarrowLayout.Run(ItemShape.Of([ItemPart.Title], []), h));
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
        Assert.Equal((80.0, 240.0), (column.Natural.Width, column.Natural.Height));

        // Two items (a price and its holding) stand side by side in the column.
        Assert.Equal(160, ItemBases.Face(ItemBase.Column, shape, 100, 40, count: 2).Natural.Width);
    }
}
