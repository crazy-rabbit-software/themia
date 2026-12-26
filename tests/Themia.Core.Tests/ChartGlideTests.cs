using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-6334] Smooth graphs (WR-72): which draws glide, over what time, and what is drawn before the line's first sample.</summary>
public sealed class ChartGlideTests
{
    private const double Step = 5;

    private static ChartSample[] Line(int from, int count, double first = 2.5) =>
        [.. Enumerable.Range(0, count).Select(i => new ChartSample(first + (i * Step), from + i))];

    [Fact]
    public void S6334_a_window_that_moved_one_or_two_slots_on_glides_anything_else_is_drawn_settled()
    {
        var at = new ChartLive(100, Step);
        Assert.Equal(1, ChartGlide.Moved(at, at with { Slot = 101 }));
        Assert.Equal(2, ChartGlide.Moved(at, at with { Slot = 102 }));

        Assert.Equal(0, ChartGlide.Moved(at, at));                          // the same slot, still filling
        Assert.Equal(0, ChartGlide.Moved(at, at with { Slot = 103 }));      // a jump: another history
        Assert.Equal(0, ChartGlide.Moved(at, at with { Slot = 99 }));       // back: a source that started again
        Assert.Equal(0, ChartGlide.Moved(at, new ChartLive(101, Step + 1))); // another spacing: the card was resized
        Assert.Equal(0, ChartGlide.Moved(null, at));
        Assert.Equal(0, ChartGlide.Moved(at, null));
        Assert.Equal(0, ChartGlide.Moved(at, new ChartLive(101, 0)));
    }

    [Fact]
    public void S6334_a_glide_takes_what_the_last_move_took_and_an_unsteady_pace_does_not_glide()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(1000), ChartGlide.Over(1000));
        Assert.Equal(TimeSpan.FromMilliseconds(5000), ChartGlide.Over(5000));
        Assert.Null(ChartGlide.Over(ChartGlide.ShortestMs - 1));
        Assert.Null(ChartGlide.Over(ChartGlide.LongestMs + 1));
        Assert.Null(ChartGlide.Over(-5));
    }

    [Fact]
    public void S6334_a_full_window_draws_the_slot_that_left_before_its_first_and_one_more_held_out()
    {
        // Twelve slots drawn, the window one slot on: values 0..11 became 1..12 at the same places.
        var before = Line(0, 12);
        var now = Line(1, 12);

        var lead = ChartGlide.Lead(before, now, 1, Step);

        // The sample that left (value 0) one step before the first, and held out one step more: at the glide's start,
        // a step to the right, the line stands exactly where it stood and reaches past the plot's left edge.
        Assert.Equal(2, lead.Count);
        Assert.Equal(new ChartSample(2.5 - (2 * Step), 0), lead[0]);
        Assert.Equal(new ChartSample(2.5 - Step, 0), lead[1]);
        Assert.True(lead[0].X + Step < 0);
        Assert.All(lead, s => Assert.True(s.X < now[0].X));
    }

    [Fact]
    public void S6334_two_slots_on_draws_both_that_left()
    {
        var lead = ChartGlide.Lead(Line(0, 12), Line(2, 12), 2, Step);

        Assert.Equal([0d, 0d, 1d], lead.Select(s => s.Value));
        Assert.Equal([2.5 - (3 * Step), 2.5 - (2 * Step), 2.5 - Step], lead.Select(s => s.X));
    }

    [Fact]
    public void S24108_what_an_earlier_draw_led_with_is_still_passed_over_as_far_as_a_glide_may_be_behind()
    {
        var lead = ChartGlide.Lead(Line(0, 12), Line(1, 12), 1, Step);
        for (var i = 2; i < 9; i++)
        {
            lead = ChartGlide.Lead([.. lead.Skip(1), .. Line(i - 1, 12)], Line(i, 12), 1, Step);
        }

        // The window begins at 8: the three that left it last, each a step from the next, and one more held out.
        Assert.Equal([5d, 5d, 6d, 7d], lead.Select(s => s.Value));
        Assert.Equal([2.5 - (4 * Step), 2.5 - (3 * Step), 2.5 - (2 * Step), 2.5 - Step], lead.Select(s => s.X));
    }

    [Fact]
    public void S6334_a_history_still_growing_in_has_nothing_before_its_first()
    {
        // Five of twelve slots drawn, at the right end; one more arrived: every old sample is still in the window.
        var before = Line(0, 5, first: 2.5 + (7 * Step));
        var now = Line(0, 6, first: 2.5 + (6 * Step));

        Assert.Empty(ChartGlide.Lead(before, now, 1, Step));
        Assert.Empty(ChartGlide.Lead([], now, 1, Step));
        Assert.Empty(ChartGlide.Lead(before, [], 1, Step));
        Assert.Empty(ChartGlide.Lead(before, now, 0, Step));
        Assert.Empty(ChartGlide.Lead(before, now, 1, 0));
    }

    [Fact]
    public void S6334_an_items_live_history_says_its_newest_slot_and_spacing_and_a_given_series_none()
    {
        var values = Enumerable.Range(0, 60).Select(i => i / 60d).ToArray();
        var live = ItemGraphs.Model(new ItemGraph(values, Slots: 60, Added: 500), 300);
        var next = ItemGraphs.Model(new ItemGraph(values, Slots: 60, Added: 501), 300);

        Assert.NotNull(live.Live);
        Assert.Equal(499, live.Live.Value.Slot);
        Assert.Equal(live.Series[1].X - live.Series[0].X, live.Live.Value.Step, 6);
        Assert.Equal(1, ChartGlide.Moved(live.Live, next.Live));

        // A series that does not say how many values it ever had (a forecast, a price's day) is no live history.
        Assert.Null(ItemGraphs.Model(new ItemGraph(values, Slots: 60), 300).Live);
        Assert.Null(ItemGraphs.Model(new ItemGraph(values, Slots: 60, Added: 500, Type: ChartType.Bars), 300).Live);
    }

    [Fact]
    public void S24120_a_history_longer_than_its_plot_glides_with_every_reading()
    {
        // An hour of seconds on a plot too narrow for them: its newest, a slot each.
        var hour = Enumerable.Range(0, 3600).Select(i => (double)(i % 7)).ToArray();
        var at = ItemGraphs.Model(new ItemGraph(hour, Slots: 3600, Added: 5000, Type: ChartType.Line), 240);
        var next = ItemGraphs.Model(new ItemGraph(hour, Slots: 3600, Added: 5001, Type: ChartType.Line), 240);

        Assert.NotNull(at.Live);
        Assert.Equal(1, ChartGlide.Moved(at.Live, next.Live));

        // Columns step ([S-6334]); a series with no count is not live.
        Assert.Null(ItemGraphs.Model(new ItemGraph(hour, Slots: 3600, Added: 5000, Type: ChartType.Bars), 240).Live);
        Assert.Null(ItemGraphs.Model(new ItemGraph(hour, Slots: 3600, Type: ChartType.Line), 240).Live);
    }

    [Fact]
    public void S6334_smooth_graphs_is_off_until_set()
    {
        try
        {
            Assert.False(FamilyMotion.SmoothGraphs);
            Assert.True(FamilyMotion.Set(true));
            Assert.True(FamilyMotion.SmoothGraphs);
            Assert.False(FamilyMotion.Set(true));
        }
        finally
        {
            FamilyMotion.Set(false);
        }
    }
}
