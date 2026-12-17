using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-16639] A list draws the items its card holds, never the ones past it: which items are due, and when.</summary>
public sealed class ItemDueTests
{
    [Fact]
    public void S16639_a_read_draws_the_items_the_card_holds_and_no_other()
    {
        // A PC's processes in a card of five rows.
        var due = new ItemDue();
        due.Reset(300);
        Assert.Equal(300, due.Count);

        Assert.Equal([0, 1, 2, 3, 4], due.Take([0, 1, 2, 3, 4]));
        Assert.Equal(295, due.Count);

        // The same five laid again (a layout pass, a pointer move): nothing is drawn twice.
        Assert.Empty(due.Take([0, 1, 2, 3, 4]));
    }

    [Fact]
    public void S16639_a_scroll_draws_what_it_brings_in()
    {
        var due = new ItemDue();
        due.Reset(300);
        due.Take([0, 1, 2, 3, 4]);

        // One line down: the one item that came in.
        Assert.Equal([5], due.Take([1, 2, 3, 4, 5]));

        // To the end: the five there, in their order; back to the top: nothing, they were drawn in this read.
        Assert.Equal([295, 296, 297, 298, 299], due.Take([295, 296, 297, 298, 299]));
        Assert.Empty(due.Take([0, 1, 2, 3, 4]));
        Assert.Equal(289, due.Count);
    }

    [Fact]
    public void S16639_the_next_read_makes_every_item_due_again()
    {
        var due = new ItemDue();
        due.Reset(300);
        due.Take([0, 1, 2, 3, 4]);

        // The next read (other values, another order), one process fewer.
        due.Reset(299);
        Assert.Equal(299, due.Count);
        Assert.Equal([0, 1, 2, 3, 4], due.Take([0, 1, 2, 3, 4]));
    }

    [Fact]
    public void S16639_an_index_the_read_does_not_have_is_never_drawn()
    {
        // The card held twelve; the read has three.
        var due = new ItemDue();
        due.Reset(3);
        Assert.Equal([0, 1, 2], due.Take([-1, 0, 1, 2, 3, 11]));
        Assert.Equal(0, due.Count);

        // Nothing read: nothing due.
        due.Reset(0);
        Assert.Empty(due.Take([0]));
        due.Reset(-4);
        Assert.Equal(0, due.Count);
    }
}
