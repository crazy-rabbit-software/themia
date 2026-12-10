using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18676] Where the status mark's room comes from in an item that is no row: a table's flexible column, a column's title.</summary>
public sealed class ItemRoomTests
{
    private static readonly ItemColumn[] Forecast =
    [
        new(ItemPart.Lead, 0, 16), new(ItemPart.Title, 24, 50), new(ItemPart.Bar, 86, 120), new(ItemPart.End, 218, 52),
    ];

    [Fact]
    public void S18676_a_table_takes_the_room_from_its_bar_before_the_end_the_lead_and_the_end_where_they_were()
    {
        var laid = ItemRoom.Table(Forecast, 24);
        Assert.Equal(Forecast[0], laid[0]);
        Assert.Equal(Forecast[1], laid[1]);
        Assert.Equal(new ItemColumn(ItemPart.Bar, 86, 96), laid[2]);
        Assert.Equal(Forecast[3], laid[3]);
    }

    [Fact]
    public void S18676_without_a_bar_the_title_gives_and_the_columns_between_it_and_the_end_move_back()
    {
        ItemColumn[] columns = [new(ItemPart.Lead, 0, 16), new(ItemPart.Title, 24, 150), new(ItemPart.Subtitle, 186, 40), new(ItemPart.End, 238, 40)];
        var laid = ItemRoom.Table(columns, 24);
        Assert.Equal(126, laid[1].Width);
        Assert.Equal(162, laid[2].X);
        Assert.Equal(columns[3], laid[3]);
    }

    [Fact]
    public void S18676_no_room_or_no_flexible_column_leaves_the_table_as_it_was()
    {
        Assert.Same(Forecast, ItemRoom.Table(Forecast, 0));
        ItemColumn[] fixedOnly = [new(ItemPart.Lead, 0, 16), new(ItemPart.End, 24, 40)];
        Assert.Same(fixedOnly, ItemRoom.Table(fixedOnly, 24));
    }

    [Fact]
    public void S18676_a_title_that_clears_the_mark_stays_one_that_can_give_moves_back_one_that_cannot_keeps_its_place()
    {
        // An 80 cell's "Sun" (26) clears nothing at its centre's right (53 > 80 - 12 - 24): it moves back 9, still whole.
        Assert.Equal(9, ItemRoom.Title(80, 80, 72, 26, 24));

        // A wide cell's short title already clears it.
        Assert.Equal(0, ItemRoom.Title(200, 200, 192, 26, 24));

        // A 60 column whose title would have to be cut to clear it: null, the mark stands before it.
        Assert.Null(ItemRoom.Title(60, 60, 52, 33, 24));

        // A last column cut by the card's edge shows less of itself: it reaches no further than its shown part.
        Assert.Null(ItemRoom.Title(60, 44, 52, 22, 24));

        // A cell narrower than the card (the grid's 80 in a 104 card) has the card's room past it: "Today" stays where it is.
        Assert.Equal(0, ItemRoom.Title(80, 104, 72, 45, 24));
    }
}
