using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20841] A title bar a small card has no room for, while the card is rolled up into it.</summary>
public sealed class BarHoldTests
{
    [Fact]
    public void S20841_a_head_the_card_rolled_up_into_stays_while_it_opens_again()
    {
        var hold = new BarHold();
        var head = new HeadConfig { RollUp = true };
        Assert.False(hold.Holds(head, room: false));

        head.RolledUp = true;
        Assert.True(hold.Holds(head, room: false));

        // Opening, the card passes the heights of the forms without a head.
        head.RolledUp = false;
        Assert.True(hold.Holds(head, room: false));
        Assert.True(hold.Holds(head, room: false));
        Assert.False(hold.Holds(head, room: true));
        Assert.False(hold.Holds(head, room: false));
    }
}
