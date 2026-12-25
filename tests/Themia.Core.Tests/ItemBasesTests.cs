using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-18640]..[S-18645] The item bases as code of their own: which arrangement repeats which base, and each base's size
/// on the default grid whatever parts a kind draws.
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
        foreach (var itemBase in ItemBases.All)
        {
            Assert.Equal(itemBase, ItemBases.Of(ItemBases.Style(itemBase)));
        }

        // The row item and the thin row item are the item bases; a Grid and a Horizontal list stand their items in the desktop's icon cell.
        Assert.Equal([ItemBase.Row, ItemBase.Thin], ItemBases.All);
        Assert.Null(ItemBases.Of(ItemStyle.RowList));

        // [S-18642] The thin row item is the one-line Compact row; the two-line Dense row is a list density and the table the
        // special case: no base.
        Assert.Null(ItemBases.Of(ItemStyle.Grid));
        Assert.Equal(ItemBase.Thin, ItemBases.Of(ItemStyle.ColumnList));
        Assert.Null(ItemBases.Of(ItemStyle.DenseList));
        Assert.Null(ItemBases.Of(ItemStyle.Table));
        Assert.Equal(ItemBase.Row, ItemBases.All[0]);
    }

    [Fact]
    public void S18641_S18642_each_base_has_its_size_in_whole_cells()
    {
        // One size whatever the parts.
        Assert.All(Kinds, shape => Assert.Equal(60, ItemBases.Size(ItemBase.Row, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal(30, ItemBases.Size(ItemBase.Thin, shape, Grid).Height));

        // The base's size is the size its arrangement lays every item at.
        foreach (var itemBase in ItemBases.All.Where(b => b != ItemBase.Row))
        {
            var (w, h) = ItemBases.Size(itemBase, Kinds[0], Grid);
            var (lw, lh) = ItemLayout.Size(ItemBases.Style(itemBase), Kinds[0], ItemCells.Base, Grid);
            Assert.Equal(h, lh);
            Assert.True(lw == 0 || lw == w);
        }
    }

    [Fact]
    public void S18642_the_thin_row_has_no_bar_and_keeps_no_room_for_one()
    {
        // WR-42 (owner, 2026-12-10): "the narrow base item should not have the progress bar."
        Assert.False(ItemLayout.DrawsBar(ItemStyle.ColumnList));
        Assert.All(Enum.GetValues<ItemStyle>().Where(s => s != ItemStyle.ColumnList), s => Assert.True(ItemLayout.DrawsBar(s)));

        // A bar under the row added 8 (40 on the grid) until then: the thin row is 30 with any parts.
        var under = new ItemShape(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, BarAt: ItemBarAt.Under);
        Assert.True(under.Under);
        Assert.Equal(FamilyShape.Row1, ItemLayout.CompactNatural(under));
        Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, under, ItemCells.Base, Grid).Height);
        Assert.Equal(30, ItemBases.Size(ItemBase.Thin, under, Grid).Height);
    }

    [Fact]
    public void S18656_with_the_name_gone_the_12_before_the_controls_gives_way_so_a_switch_row_is_88()
    {
        // The gap ItemView draws: the 12 while the name has room, what is left of it as it goes, none once it is gone.
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(200));
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(FamilySpace.S3));
        Assert.Equal(5, BaseStyles.BeforeControls(5));
        Assert.Equal(0, BaseStyles.BeforeControls(0));
        Assert.Equal(0, BaseStyles.BeforeControls(-12));
        Assert.Equal(FamilySpace.S3, BaseStyles.BeforeControls(double.NaN));
    }

    [Fact]
    public void S18648_the_thin_row_button_has_its_own_smaller_size_with_room_over_and_under()
    {
        // WR-45 (owner, 2026-12-10): "in the thin row the button should have a different size."
        var thin = ItemLayout.ActionButton(ItemStyle.ColumnList);
        var row = ItemLayout.ActionButton(ItemStyle.List);
        Assert.Equal((FamilyShape.Button, FamilyType.Body, FamilyShape.ButtonPadding), (row.Height, row.Type, row.Padding));
        Assert.True(thin.Height < row.Height, $"{thin.Height}");
        Assert.True(thin.Type.FontSize < row.Type.FontSize);
        Assert.Equal(FamilyType.Caption, thin.Type);

        // Its words' line fits inside it, and it stands in the thin row's line (28, 30 on the grid) with room over and under.
        Assert.True(thin.Type.LineHeight < thin.Height);
        var line = ItemLayout.Size(ItemStyle.ColumnList, DeviceItems.Shape([]), ItemCells.Base, Grid).Height;
        Assert.Equal(FamilySpace.S1, (line - thin.Height) / 2);
        Assert.True(FamilyShape.Row1 - thin.Height > 0);

        // Every other arrangement keeps the family's text button.
        Assert.All(Enum.GetValues<ItemStyle>().Where(s => s != ItemStyle.ColumnList), s => Assert.Equal(row, ItemLayout.ActionButton(s)));
    }

    [Fact]
    public void S18680_a_rows_value_block_is_five_insets_wide()
    {
        // WR-55 (owner, 2026-12-10): "could we increase the width of the text area and the progress bar?"; "B: 60 wide".
        Assert.Equal(60, ItemLayout.BlockWide(ItemDensity.Regular));
        Assert.Equal(48, ItemLayout.BlockWide(ItemDensity.Compact));
        Assert.Equal(36, ItemLayout.BlockWide(ItemDensity.Dense));

        // The block's height stays the square's 36: a row is 60 tall as before.
        Assert.Equal(36, ItemLayout.BlockSide(ItemDensity.Regular));
    }
}
