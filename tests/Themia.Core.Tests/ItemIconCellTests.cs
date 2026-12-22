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
        var below = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below));
        Assert.Equal(new SizeDip(160, 100), below.Min);
        Assert.Equal(new SizeDip(240, 200), below.Natural);

        // Name beside: the wide cell is a column on its own, at its least and as a new card.
        var beside = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Beside));
        Assert.Equal(new SizeDip(200, 60), beside.Min);
        Assert.Equal(new SizeDip(200, 300), beside.Natural);

        // Transparent, a block stands between the cells both ways.
        var gapped = ItemLayout.Sizing(ItemStyle.Grid, 5, Shape, ItemCells.Icons(DesktopIconSize.Small, DesktopIconLayout.IconOnly), ground: WidgetGround.Transparent);
        Assert.Equal(new SizeDip(110, 50), gapped.Min);
        Assert.Equal(new SizeDip(170, 110), gapped.Natural);

        // One person still stands two cells wide: the head over it reads.
        Assert.Equal(160, ItemLayout.Sizing(ItemStyle.Grid, 1, Shape, ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below)).Natural.Width);
    }

    [Fact]
    public void S19941_a_cell_that_asks_says_the_items_value_and_no_other_does()
    {
        var asks = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: true).Icon!;
        var drive = new Item("C", "System (C:)", End: ItemEnd.Reading("55", "%"));
        Assert.Equal("55 %", asks.ValueText(drive, []));
        Assert.Equal("%55", asks.ValueText(drive with { End = ItemEnd.Reading("%55", "") }, []));
        Assert.Equal("9:30", asks.ValueText(drive with { End = ItemEnd.Text("9:30") }, []));
        Assert.Equal("14° 6°", asks.ValueText(drive with { End = ItemEnd.Text("14°", second: "6°") }, []));

        // No value: none there, a button, the part left out, or a cell that does not ask (Contacts').
        Assert.Empty(asks.ValueText(drive with { End = null }, []));
        Assert.Empty(asks.ValueText(drive with { End = ItemEnd.Action("Join") }, []));
        Assert.Empty(asks.ValueText(drive, [ItemPart.End]));
        Assert.Empty(ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below).Icon!.ValueText(drive, []));

        // The value takes the name's second line, so the cell keeps its size.
        Assert.Equal(1, ItemIconCell.NameLinesOver("55 %"));
        Assert.Equal(ItemIconCell.NameLines, ItemIconCell.NameLinesOver(string.Empty));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below).Icon!.Cell, asks.Cell);
    }

    [Fact]
    public void S19941_a_warning_keeps_its_colour_in_the_value()
    {
        var item = new Item("C", "System (C:)", End: ItemEnd.Reading("55", "%"), Bar: new ItemBar(0.55));
        Assert.Equal(ColourRole.TextSecondary, ItemIconCell.ValueRole(item, []));
        Assert.Equal(ColourRole.TextSecondary, ItemIconCell.ValueRole(item with { End = ItemEnd.Text("--", ColourRole.TextDisabled), Bar = null }, []));

        foreach (var warning in new[] { ColourRole.Caution, ColourRole.Critical })
        {
            // The end's own warning; else the bar's, which the cell does not draw, unless the user left the bar out.
            Assert.Equal(warning, ItemIconCell.ValueRole(item with { End = ItemEnd.Text("0:00", warning) }, []));
            var full = item with { Bar = new ItemBar(0.95, 0, warning) };
            Assert.Equal(warning, ItemIconCell.ValueRole(full, []));
            Assert.Equal(ColourRole.TextSecondary, ItemIconCell.ValueRole(full, [ItemPart.Bar]));
        }
    }

    [Fact]
    public void S19941_the_tooltip_says_the_value_once()
    {
        var drive = new Item("C", "System (C:)", Tooltip: "System (C:) · 419 GB free of 931 GB");
        Assert.Equal("System (C:) · 419 GB free of 931 GB\n55 %", ItemIconCell.TooltipOf(drive, "55 %"));
        Assert.Equal(drive.Tooltip, ItemIconCell.TooltipOf(drive, string.Empty));

        // Words that say it already, whatever their spaces, are left as they are; without words the name leads.
        Assert.Equal("Mouse · 85\u00A0%", ItemIconCell.TooltipOf(drive with { Tooltip = "Mouse · 85\u00A0%" }, "85 %"));
        Assert.Equal("System (C:)\n55 %", ItemIconCell.TooltipOf(drive with { Tooltip = string.Empty }, "55 %"));
    }

    [Fact]
    public void S19900_every_other_grid_keeps_the_tile()
    {
        Assert.Null(ItemCells.Base.Icon);
        Assert.Null(new ItemCells(CellWidth: 80, CellHeight: 100).Icon);
        Assert.Equal((110, 100), ItemLayout.Size(ItemStyle.Grid, Shape, ItemCells.Base, Grid));
        Assert.Equal(new SizeDip(110, 100), ItemLayout.Sizing(ItemStyle.Grid, 5, Shape).Min);
    }
}
