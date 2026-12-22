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
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.IconOnly, 120, 120)]
    public void S19900_a_grids_icon_cell_is_the_desktops_at_its_size_and_layout_in_whole_cells(DesktopIconSize size, DesktopIconLayout layout, double width, double height)
    {
        var cells = ItemCells.Icons(size, layout);

        // The desktop's own cell, no number of the item base's.
        Assert.Equal(DesktopCell.Grid(size, layout), cells.Icon!.Cell);
        Assert.Equal((DesktopCell.Grid(size, layout).Width, DesktopCell.Grid(size, layout).Height), (cells.CellWidth!.Value, cells.CellHeight!.Value));
        Assert.Equal(DesktopCell.Icon(size), cells.Icon.IconSide);

        // Every item's one size is whole grid cells: the cell grown to them, never shrunk.
        var (w, h) = ItemLayout.Size(ItemStyle.Grid, Shape, cells, Grid);
        Assert.Equal((width, height), (w, h));
        Assert.True(w >= cells.Icon.Cell.Width && w < cells.Icon.Cell.Width + Grid.Pitch);
        Assert.True(h >= cells.Icon.Cell.Height && h < cells.Icon.Cell.Height + Grid.Pitch);
    }

    [Fact]
    public void S19900_icon_only_draws_no_name_and_a_glyph_never_outgrows_the_familys_largest()
    {
        Assert.True(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below).Named);
        Assert.True(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Beside).Named);
        Assert.False(new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.IconOnly).Named);

        Assert.Equal(32, new ItemIconCell(DesktopIconSize.Small, DesktopIconLayout.Below).Glyph);
        Assert.Equal(48, new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below).Glyph);
        Assert.Equal(48, new ItemIconCell(DesktopIconSize.Large, DesktopIconLayout.Below).Glyph);
        Assert.All(Enum.GetValues<DesktopIconSize>(), size => Assert.True(FamilyShape.IsGlyph(new ItemIconCell(size, DesktopIconLayout.Below).Glyph, oneReadout: false)));

        // The name wraps in the cell as drawn: the whole-cell width less the desktop cell's sides.
        var below = new ItemIconCell(DesktopIconSize.Medium, DesktopIconLayout.Below);
        Assert.Equal(80 - (2 * DesktopCell.SideInset), below.NameWidth(80));
        Assert.Equal(2, ItemIconCell.NameLines);
    }

    [Fact]
    public void S19900_an_icon_grid_is_at_least_a_fences_body_across_and_a_new_one_stands_its_rows_in_threes()
    {
        // Name below, Medium: two across at its least (a fence's fewest), five people as three and two.
        var below = ItemLayout.Sizing(ItemStyle.Grid, 5, 0, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below));
        Assert.Equal(new SizeDip(160, 100), below.Min);
        Assert.Equal(new SizeDip(240, 200), below.Natural);

        // Name beside: the wide cell is a column on its own, at its least and as a new card.
        var beside = ItemLayout.Sizing(ItemStyle.Grid, 5, 0, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Beside));
        Assert.Equal(new SizeDip(200, 60), beside.Min);
        Assert.Equal(new SizeDip(200, 300), beside.Natural);

        // The gap stands between the cells both ways.
        var gapped = ItemLayout.Sizing(ItemStyle.Grid, 5, 1, Shape, ItemCells.Icons(DesktopIconSize.Small, DesktopIconLayout.IconOnly));
        Assert.Equal(new SizeDip(110, 50), gapped.Min);
        Assert.Equal(new SizeDip(170, 110), gapped.Natural);

        // One person still stands two cells wide: the head over it reads.
        Assert.Equal(160, ItemLayout.Sizing(ItemStyle.Grid, 1, 0, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below)).Natural.Width);
    }

    [Fact]
    public void S19900_every_other_grid_keeps_the_tile()
    {
        Assert.Null(ItemCells.Base.Icon);
        Assert.Null(new ItemCells(CellWidth: 80, CellHeight: 100).Icon);
        Assert.Equal((110, 100), ItemLayout.Size(ItemStyle.Grid, Shape, ItemCells.Base, Grid));
        Assert.Equal(new SizeDip(110, 100), ItemLayout.Sizing(ItemStyle.Grid, 5, 0, Shape).Min);
    }
}
