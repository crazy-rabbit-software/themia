using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22970] A list's item dragged along it: the others give way while it is held.</summary>
public sealed class ReorderDragTests
{
    /// <summary>Three items of 60, 200 (opened) and 60, 4 apart.</summary>
    private static readonly (double, double)[] Items = [(0, 60), (64, 200), (268, 60)];

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 100, 0)]
    [InlineData(0, 110, 1)]
    [InlineData(0, 240, 2)]
    [InlineData(0, 9000, 2)]
    [InlineData(0, -9000, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(1, 40, 2)]
    [InlineData(1, -40, 0)]
    [InlineData(2, -90, 2)]
    [InlineData(2, -110, 1)]
    [InlineData(2, -9000, 0)]
    public void S22970_a_neighbour_gives_way_once_it_is_half_covered(int from, double dy, int to)
        => Assert.Equal(to, new ReorderDrag(Items, from, 4).Target(dy));

    [Fact]
    public void S22970_those_passed_stand_aside_by_the_held_items_room_and_no_other_moves()
    {
        var down = new ReorderDrag(Items, 0, 4);
        Assert.Equal([0, -64, 0], Enumerable.Range(0, 3).Select(i => down.Aside(i, 1)));
        Assert.Equal([0, -64, -64], Enumerable.Range(0, 3).Select(i => down.Aside(i, 2)));

        Assert.Equal([0, 204, 268], Enumerable.Range(0, 3).Select(down.Settled));

        var up = new ReorderDrag(Items, 2, 4);
        Assert.Equal([64, 64, 0], Enumerable.Range(0, 3).Select(i => up.Aside(i, 0)));
        Assert.Equal([0, 0, 0], Enumerable.Range(0, 3).Select(i => up.Aside(i, 2)));
        Assert.Equal([-268, -204, 0], Enumerable.Range(0, 3).Select(up.Settled));
    }
}
