using Themia.Sdk.Items;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22690] What the graphs a kind lays itself share: where the marks stand and how strong they are.</summary>
public sealed class MeterMarksTests
{
    [Theory]
    [InlineData(7, 276, 4)]
    [InlineData(30, 276, 2)]
    [InlineData(14, 54, 2)]
    [InlineData(21, 200, 2)]
    [InlineData(7, 12, 4)] // no room for the gap
    [InlineData(8, 8, 2)]
    [InlineData(1, 100, 4)]
    public void S22690_slots_stand_from_end_to_end_without_meeting(int count, double length, double gap)
    {
        var slots = Enumerable.Range(0, count).Select(i => MeterMarkLayout.Slot(i, count, length, gap)).ToList();
        Assert.Equal((0, length), (slots[0].From, slots[^1].From + slots[^1].Length));
        Assert.All(slots, s => Assert.True(s.Length >= 1 && s.From == Math.Round(s.From) && s.Length == Math.Round(s.Length)));
        Assert.All(slots.Zip(slots.Skip(1)), p => Assert.True(p.First.From + p.First.Length <= p.Second.From));
        Assert.True(slots.Max(s => s.Length) - slots.Min(s => s.Length) <= 1);
    }

    [Fact]
    public void S22690_a_length_is_split_by_its_values_the_gaps_taken_off()
    {
        var parts = MeterMarkLayout.Split([3, 1, 0], 104, 2);
        Assert.Equal([(0, 75), (77, 25), (104, 0)], parts);
        
        // No room for the gap: it leaves, not the parts.
        Assert.Equal([(0, 1), (9, 1)], MeterMarkLayout.Split([1, 1], 10, 20));
    }

    [Theory]
    [InlineData(14, 276, 14)]
    [InlineData(14, 8, 8)]
    [InlineData(14, 0.5, 1)]
    public void S22690_as_many_as_have_a_dip_each(int count, double length, int fit) => Assert.Equal(fit, MeterMarkLayout.Fitting(count, length));

    [Fact]
    public void S22690_the_shades_go_down_in_even_steps_and_the_last_is_still_a_colour()
    {
        Assert.Equal((1, 1, 0.3), (MeterMarkLayout.Shade(0, 1), MeterMarkLayout.Shade(0, 7), Math.Round(MeterMarkLayout.Shade(6, 7), 6)));
        Assert.Equal(MeterMarkLayout.Shade(0, 7) - MeterMarkLayout.Shade(1, 7), MeterMarkLayout.Shade(4, 7) - MeterMarkLayout.Shade(5, 7), 6);
    }
}
