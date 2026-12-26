using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24592] Where a selection's bar stands: never over what is selected (owner, 2026-12-26), inside the display, not under the pointer.</summary>
public sealed class SelectionBarPlaceTests
{
    private const double Wide = 180, High = 34;
    private static readonly GraphBox Room = new(0, 0, 1000, 600);

    [Fact]
    public void S24592_it_stands_over_the_first_line_in_the_middle_of_the_selection()
        => Assert.Equal((410, 300 - SelectionBarPlace.Gap - High), SelectionBarPlace.Of(new(450, 300, 100, 40), Wide, High, Room));

    [Fact]
    public void S24592_with_no_room_over_it_it_stands_under_the_last_line()
        => Assert.Equal((410, 50 + SelectionBarPlace.Gap), SelectionBarPlace.Of(new(450, 10, 100, 40), Wide, High, Room));

    [Fact]
    public void S24592_with_neither_it_stands_beside_it()
    {
        Assert.Equal((300 + SelectionBarPlace.Gap, 283), SelectionBarPlace.Of(new(100, 0, 200, 600), Wide, High, Room));
        Assert.Equal((700 - SelectionBarPlace.Gap - Wide, 283), SelectionBarPlace.Of(new(700, 0, 300, 600), Wide, High, Room));
    }

    [Fact]
    public void S24592_a_selection_as_large_as_the_display_has_none()
        => Assert.Null(SelectionBarPlace.Of(Room, Wide, High, Room));

    [Fact]
    public void S24592_the_side_the_pointer_is_on_is_the_second_choice()
    {
        GraphBox selection = new(450, 300, 100, 40);
        Assert.Equal(340 + SelectionBarPlace.Gap, SelectionBarPlace.Of(selection, Wide, High, Room, (500, 280))!.Value.Y);
        // Where the pointer let go inside the selection it is under no side.
        Assert.Equal(300 - SelectionBarPlace.Gap - High, SelectionBarPlace.Of(selection, Wide, High, Room, (500, 335))!.Value.Y);
        // Only one side with room: under the pointer is better than none.
        Assert.NotNull(SelectionBarPlace.Of(new(0, 60, 1000, 540), Wide, High, Room, (500, 40)));
    }

    [Fact]
    public void S24592_wherever_the_selection_is_the_bar_is_clear_of_it_and_on_the_display()
    {
        for (var x = 0; x <= 960; x += 40)
        {
            for (var y = 0; y <= 580; y += 20)
            {
                GraphBox selection = new(x, y, Math.Min(260, 1000 - x), Math.Min(90, 600 - y));
                var (left, top) = SelectionBarPlace.Of(selection, Wide, High, Room)!.Value;
                Assert.True(left >= 0 && top >= 0 && left + Wide <= 1000 && top + High <= 600, $"{selection}: {left},{top}");
                Assert.True(
                    left + Wide <= selection.X || left >= selection.X + selection.Width || top + High <= selection.Y || top >= selection.Y + selection.Height,
                    $"{selection}: {left},{top}");
            }
        }
    }

    [Fact]
    public void S24592_what_is_scrolled_away_takes_no_part()
    {
        GraphBox view = new(0, 0, 300, 200);
        Assert.Equal(new GraphBox(10, 0, 100, 30), SelectionBarPlace.InSight(new(10, -50, 100, 80), view));
        Assert.Null(SelectionBarPlace.InSight(new(10, -50, 100, 50), view));
        Assert.Null(SelectionBarPlace.InSight(new(10, 200, 100, 50), view));
    }

    [Theory]
    [InlineData(100, 20, MenuSide.Under)]
    [InlineData(100, 570, MenuSide.Over)]
    [InlineData(100, 300, MenuSide.Right)]
    [InlineData(800, 300, MenuSide.Left)]
    public void S24593_the_texts_menu_opens_on_a_side_of_the_selection(double x, double y, MenuSide side)
        => Assert.Equal(side, SelectionBarPlace.MenuOf(new(x, y, 100, 20), 10, Room));
}
