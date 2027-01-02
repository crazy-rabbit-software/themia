using Themia.Core.Geometry;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25120] What lies in front of a widget is cut out of its edit marks.</summary>
public class MarkCoversTests
{
    private static MarkCard Card(double x, double y, double width, double height, int order, bool shown = true)
        => new(new DipRect(x, y, width, height), order, shown);

    private static IEnumerable<DipRect> Bars(DipRect box, double scale)
        => EditMarkers.For(box.Width, box.Height, scale).SelectMany(m => m.Bars.Select(b => new DipRect(m.Hit.X + b.X, m.Hit.Y + b.Y, b.Width, b.Height)));

    private static double Area(IEnumerable<DipRect> boxes) => boxes.Sum(b => b.Width * b.Height);

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void S25120_no_mark_is_drawn_over_the_widget_in_front(double scale)
    {
        var (behind, front) = (Card(100, 100, 200, 160, 0), Card(200, 180, 300, 200, 1));
        MarkCard[] cards = [behind, front];
        var covers = MarkCovers.Of(0, cards, scale);

        foreach (var bar in Bars(behind.Box, scale))
        {
            foreach (var part in new[] { bar, EditMarkers.Haloed(bar, scale) })
            {
                var open = MarkCovers.Open(part, covers);
                Assert.DoesNotContain(open, p => p.X + 100 < front.Box.Right && p.Right + 100 > front.Box.X && p.Y + 100 < front.Box.Bottom && p.Bottom + 100 > front.Box.Y);

                // Drawn or covered, nothing lost and nothing twice.
                Assert.Equal(Area([part]), Area(open) + Area(MarkCovers.Covered(part, covers)), 6);
            }
        }

        Assert.Empty(MarkCovers.Of(1, cards, scale));
    }

    [Fact]
    public void S25120_widgets_that_meet_keep_whole_marks()
    {
        MarkCard[] cards = [Card(0, 0, 100, 100, 0), Card(100, 0, 100, 100, 1), Card(0, 100, 100, 100, 2), Card(100, 100, 100, 100, 3)];

        Assert.All(Enumerable.Range(0, cards.Length), i => Assert.Empty(MarkCovers.Of(i, cards, 1.5)));
    }

    [Fact]
    public void S25120_the_order_decides_then_the_place_in_the_list()
    {
        Assert.Empty(MarkCovers.Of(0, [Card(0, 0, 100, 100, 5), Card(50, 50, 100, 100, 1)], 1));
        Assert.Single(MarkCovers.Of(1, [Card(0, 0, 100, 100, 5), Card(50, 50, 100, 100, 1)], 1));
        Assert.Single(MarkCovers.Of(0, [Card(0, 0, 100, 100, 0), Card(50, 50, 100, 100, 0)], 1));
        Assert.Empty(MarkCovers.Of(1, [Card(0, 0, 100, 100, 0), Card(50, 50, 100, 100, 0)], 1));
    }

    [Fact]
    public void S25120_what_is_not_drawn_covers_nothing()
        => Assert.Empty(MarkCovers.Of(0, [Card(0, 0, 100, 100, 0), Card(50, 50, 100, 100, 1, shown: false)], 1));

    [Fact]
    public void S25120_an_icon_covers_a_widgets_marks_and_never_those_of_the_fence_it_stands_in()
    {
        var icon = new MarkCard(new DipRect(0, 0, 70, 80), 1, Shown: true, Icon: true);

        Assert.Single(MarkCovers.Of(0, [Card(0, 0, 300, 200, 0), icon], 1));
        Assert.Empty(MarkCovers.Of(0, [Card(0, 0, 300, 200, 0) with { HoldsIcons = true }, icon], 1));
    }

    [Fact]
    public void S25120_a_widget_over_the_middle_of_a_bar_leaves_both_ends()
    {
        var open = MarkCovers.Open(new DipRect(0, 0, 16, 3), [new DipRect(5, -10, 4, 30)]);

        Assert.Equal([new DipRect(0, 0, 5, 3), new DipRect(9, 0, 7, 3)], open);
        Assert.Equal([new DipRect(5, 0, 4, 3)], MarkCovers.Covered(new DipRect(0, 0, 16, 3), [new DipRect(5, -10, 4, 30), new DipRect(6, -10, 2, 30)]));
    }
}
