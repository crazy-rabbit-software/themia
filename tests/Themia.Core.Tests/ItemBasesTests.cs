using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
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
        foreach (var itemBase in ItemBases.All)
        {
            Assert.Equal(itemBase, ItemBases.Of(ItemBases.Style(itemBase)));
        }

        // The one-line Compact row is a list density and the table the special case: no base.
        Assert.Null(ItemBases.Of(ItemStyle.ColumnList));
        Assert.Null(ItemBases.Of(ItemStyle.Table));
        Assert.Equal(ItemBase.Row, ItemBases.All[0]);
    }

    [Fact]
    public void S18641_S18642_S18643_each_base_has_its_one_size_whatever_the_parts()
    {
        Assert.All(Kinds, shape => Assert.Equal(60, ItemBases.Size(ItemBase.Row, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal(40, ItemBases.Size(ItemBase.Thin, shape, Grid).Height));
        Assert.All(Kinds, shape => Assert.Equal((140.0, 170.0), ItemBases.Size(ItemBase.Column, shape, Grid)));

        // The base's size is the size its arrangement lays every item at.
        foreach (var itemBase in new[] { ItemBase.Thin, ItemBase.Column })
        {
            var (w, h) = ItemBases.Size(itemBase, Kinds[0], Grid);
            var (lw, lh) = ItemLayout.Size(ItemBases.Style(itemBase), Kinds[0], ItemCells.Base, Grid);
            Assert.Equal(h, lh);
            Assert.True(lw == 0 || lw == w);
        }
    }

    [Fact]
    public void S18645_a_single_item_card_is_its_base_size()
    {
        var shape = DeviceItems.Shape([]);
        var row = ItemBases.Face(ItemBase.Row, shape, 100, 40);
        Assert.Equal(ItemLayout.Face(shape, 100, 40), row);

        var thin = ItemBases.Face(ItemBase.Thin, shape, 100, 40);
        Assert.Equal((40.0, 40.0, 40.0), (thin.Min.Height, thin.Natural.Height, thin.Max.Height));
        Assert.Equal(row.Natural.Width, thin.Natural.Width);
        Assert.True(thin.KeepsHeight);

        var column = ItemBases.Face(ItemBase.Column, shape, 100, 40);
        Assert.Equal(column.Min, column.Max);
        Assert.Equal((140.0, 170.0), (column.Natural.Width, column.Natural.Height));
    }
}
