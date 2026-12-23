using Themia.Core.Model;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-16630]..[S-16637] [S-16940]..[S-16956] The item base: a drive mapped onto its item (its figures, or no reading and why), the
/// items' one size in every arrangement, how a list of them is laid (down, across, in a grid, in a table under its titles),
/// touching or, Transparent, a block apart, scrolled to by whole lines, the last cut by the card's edge; the table's aligned columns
/// and the parts' order.
/// </summary>
public sealed class ItemBaseTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly ItemGrid Grid = ItemGrid.Default();

    /// <summary>A device item with its bar under the row: the base's measures of a bar under (the meetings', the forecast's).</summary>
    private static readonly ItemShape BarUnder = ItemShape.Device with { BarAt = ItemBarAt.Under, Even = false };

    private static ItemLay Lay(ItemStyle style, int count, double width, double height, WidgetGround ground = WidgetGround.Card, ItemShape? shape = null, ItemCells? cells = null, int first = 0, bool titles = false)
        => ItemLayout.Lay(style, count, width, height, ground, shape ?? BarUnder, cells ?? ItemCells.Base, Grid, first, titles);

    [Fact]
    public void S16632_a_drive_is_an_item_with_its_name_share_line_and_bar()
    {
        var item = DeviceItems.Drive(Locale.En, new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb));

        Assert.Equal(("C:\\", "System (C:)", "55", "%", "419 GB free of 931 GB"), (item.Id, item.Title, item.End!.Value, item.End.Unit, item.Subtitle));
        Assert.False(item.Absent);
        Assert.Equal(ColourRole.Accent, item.Bar!.Role);
        Assert.InRange(item.Bar.To, 0.54, 0.56);
        Assert.Equal("C:\\", item.Lead!.Drive!.Root);
    }

    [Fact]
    public void S16670_S16632_a_drive_without_figures_has_no_percentage_and_no_bar_and_says_why()
    {
        // Owner, 2026-11-23: "if elements are not shown like the battery percentage for example, it should also not show
        // them in the design, not just grey them out."
        var stick = DeviceItems.Drive(Locale.En, new DriveEntry("E:\\", VolumeKind.Removable, DriveState.NoMedia));
        Assert.True(stick.Absent);
        Assert.Equal(((ItemEnd?)null, (ItemBar?)null), (stick.End, stick.Bar));
        Assert.False(stick.Has(ItemPart.Bar));
    }

    [Fact]
    public void S16631_a_network_drive_not_connected_has_no_bar()
    {
        // WR-50, owner, 2026-12-10, asked whether a network drive not connected keeps its empty bar: "No bar".
        var share = DeviceItems.Drive(Locale.En, new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: "\\\\nas\\media"));
        Assert.True(share.Absent);
        Assert.Equal(((ItemEnd?)null, "Disconnected network drive", (ItemBar?)null), (share.End, share.Subtitle, share.Bar));
        Assert.False(share.Has(ItemPart.Bar));

        var pending = DeviceItems.Drive(Locale.En, new DriveEntry("Y:\\", VolumeKind.Network, DriveState.Pending));
        Assert.Equal(((ItemEnd?)null, "Connecting…", (ItemBar?)null), (pending.End, pending.Subtitle, pending.Bar));
        Assert.False(pending.Has(ItemPart.Bar));
    }

    [Fact]
    public void S16632_a_full_drive_is_critical()
    {
        var full = DeviceItems.Drive(Locale.En, new DriveEntry("D:\\", VolumeKind.Fixed, DriveState.Ready, "Games", "NTFS", 100 * Gb, 5 * Gb));
        Assert.Equal(ColourRole.Critical, full.Bar!.Role);
    }

    [Fact]
    public void S16632_a_battery_is_critical_at_its_low_and_never_cautious_for_being_full()
    {
        Assert.Equal(ColourRole.Critical, DeviceItems.BatteryRole(20, 20));
        Assert.Equal(ColourRole.Accent, DeviceItems.BatteryRole(21, 20));
        Assert.Equal(ColourRole.Accent, DeviceItems.BatteryRole(100, 20));
    }

    [Fact]
    public void S16633_a_list_item_is_its_row_and_its_bar_with_the_inset_under_it_in_whole_cells()
    {
        // Owner, 2026-11-23: "there is no proper spacing between the bottom border and the progress bar".
        Assert.Equal(12 + 36 + 12 + 4 + 12, ItemLayout.ListNatural(BarUnder));
        Assert.Equal((240.0, 80.0), ItemLayout.Size(ItemStyle.List, BarUnder, ItemCells.Base, Grid));
    }

    [Fact]
    public void S16946_a_part_left_out_takes_no_room_the_items_close_up()
    {
        // No bar: the inset, the lead's line, the inset.
        var noBar = ItemShape.Of(DeviceItems.Parts, [ItemPart.Bar], reading: true);
        Assert.False(noBar.Bar);
        Assert.Equal(60, ItemLayout.Size(ItemStyle.List, noBar, ItemCells.Base, Grid).Height);

        // Neither a lead nor a reading: the title over its subtitle; an action's button never under its 28.
        var mail = ItemShape.Of([ItemPart.Title, ItemPart.Subtitle, ItemPart.End], []);
        Assert.Equal(12 + 20 + 16 + 12, ItemLayout.ListNatural(mail));
        var meeting = ItemShape.Of([ItemPart.Title, ItemPart.End], [], action: true);
        Assert.Equal(12 + 28 + 12, ItemLayout.ListNatural(meeting));

        // [S-17331] [S-18642] A compact row is the family's row of one line, a subtitle on its line, and no bar (WR-42).
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, ItemShape.Of([ItemPart.Title], []), ItemCells.Base, Grid).Height);
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, ItemShape.Of([ItemPart.Title, ItemPart.Subtitle], []), ItemCells.Base, Grid).Height);
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, BarUnder, ItemCells.Base, Grid).Height);
    }

    [Fact]
    public void S16633_items_stand_down_from_the_top_edge_touching_the_last_cut()
    {
        var lay = Lay(ItemStyle.List, 5, 300, 200);

        Assert.False(lay.Across);
        Assert.Equal(new ItemPlace[] { new(0, 0, 0, 300, 80), new(1, 0, 80, 300, 80), new(2, 0, 160, 300, 80) }, lay.Boxes);
    }

    [Fact]
    public void S20054_items_stand_one_block_apart_on_a_transparent_widget_and_touch_on_its_card()
    {
        Assert.Equal(new[] { 0.0, 90.0, 180.0 }, Lay(ItemStyle.List, 3, 300, 400, WidgetGround.Transparent).Boxes.Select(s => s.Y));
        Assert.All(Lay(ItemStyle.List, 3, 300, 400, WidgetGround.Transparent).Boxes, s => Assert.Equal(80, s.Height));
        Assert.Equal(new[] { 0.0, 80.0, 160.0 }, Lay(ItemStyle.List, 3, 300, 400).Boxes.Select(s => s.Y));

        foreach (var style in Enum.GetValues<ItemStyle>())
        {
            Assert.False(ItemLayout.Apart(style, WidgetGround.Card));
            Assert.Equal(style != ItemStyle.Table, ItemLayout.Apart(style, WidgetGround.Transparent));
            Assert.Equal(style == ItemStyle.Table ? 0 : Grid.Pitch, ItemLayout.GapOf(style, WidgetGround.Transparent, Grid));
            Assert.Equal(0, ItemLayout.GapOf(style, WidgetGround.Card, Grid));
        }
    }

    [Fact]
    public void S16633_a_card_one_item_tall_and_wide_lays_list_items_across_the_last_cut_by_its_right_edge()
    {
        var lay = Lay(ItemStyle.List, 3, 600, 100);
        Assert.True(lay.Across);
        Assert.Equal(new ItemPlace[] { new(0, 0, 0, 240, 80), new(1, 240, 0, 240, 80), new(2, 480, 0, 240, 80) }, lay.Boxes);
        Assert.Equal(new[] { 0.0, 250.0, 500.0 }, Lay(ItemStyle.List, 3, 600, 100, WidgetGround.Transparent).Boxes.Select(s => s.X));

        // One item, or a card too narrow for two, or tall enough for two: down.
        Assert.False(Lay(ItemStyle.List, 1, 600, 100).Across);
        Assert.False(Lay(ItemStyle.List, 3, 470, 100).Across);
        Assert.False(Lay(ItemStyle.List, 3, 600, 170).Across);
    }

    [Fact]
    public void S16633_a_list_shows_one_item_at_least_and_none_past_its_edge()
    {
        Assert.Single(Lay(ItemStyle.List, 4, 300, 40).Boxes);
        Assert.Empty(Lay(ItemStyle.List, 0, 300, 400).Boxes);
        Assert.Equal(2, Lay(ItemStyle.List, 4, 300, 160).Boxes.Count);
    }

    [Fact]
    public void S16942_a_row_list_stands_its_columns_side_by_side_from_the_left_and_top_edges()
    {
        var cells = new ItemCells(AcrossWidth: 56);
        var day = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar, ItemPart.Note], []);
        var lay = Lay(ItemStyle.RowList, 14, 200, 240, shape: day, cells: cells);
        Assert.True(lay.Across);
        Assert.Equal(new[] { 0.0, 60.0, 120.0, 180.0 }, lay.Boxes.Select(b => b.X));
        Assert.All(lay.Boxes, b => Assert.Equal((0.0, 60.0, 190.0), (b.Y, b.Width, b.Height)));

        // The forecast's column: the day, the 32 sky, the high, the standing bar, the low and the rain, 4 apart, the insets.
        Assert.Equal(184, ItemLayout.ColumnNatural(day));

        // No base's columns (the owner's "remove the column design", WR-40): a row list is a kind's own columns, their width its own.
        Assert.Throws<ArgumentException>(() => ItemLayout.Size(ItemStyle.RowList, day, ItemCells.Base, Grid));
    }

    [Fact]
    public void S16944_a_grid_holds_the_whole_columns_its_width_does_the_room_past_them_empty()
    {
        var cells = new ItemCells(CellWidth: 80, CellHeight: 100);
        var lay = Lay(ItemStyle.Grid, 7, 250, 250, cells: cells);
        Assert.Equal((3, 3), (lay.Columns, lay.Lines));
        Assert.Equal(new[] { 0.0, 80.0, 160.0, 0.0, 80.0, 160.0, 0.0 }, lay.Boxes.Select(b => b.X));
        Assert.Equal(new[] { 0.0, 0.0, 0.0, 100.0, 100.0, 100.0, 200.0 }, lay.Boxes.Select(b => b.Y));

        // Transparent, a block between the cards both ways; fewer columns where it takes their room.
        var gapped = Lay(ItemStyle.Grid, 4, 250, 250, WidgetGround.Transparent, cells: cells);
        Assert.Equal(2, gapped.Columns);
        Assert.Equal(new[] { 0.0, 90.0, 0.0, 90.0 }, gapped.Boxes.Select(b => b.X));
        Assert.Equal(new[] { 0.0, 0.0, 110.0, 110.0 }, gapped.Boxes.Select(b => b.Y));
    }

    [Fact]
    public void S16945_a_tables_rows_stand_under_its_column_titles_and_take_no_gap()
    {
        var shape = ItemShape.Of([ItemPart.Title, ItemPart.End], []);
        var lay = Lay(ItemStyle.Table, 5, 300, 120, WidgetGround.Transparent, shape: shape, titles: true);
        Assert.Equal(30, lay.Header);
        Assert.Equal(0, lay.Gap);
        Assert.Equal(new[] { 30.0, 60.0, 90.0 }, lay.Boxes.Select(b => b.Y));
        Assert.Equal(90, lay.Viewport);
    }

    [Fact]
    public void S16939_an_item_a_click_does_nothing_on_stays_at_rest_under_the_pointer()
    {
        // WR-92: no open of the list's own and no card open the click falls through to (sun and moon times, the moon's disc).
        var acts = ItemPointer.Acts(listed: true, opens: false, cardOpens: false);
        Assert.False(acts);
        Assert.Equal(ItemState.Rest, ItemPointer.Under(acts, pressed: false));
        Assert.Equal(ItemState.Rest, ItemPointer.Under(acts, pressed: true));

        // A list in a state: its message is no thing to point at, whatever a click on an item would do.
        Assert.False(ItemPointer.Acts(listed: false, opens: true, cardOpens: true));
    }

    [Fact]
    public void S16939_an_item_lights_and_presses_where_the_list_opens_it_or_the_card_opens_its_source()
    {
        foreach (var (opens, cardOpens) in new[] { (true, false), (false, true), (true, true) })
        {
            var acts = ItemPointer.Acts(listed: true, opens, cardOpens);
            Assert.True(acts);
            Assert.Equal(ItemState.Hover, ItemPointer.Under(acts, pressed: false));
            Assert.Equal(ItemState.Pressed, ItemPointer.Under(acts, pressed: true));
        }
    }

    [Fact]
    public void S20522_a_read_draws_the_item_under_the_pointer_lit_as_it_was()
    {
        // The network adapters read every second: each read had drawn the row at rest under a pointer that never left it.
        Assert.Equal(ItemState.Hover, ItemPointer.Drawn(ItemState.Hover, cursor: false));
        Assert.Equal(ItemState.SelectedHover, ItemPointer.Drawn(ItemState.Hover, cursor: true));
        Assert.Equal(ItemState.Pressed, ItemPointer.Drawn(ItemState.Pressed, cursor: false));
        Assert.Equal(ItemState.Selected, ItemPointer.Drawn(ItemState.Rest, cursor: true));
        Assert.Equal(ItemState.Rest, ItemPointer.Drawn(ItemState.Rest, cursor: false));
    }

    [Theory]
    [InlineData(ItemStyle.List, 60)]
    [InlineData(ItemStyle.ColumnList, 30)]
    public void S20520_in_a_card_taller_than_its_item_only_the_item_is_pointed_at(ItemStyle style, double foot)
    {
        // WR-13, WR-153: a contact in a 300 x 200 card lit all of it, though the person is its top 60.
        var lay = Lay(style, 1, 300, 200, shape: ItemShape.Device);
        Assert.Equal(foot, lay.Foot);
        Assert.True(ItemPointer.On(0, lay.Foot));
        Assert.True(ItemPointer.On(foot - 1, lay.Foot));
        Assert.False(ItemPointer.On(foot, lay.Foot));
        Assert.False(ItemPointer.On(140, lay.Foot));
    }

    [Fact]
    public void S20520_two_items_a_card_lights_as_one_end_at_the_second_and_a_face_that_is_no_item_is_the_whole_card()
    {
        Assert.Equal(120, Lay(ItemStyle.List, 2, 300, 300, shape: ItemShape.Device).Foot);
        Assert.Null(Lay(ItemStyle.List, 0, 300, 200, shape: ItemShape.Device).Foot);
        Assert.True(ItemPointer.On(199, null));
    }

    [Fact]
    public void S16955_a_scrolled_list_starts_at_its_first_line_whole_and_never_past_its_last()
    {
        var shape = ItemShape.Of([ItemPart.Title], []);

        // Ten rows of 30 in 100: the last first line is the one that stands the last row at the foot.
        var lay = Lay(ItemStyle.ColumnList, 10, 300, 100, shape: shape, first: 3);
        Assert.Equal(3, lay.First);
        Assert.Equal((3, 0.0), (lay.Boxes[0].Index, lay.Boxes[0].Y));
        Assert.Equal(7, lay.LastFirst);
        Assert.Equal(7, Lay(ItemStyle.ColumnList, 10, 300, 100, shape: shape, first: 99).First);
        Assert.Equal(0, Lay(ItemStyle.ColumnList, 3, 300, 100, shape: shape, first: 2).First);

        // A wheel notch is a line; a page the whole lines the card shows.
        Assert.Equal((1, 0), ItemScroll.Wheel(0, 0, -120, 10, 30, 100));
        Assert.Equal(3, ItemScroll.Page(30, 100));
    }

    [Fact]
    public void S16976_a_tables_cells_keep_their_widths_the_title_takes_what_the_row_leaves()
    {
        // A folder's details: the file's icon, its name, then size 72, modified 96, type 120, the last on the row's end.
        var columns = ItemTable.Cells(500, lead: true, [72, 96, 120]);
        Assert.Equal(new[] { ItemPart.Lead, ItemPart.Title, ItemPart.Note, ItemPart.Note, ItemPart.Note }, columns.Select(c => c.Part));
        Assert.Equal(new[] { -1, -1, 0, 1, 2 }, columns.Select(c => c.Cell));
        Assert.Equal((0.0, 16.0), (columns[0].X, columns[0].Width));
        Assert.Equal(24, columns[1].X);
        Assert.Equal(500 - 24 - (72 + 96 + 120) - (3 * 12), columns[1].Width);
        Assert.Equal(new[] { 72.0, 96.0, 120.0 }, columns.Skip(2).Select(c => c.Width));
        Assert.Equal(500, columns[^1].Right);
        Assert.Equal(columns[1].Right + 12, columns[2].X);

        // No lead: the title from the row's start; a row narrower than its cells gives the title nothing, the cells keep theirs.
        var bare = ItemTable.Cells(100, lead: false, [72, 96]);
        Assert.Equal((0.0, 0.0), (bare[0].X, bare[0].Width));
        Assert.Equal(new[] { 72.0, 96.0 }, bare.Skip(1).Select(c => c.Width));

        // A part's own column draws no cell.
        Assert.All(ItemTable.Columns([(ItemPart.Title, 40), (ItemPart.End, 52)], 200), c => Assert.Equal(-1, c.Cell));
    }

    [Fact]
    public void S16956_a_tables_columns_line_up_the_bar_takes_what_the_row_leaves()
    {
        // The forecast's row: the sky, the day, the range bar, "low high"; the bar starts and ends at one x on every row.
        var columns = ItemTable.Columns([(ItemPart.Lead, 0), (ItemPart.Title, 40), (ItemPart.Bar, 0), (ItemPart.End, 52)], 276);
        Assert.Equal(new[] { ItemPart.Lead, ItemPart.Title, ItemPart.Bar, ItemPart.End }, columns.Select(c => c.Part));
        Assert.Equal((0.0, 16.0), (columns[0].X, columns[0].Width));
        Assert.Equal(24, columns[1].X);
        Assert.Equal(276, columns[^1].Right);
        Assert.Equal(276 - 16 - 8 - 40 - 52 - 24, columns[2].Width);

        // Never under its floor: the title gives way.
        var narrow = ItemTable.Columns([(ItemPart.Title, 200), (ItemPart.Bar, 0), (ItemPart.End, 52)], 260);
        Assert.Equal(ItemTable.BarFloor(260), narrow[1].Width);
        Assert.Equal(260, narrow[^1].Right);
        Assert.True(narrow[0].Width < 200);

        // The widest text gives way first: a short day's name stays whole beside a long sentence.
        var squeezed = ItemTable.Columns([(ItemPart.Title, 40), (ItemPart.Subtitle, 300), (ItemPart.End, 52)], 260);
        Assert.Equal((40.0, 260.0), (squeezed[0].Width, squeezed[^1].Right));

        // No bar: the title takes what is left, so the end stands on the row's end.
        var plain = ItemTable.Columns([(ItemPart.Title, 50), (ItemPart.End, 40)], 300);
        Assert.Equal((248.0, 300.0), (plain[0].Width, plain[1].Right));
    }

    [Theory]
    [InlineData(2, 3, 2, 3)] // the subject over its own preview: the account
    [InlineData(4, 3, 3, 2)] // the account up over the preview: the subject
    [InlineData(0, 5, 0, 4)]
    [InlineData(5, 0, 4, 0)]
    [InlineData(1, 1, 1, 1)]
    [InlineData(3, 0, 0, 0)] // a detail has no place
    [InlineData(0, 9, 0, 0)]
    public void S20115_a_move_over_a_details_row_is_a_move_between_parts(int from, int to, int partFrom, int partTo)
        => Assert.Equal((partFrom, partTo), ItemOrder.PartMove([true, true, true, false, true, true], from, to));

    [Fact]
    public void S20115_a_detail_on_the_last_row_leaves_the_last_part_last()
        => Assert.Equal((0, 1), ItemOrder.PartMove([true, true, false], 0, 2));

    [Fact]
    public void S16950_the_parts_stand_in_the_users_order_and_never_all_left_out()
    {
        IReadOnlyList<ItemPart> offered = [ItemPart.Lead, ItemPart.Title, ItemPart.End, ItemPart.Bar];
        Assert.Equal([ItemPart.End, ItemPart.Lead, ItemPart.Title, ItemPart.Bar], ItemOrder.Parts(offered, [ItemPart.End, ItemPart.Note]));

        var config = new Parts { PartOrder = [ItemPart.Bar, ItemPart.Title], HiddenParts = [ItemPart.Lead] };
        Assert.Equal([ItemPart.Bar, ItemPart.Title, ItemPart.End], ItemOrder.Shown(offered, config));
        Assert.Equal([ItemPart.Title], ItemOrder.Shown(offered, new Parts { HiddenParts = [.. offered] }));

        var notes = new List<string>();
        Assert.Equal([ItemPart.Bar], ItemOrder.Repaired([ItemPart.Bar, ItemPart.Bar, (ItemPart)42], "x", notes));
        Assert.Equal(2, notes.Count);
    }

    [Fact]
    public void S16634_S16954_a_lists_sizing_is_its_items_with_the_gap_between_in_its_arrangement()
    {
        var plain = ItemLayout.Sizing(ItemStyle.List, 3, BarUnder);
        Assert.Equal((220.0, 80.0), (plain.Min.Width, plain.Min.Height));
        Assert.Equal((300.0, 240.0), (plain.Natural.Width, plain.Natural.Height));
        Assert.Equal(260, ItemLayout.Sizing(ItemStyle.List, 3, BarUnder, ground: WidgetGround.Transparent).Natural.Height);

        var row = ItemLayout.Sizing(ItemStyle.RowList, 3, BarUnder, new ItemCells(AcrossWidth: 56));
        Assert.Equal(row.Min.Height, row.Max.Height);
        Assert.Equal(3 * 60, row.Natural.Width);

        var grid = ItemLayout.Sizing(ItemStyle.Grid, 6, BarUnder);
        Assert.Equal(3 * 110, grid.Natural.Width);

        var table = ItemLayout.Sizing(ItemStyle.Table, 4, ItemShape.Of([ItemPart.Title], []), titles: true, ground: WidgetGround.Transparent);
        Assert.Equal(30 + (4 * 30), table.Natural.Height);
    }

    [Fact]
    public void S16636_a_list_hides_by_id_and_puts_the_users_order_first()
    {
        string[] items = ["a", "b", "c", "d"];
        Assert.Equal(["c", "a", "d"], ItemOrder.Arrange(items, d => d, ["B"], ["c", "x"]));

        // An item not there keeps its place after the shown ones.
        Assert.Equal(["d", "a", "x"], ItemOrder.Reordered(["a", "x", "d"], ["d", "a"]));

        var notes = new List<string>();
        Assert.Equal(["a"], ItemOrder.Repaired(["a", "A", " "], "bluetooth", "hidden", notes));
        Assert.Equal(2, notes.Count);
    }

    [Fact]
    public void S16637_a_single_items_face_is_one_item_and_never_narrower_than_its_line()
    {
        var face = ItemLayout.Face(BarUnder, ItemLayout.WidestLine(["419 GB free of 931 GB"]), ItemLayout.ReadingWidth);
        Assert.Equal((80.0, 80.0, 80.0), (face.Min.Height, face.Natural.Height, face.Max.Height));
        Assert.True(face.Min.Width is >= 220 and <= 260, $"{face.Min.Width}");
        Assert.Equal(300, face.Natural.Width);
        Assert.Equal(face.Min.Width, ItemLayout.Face(BarUnder, 400, ItemLayout.ReadingWidth).Min.Width);
    }

    [Fact]
    public void S17730_a_devices_bar_lies_under_its_value_and_the_item_keeps_its_height()
    {
        // Owner, 2026-12-09: "this text should be centered above the progress bar"; "the progress bar should basically have the
        // width of the height, therfore square".
        var device = DeviceItems.Shape([]);
        Assert.Equal(ItemShape.Device, device);
        Assert.Equal((true, false, ItemBarAt.Value), (device.AtValue, device.Under, device.BarAt));

        // The bar lies in the 36 band under the value's line: no height added, the same item as one without a bar; a
        // compact row its family row.
        Assert.Equal(12 + 36 + 12, ItemLayout.ListNatural(device));
        Assert.Equal(36, ItemLayout.ValueBand);
        Assert.Equal(ItemLayout.ListNatural(DeviceItems.Shape([ItemPart.Bar])), ItemLayout.ListNatural(device));
        Assert.Equal((240.0, 60.0), ItemLayout.Size(ItemStyle.List, device, ItemCells.Base, Grid));
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, device, ItemCells.Base, Grid).Height);
        Assert.Equal(ItemLayout.CompactNatural(DeviceItems.Shape([ItemPart.Bar])), ItemLayout.CompactNatural(device));

        // [S-17740] A card's and a column's bar at the value lies in its value block too: the end's slot holds the line, 8 and
        // the track, 36.
        Assert.Equal(36, ItemLayout.EndSlot(device));
        Assert.Equal(24, ItemLayout.EndSlot(DeviceItems.Shape([ItemPart.Bar])));

        // The list and the face are rows of 60; the bar takes no width of its own (it lies in the value's block).
        Assert.Equal(new[] { 0.0, 60.0, 120.0, 180.0 }, Lay(ItemStyle.List, 5, 300, 200, shape: device).Boxes.Select(b => b.Y));
        var face = ItemLayout.Face(device, 400, ItemLayout.ReadingWidth);
        Assert.Equal((60.0, 60.0), (face.Min.Height, face.Max.Height));
        Assert.Equal(ItemLayout.Face(BarUnder, 400, ItemLayout.ReadingWidth).Min.Width, face.Min.Width);
        Assert.Equal(60, DeviceItems.Sizing(new DeviceList()).Min.Height);

        // A bar left out leaves the same row; the meetings and the forecast keep theirs under.
        Assert.False(DeviceItems.Shape([ItemPart.Bar]).AtValue);
        Assert.Equal(ItemBarAt.Under, ItemShape.Of([ItemPart.Title, ItemPart.End, ItemPart.Bar], [], action: true).BarAt);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(437)]
    public void S17730_an_items_value_is_one_line_over_a_bar_as_wide_as_the_block_is_tall(double width)
    {
        // Owner, 2026-12-09: "16 MB/s <- this text should be centered above the progress bar"; "one line but with the progress
        // bar should basically have the width of the height, therfore square"; "and when no bar is shown it should just align
        // to the right. additionally the unit should be shown in the same font size as the value itself."
        var bar = ItemLayout.EndPlace(width, bar: true);
        var none = ItemLayout.EndPlace(width, bar: false);

        // The block ends one inset from the item's right edge with a bar or without (WR-21), as at its left.
        Assert.Equal(bar.ValueRight, none.ValueRight);
        Assert.Equal(width - 12, bar.ValueRight);
        Assert.Null(none.BarLeft);

        // The value's line, the gap and the track are the 36 band; [S-18680] the bar is 60 wide (WR-55), ending on the inset.
        Assert.Equal(36, ItemLayout.ValueType.LineHeight + ItemLayout.BarGap(ItemDensity.Regular) + FamilyShape.Track);
        Assert.Equal(ItemLayout.ValueBand, ItemLayout.BlockSide(ItemDensity.Regular));
        Assert.Equal((width - 12 - 60, 60.0), (bar.BarLeft!.Value, bar.BarWidth));
        Assert.Equal(bar.ValueRight, bar.BarLeft.Value + bar.BarWidth);

        // [S-17740] A dense or compact row's block is its own line, gap and track, square too: Compact the Body's 20, 4, 4.
        Assert.Equal(24, ItemLayout.BlockSide(ItemDensity.Dense));
        Assert.Equal(48, ItemLayout.EndPlace(width, bar: true, ItemDensity.Compact).BarWidth);
        foreach (var density in new[] { ItemDensity.Regular, ItemDensity.Dense, ItemDensity.Compact })
        {
            Assert.Equal(ItemLayout.ValueTypeOf(density).LineHeight + ItemLayout.BarGap(density) + FamilyShape.Track, ItemLayout.BlockSide(density));
        }

        // The unit stands after its number at the number's size: it widens the line.
        Assert.Equal(ItemLayout.ValueType.FontSize, ItemLayout.UnitType.FontSize);
        Assert.Equal(ItemLayout.ValueType.LineHeight, ItemLayout.UnitType.LineHeight);
        var alone = ItemLayout.ValueWidth(new ReadoutText("31", string.Empty));
        var percent = ItemLayout.ValueWidth(new ReadoutText("31", "%"));
        var rate = ItemLayout.ValueWidth(new ReadoutText("31", "MB/s"));
        Assert.True(alone < percent && percent < rate, $"{alone} < {percent} < {rate}");
    }

    [Fact]
    public void S17740_every_arrangement_draws_the_value_block_at_its_density()
    {
        // A grid's card and a row list's column draw the List item's block; a table's row the Compact row's.
        Assert.Equal(ItemDensity.Regular, ItemLayout.ValueDensity(ItemStyle.Grid));
        Assert.Equal(ItemDensity.Regular, ItemLayout.ValueDensity(ItemStyle.RowList));
        Assert.Equal(ItemDensity.Regular, ItemLayout.ValueDensity(ItemStyle.List));
        Assert.Equal(ItemDensity.Compact, ItemLayout.ValueDensity(ItemStyle.ColumnList));
        Assert.Equal(ItemDensity.Compact, ItemLayout.ValueDensity(ItemStyle.Table));
        Assert.Equal(ItemDensity.Dense, ItemLayout.ValueDensity(ItemStyle.DenseList));
        Assert.Equal(ItemLayout.ValueType, ItemLayout.ValueTypeOf(ItemDensity.Regular));
        Assert.All(new[] { ItemDensity.Regular, ItemDensity.Dense, ItemDensity.Compact }, d => Assert.True(ItemLayout.ValueTypeOf(d).SemiBold));

        // The Compact block (28) stands in the Compact row (28).
        Assert.Equal(FamilyShape.Row1, ItemLayout.BlockSide(ItemDensity.Compact));
    }

    [Theory]
    // [S-18646] The grid's cell is the tile.
    [InlineData(ItemStyle.Grid, 110, 100)]
    public void S17741_a_card_is_one_size_whatever_parts_a_kind_draws(ItemStyle style, double width, double height)
    {
        // Owner, 2026-12-08 (WR-19): "a lot of the widgets that have the same underlying kind have a different size in the
        // preview you just gave me, this should not be." The devices, the adapters, the meetings and the contacts.
        ItemShape[] kinds =
        [
            DeviceItems.Shape([]),
            DeviceItems.AdapterShape([]),
            ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.Bar, ItemPart.End], [], action: true),
            ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End], []),
            ItemShape.Of([ItemPart.Title], []),
            DeviceItems.Shape([ItemPart.Bar, ItemPart.Subtitle]),
        ];
        Assert.All(kinds, shape => Assert.Equal((width, height), ItemLayout.Size(style, shape, ItemCells.Base, Grid)));

        // Whole grid cells, and every part the base has fits in it.
        Assert.Equal(0, height % Grid.Pitch);

        // A kind with its own column or card (the forecast's) keeps its parts' measures.
        var day = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar, ItemPart.Note], []);
        Assert.Equal(190, ItemLayout.Size(ItemStyle.RowList, day, new ItemCells(AcrossWidth: 56), Grid).Height);
        Assert.Equal(100, ItemLayout.Size(ItemStyle.Grid, day, new ItemCells(CellWidth: 80, CellHeight: 96), Grid).Height);
    }

    [Fact]
    public void S17742_a_cards_end_slot_is_as_tall_as_the_tallest_end_its_list_draws()
    {
        // Every card of a line stands its end at one place: a Join button and a time in one slot of 28, a reading with its bar 36.
        var meeting = ItemShape.Of([ItemPart.Title, ItemPart.Subtitle, ItemPart.End], [], action: true);
        Assert.Equal(FamilyShape.Button, ItemLayout.EndSlot(meeting));
        Assert.Equal(FamilyType.Body.LineHeight, ItemLayout.EndSlot(ItemShape.Of([ItemPart.Title, ItemPart.End], [])));
        Assert.Equal(ItemLayout.BlockSide(ItemDensity.Regular), ItemLayout.EndSlot(DeviceItems.Shape([])));
    }

    [Fact]
    public void S17181_a_device_lists_columns_are_one_width()
    {
        // Owner, 2026-11-23: "the columns in the device view should also all get the same width."
        Assert.True(DeviceItems.Shape([]).Even);
        var columns = ItemTable.Columns([(ItemPart.Lead, 0), (ItemPart.Title, 120), (ItemPart.Subtitle, 30), (ItemPart.End, 40), (ItemPart.Bar, 0)], 300, even: true);
        Assert.Equal((0.0, 16.0), (columns[0].X, columns[0].Width));
        Assert.Equal(24, columns[1].X);
        Assert.All(columns.Skip(1).SkipLast(1), c => Assert.Equal(60, c.Width));
        Assert.Equal(300, columns[^1].Right);
        Assert.InRange(columns[^1].Width, 60, 63);

        // Without the lead every column shares the row; one column takes it whole.
        var plain = ItemTable.Columns([(ItemPart.Title, 10), (ItemPart.End, 200)], 212, even: true);
        Assert.Equal((100.0, 112.0, 212.0), (plain[0].Width, plain[1].X, plain[1].Right));

        // A List's end column: the widest end of its items, whole DIPs; none drawn, none held.
        Assert.Equal(57, ItemLayout.EvenEnd([40, 56.2, 12]));
        Assert.Equal(0, ItemLayout.EvenEnd([]));
    }

    private sealed class DeviceList : IItemList
    {
        public ItemStyle Arrangement => ItemStyle.List;

        public bool ColumnTitles { get; set; }

        public int Rows { get; set; } = 3;

        public int Lines { get; set; } = 1;

        public List<ItemPart> HiddenParts { get; set; } = [];

        public List<ItemPart> PartOrder { get; set; } = [];

        public ReadoutText? TileWidest(Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);
    }

    [Fact]
    public void S17330_one_row_two_densities_regular_the_list_item_compact_one_line()
    {
        // Regular is the List item with its lead (the inset, 36, the inset), whatever a kit row has; Compact one line.
        Assert.Equal(60, ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Regular), Grid));
        Assert.Equal(ItemLayout.ListNatural(ItemShape.Device), ItemLayout.RowNatural(ItemDensity.Regular));
        Assert.Equal(28, ItemLayout.RowNatural(ItemDensity.Compact));
        Assert.Equal(30, ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Compact), Grid));

        // The item base's arrangement is its density: List Regular, Column list Compact, and back.
        Assert.Equal(ItemDensity.Regular, ItemDensities.Of(ItemStyle.List));
        Assert.Equal(ItemDensity.Compact, ItemDensities.Of(ItemStyle.ColumnList));
        Assert.Equal(ItemStyle.ColumnList, ItemDensities.Style(ItemDensity.Compact));
        Assert.Equal(ItemStyle.List, ItemDensities.Style(ItemDensity.Regular));
        Assert.False(ItemDensities.IsRow(ItemStyle.Grid));
    }

    [Fact]
    public void S17470_the_dense_row_is_two_lines_in_four_cells_with_a_24_lead()
    {
        // Two whole lines, a Body title over a Caption subtitle with 2 over and under: 40, four cells, whatever a kit row has.
        Assert.Equal(FamilyType.BodyLine + FamilyType.CaptionLine + 4, ItemLayout.RowNatural(ItemDensity.Dense));
        Assert.Equal(40, ItemLayout.RowNatural(ItemDensity.Dense));
        Assert.Equal(40, ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Dense), Grid));
        Assert.Equal((24.0, 20.0), (ItemLayout.LeadSide(ItemDensity.Dense), ItemLayout.LeadGlyph(ItemDensity.Dense)));
        Assert.Equal((36.0, 28.0), (ItemLayout.LeadSide(ItemDensity.Regular), ItemLayout.LeadGlyph(ItemDensity.Regular)));
        Assert.Equal((16.0, 16.0), (ItemLayout.LeadSide(ItemDensity.Compact), ItemLayout.LeadGlyph(ItemDensity.Compact)));

        // The Dense list: every item that row (a bar under its lead stands in it; under the row it adds its 8), stacked, the last cut.
        var parts = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End], []);
        Assert.Equal(40, ItemLayout.Size(ItemStyle.DenseList, parts, ItemCells.Base, Grid).Height);
        Assert.Equal(40, ItemLayout.Size(ItemStyle.DenseList, ItemShape.Device, ItemCells.Base, Grid).Height);
        Assert.Equal(50, ItemLayout.Size(ItemStyle.DenseList, BarUnder, ItemCells.Base, Grid).Height);
        var lay = Lay(ItemStyle.DenseList, 10, 300, 100, shape: parts);
        Assert.Equal(new[] { 0.0, 40.0, 80.0 }, lay.Boxes.Select(b => b.Y));
        Assert.All(lay.Boxes, b => Assert.Equal(40, b.Height));
        Assert.False(lay.Across);
        Assert.Equal(5 * 40, ItemLayout.Sizing(ItemStyle.DenseList, 5, parts).Natural.Height);

        // Its arrangement is the Dense density and back; two lines, and a list asked for one line steps to Compact.
        Assert.Equal(ItemDensity.Dense, ItemDensities.Of(ItemStyle.DenseList));
        Assert.Equal(ItemStyle.DenseList, ItemDensities.Style(ItemDensity.Dense));
        Assert.True(ItemDensities.IsRow(ItemStyle.DenseList));
        Assert.Equal((1, 2, 2), (ItemDensities.Lines(ItemDensity.Compact), ItemDensities.Lines(ItemDensity.Dense), ItemDensities.Lines(ItemDensity.Regular)));
        Assert.Equal(ItemDensity.Dense, ItemDensities.WithLines(ItemDensity.Compact, 2));
        Assert.Equal(ItemDensity.Regular, ItemDensities.WithLines(ItemDensity.Regular, 2));
        Assert.Equal(ItemDensity.Dense, ItemDensities.WithLines(ItemDensity.Dense, 3));
        Assert.Equal(ItemDensity.Compact, ItemDensities.WithLines(ItemDensity.Dense, 1));
    }

    private sealed class Parts : IItemParts
    {
        public List<ItemPart> HiddenParts { get; set; } = [];

        public List<ItemPart> PartOrder { get; set; } = [];
    }
}
