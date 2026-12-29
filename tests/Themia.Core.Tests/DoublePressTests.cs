using Themia.Core.Widgets;

using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24770] A double-click told by its two presses.</summary>
public sealed class DoublePressTests
{
    private const uint Within = 500;

    [Fact]
    public void S24770_the_second_press_near_the_first_in_time_is_a_double_click()
    {
        var clicks = new DoublePress();
        Assert.False(clicks.Press(1_000_000, 10, 10, Within, touch: false));
        Assert.True(clicks.Press(1_500_000, 14, 7, Within, touch: false));
    }

    [Theory]
    [InlineData(1_500_001, 10, 10, false)] // too late
    [InlineData(1_200_000, 19, 10, false)] // too far with the mouse
    [InlineData(1_200_000, 35, 10, true)] // too far with a finger
    [InlineData(900_000, 10, 10, false)] // before the first: another clock
    public void S24770_any_other_second_press_is_a_first(ulong at, double x, double y, bool touch)
    {
        var clicks = new DoublePress();
        clicks.Press(1_000_000, 10, 10, Within, touch);
        Assert.False(clicks.Press(at, x, y, Within, touch));
        Assert.True(clicks.Press(at + 100_000, x, y, Within, touch));
    }

    [Fact]
    public void S24770_a_finger_may_be_further_off()
    {
        var clicks = new DoublePress();
        clicks.Press(0, 10, 10, Within, touch: true);
        Assert.True(clicks.Press(300_000, 30, 10, Within, touch: true));
    }

    [Fact]
    public void S24770_a_third_press_opens_nothing_again()
    {
        var clicks = new DoublePress();
        clicks.Press(0, 0, 0, Within, touch: false);
        Assert.True(clicks.Press(100_000, 0, 0, Within, touch: false));
        Assert.False(clicks.Press(200_000, 0, 0, Within, touch: false));
        Assert.True(clicks.Press(300_000, 0, 0, Within, touch: false));
    }
}
