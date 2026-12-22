using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19940] The Horizontal list (owner, 2026-12-22: "i meant horizontal list."): a row list in the desktop's icon cells, one
/// line of them left to right, and the row list without them (the forecast's own columns) as it was.
/// </summary>
public sealed class HorizontalListTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    private static readonly ItemShape Shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle], []);

    private static ItemCells Icons(DesktopIconSize size = DesktopIconSize.Medium, DesktopIconLayout layout = DesktopIconLayout.Below) => ItemCells.Icons(size, layout);

    public static TheoryData<DesktopIconSize, DesktopIconLayout> Every()
    {
        var data = new TheoryData<DesktopIconSize, DesktopIconLayout>();
        foreach (var size in Enum.GetValues<DesktopIconSize>())
        {
            foreach (var layout in Enum.GetValues<DesktopIconLayout>())
            {
                data.Add(size, layout);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void S19940_its_cell_is_the_grids_at_every_size_and_layout_and_its_card_one_cell_tall(DesktopIconSize size, DesktopIconLayout layout)
    {
        var cells = Icons(size, layout);
        var (w, h) = ItemLayout.Size(ItemStyle.RowList, Shape, cells, Grid);
        Assert.Equal(ItemLayout.Size(ItemStyle.Grid, Shape, cells, Grid), (w, h));

        var sizing = ItemLayout.Sizing(ItemStyle.RowList, 5, Shape, cells);
        var least = layout == DesktopIconLayout.Beside ? 1 : 2;
        Assert.Equal(new SizeDip(least * w, h), sizing.Min);
        Assert.Equal(new SizeDip(KitSizing.MaxRows * w, h), sizing.Max);
        Assert.True(sizing.KeepsHeight);
    }

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below, 5, 300)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below, 5, 400)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below, 3, 390)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside, 3, 480)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside, 2, 400)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside, 1, 280)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.IconOnly, 5, 250)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.IconOnly, 5, 350)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.IconOnly, 4, 480)]
    public void S19940_a_new_one_stands_the_whole_cells_its_natural_width_holds(DesktopIconSize size, DesktopIconLayout layout, int across, double width)
    {
        var cells = Icons(size, layout);
        Assert.Equal(width, across * ItemLayout.Size(ItemStyle.RowList, Shape, cells, Grid).Width);
        Assert.Equal(width, ItemLayout.Sizing(ItemStyle.RowList, 5, Shape, cells).Natural.Width);

        // On either ground and at any count: within the bound or at its least, never more than its count but for that least.
        foreach (var ground in Enum.GetValues<WidgetGround>())
        {
            foreach (var rows in new[] { 1, 3, 5, 20 })
            {
                var sizing = ItemLayout.Sizing(ItemStyle.RowList, rows, Shape, cells, ground: ground);
                Assert.True(sizing.Natural.Width <= Math.Max(ItemLayout.HorizontalNatural, sizing.Min.Width));
                Assert.InRange(sizing.Natural.Width, sizing.Min.Width, sizing.Max.Width);
            }
        }
    }

    [Fact]
    public void S19940_S20054_transparent_a_block_stands_between_the_cells_and_one_item_still_stands_two_wide()
    {
        Assert.True(ItemLayout.Apart(ItemStyle.RowList, WidgetGround.Transparent));
        var gapped = ItemLayout.Sizing(ItemStyle.RowList, 3, Shape, Icons(), ground: WidgetGround.Transparent);
        Assert.Equal(new SizeDip(170, 100), gapped.Min);
        Assert.Equal(new SizeDip(260, 100), gapped.Natural);
        Assert.Equal(160, ItemLayout.Sizing(ItemStyle.RowList, 1, Shape, Icons()).Natural.Width);

        var lay = ItemLayout.Lay(ItemStyle.RowList, 3, 260, 100, WidgetGround.Transparent, Shape, Icons(), Grid);
        Assert.Equal(new[] { 0.0, 90.0, 180.0 }, lay.Boxes.Select(b => b.X));
        Assert.All(lay.Boxes, b => Assert.Equal((0.0, 80.0, 100.0), (b.Y, b.Width, b.Height)));
    }

    [Fact]
    public void S19940_it_never_wraps_the_line_stays_at_the_top_and_the_wheel_reaches_the_rest()
    {
        // A box three cells tall: still one line, one cell high, the last cell cut by the right edge, no item past it laid.
        var lay = ItemLayout.Lay(ItemStyle.RowList, 10, 200, 300, WidgetGround.Card, Shape, Icons(), Grid);
        Assert.True(lay.Across);
        Assert.Equal(new[] { 0, 1, 2 }, lay.Boxes.Select(b => b.Index));
        Assert.All(lay.Boxes, b => Assert.Equal((0.0, 100.0), (b.Y, b.Height)));

        var end = ItemLayout.Lay(ItemStyle.RowList, 10, 200, 300, WidgetGround.Card, Shape, Icons(), Grid, first: 99);
        Assert.Equal(lay.LastFirst, end.First);
        Assert.Equal(9, end.Boxes[^1].Index);
        Assert.True(end.Boxes[^1].Right <= 200);
    }

    [Fact]
    public void S19940_a_row_list_without_icon_cells_stays_its_kinds_own_columns()
    {
        var cells = new ItemCells(AcrossWidth: 56);
        var day = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.End, ItemPart.Bar, ItemPart.Note], []);
        Assert.Equal((60, 190), ItemLayout.Size(ItemStyle.RowList, day, cells, Grid));
        Assert.Equal(new SizeDip(60, 190), ItemLayout.Sizing(ItemStyle.RowList, 5, day, cells).Min);

        // [S-20191] Its columns stand at the top, one height, whatever the card's.
        Assert.All(ItemLayout.Lay(ItemStyle.RowList, 5, 200, 240, WidgetGround.Card, day, cells, Grid).Boxes, b => Assert.Equal((0.0, 190.0), (b.Y, b.Height)));
    }
}
