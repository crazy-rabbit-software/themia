using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19900] A grid whose items stand in the desktop's icon cells (owner, 2026-12-22, WR-116: "the grid items should be
/// redesigned, the should have the same size as the desktop icons (including the size selector that the ones on the desktop
/// have as well)"): the cell is the desktop's at each icon size and layout, in whole grid cells, and the grid's sizing follows it.
/// </summary>
public sealed class ItemIconCellTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    private static readonly ItemShape Shape = ItemShape.Of([ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle], []);

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below, 60, 90)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below, 80, 100)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below, 130, 150)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside, 160, 40)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside, 200, 60)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside, 280, 110)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.IconOnly, 50, 50)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.IconOnly, 70, 70)]
    public void S19900_a_grids_icon_cell_is_the_desktops_at_its_size_and_layout_in_whole_cells(DesktopIconSize size, DesktopIconLayout layout, double width, double height)
    {
        var cells = ItemCells.Icons(size, layout);

        // The desktop's own cell, no number of the item base's.
        Assert.Equal(DesktopCell.Grid(size, layout), cells.Icon!.Cell);
        Assert.Equal((DesktopCell.Grid(size, layout).Width, DesktopCell.Grid(size, layout).Height), (cells.CellWidth!.Value, cells.CellHeight!.Value));

        // [S-21604] Its picture 32, 48 in a Large cell and in Icon only's larger one; never more.
        Assert.Equal(size == DesktopIconSize.Large || (layout == DesktopIconLayout.IconOnly && size == DesktopIconSize.Medium) ? 48 : 32, cells.Icon.IconSide);

        // Every item's one size is whole grid cells: the cell grown to them, never shrunk.
        var (w, h) = ItemLayout.Size(ItemStyle.Grid, Shape, cells, Grid);
        Assert.Equal((width, height), (w, h));
        Assert.True(w >= cells.Icon.Cell.Width && w < cells.Icon.Cell.Width + Grid.Pitch);
        Assert.True(h >= cells.Icon.Cell.Height && h < cells.Icon.Cell.Height + Grid.Pitch);
    }

    [Fact]
    public void S19900_a_new_icon_grid_stands_its_rows_in_threes()
    {
        // Name below, Medium: two across at its least (a fence's fewest), five people as three and two.
        var below = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below));
        Assert.Equal(new SizeDip(240, 200), below.Natural);

        // Name beside: the wide cell is a column on its own, at its least and as a new card.
        var beside = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Beside));
        Assert.Equal(new SizeDip(200, 300), beside.Natural);

        // Transparent, a block stands between the cells both ways.
        var gapped = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Small, DesktopIconLayout.IconOnly), ground: WidgetGround.Transparent);
        Assert.Equal(new SizeDip(170, 110), gapped.Natural);

        // One person still stands two cells wide: the head over it reads.
        Assert.Equal(160, ItemLayout.Sizing(ItemStyle.Grid, 1, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below)).Natural.Width);
    }

    [Fact]
    public void S19941_the_tooltip_says_the_value_once()
    {
        var asks = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: true).Icon!;
        var drive = new Item("C", "System (C:)", End: ItemEnd.Reading("55", "%"), Tooltip: "System (C:) · 419 GB free of 931 GB");
        Assert.Equal("System (C:) · 419 GB free of 931 GB\n55%", asks.TooltipOf(drive, []));
        Assert.Equal(drive.Tooltip, asks.TooltipOf(drive, [ItemPart.End]));
        Assert.Equal(drive.Tooltip, asks.TooltipOf(drive with { End = null }, []));
        Assert.Equal(drive.Tooltip, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below).Icon!.TooltipOf(drive, []));

        // Words that say it already, whatever their spaces, are left as they are; without words the name leads.
        Assert.Equal("Mouse · 85\u00A0%", asks.TooltipOf(drive with { Tooltip = "Mouse · 85\u00A0%", End = ItemEnd.Reading("85", "%") }, []));
        Assert.Equal("System (C:)\n55%", asks.TooltipOf(drive with { Tooltip = string.Empty }, []));
    }

    [Fact]
    public void S19900_a_grid_is_of_icon_cells_or_of_its_kinds_own()
    {
        Assert.Null(ItemCells.Base.Icon);
        Assert.Null(new ItemCells(CellWidth: 80, CellHeight: 100).Icon);
        Assert.Throws<ArgumentException>(() => ItemLayout.Size(ItemStyle.Grid, Shape, ItemCells.Base, Grid));
    }
}
