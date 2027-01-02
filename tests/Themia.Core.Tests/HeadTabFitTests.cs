using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25054] [S-25057] [S-25060] Which tabs stand in a title bar and how wide, where one is let go among them, and their keys.</summary>
public sealed class HeadTabFitTests
{
    [Fact]
    public void S25057_with_room_each_tab_is_as_wide_as_its_name_up_to_the_widest()
    {
        var line = HeadTabFit.Of([60, 90, 400], 0, 500);
        Assert.Equal([60, 90, HeadTabFit.Most], line.Widths);
        Assert.False(line.More);
    }

    [Fact]
    public void S25057_short_of_room_the_long_names_give_way_and_the_short_ones_stay_whole()
    {
        var line = HeadTabFit.Of([60, 150, 150], 0, 260);
        Assert.Equal([60, 100, 100], line.Widths);
        Assert.False(line.More);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    public void S25057_too_many_stand_round_the_shown_one_beside_the_button_that_lists_them(int shown)
    {
        var line = HeadTabFit.Of([.. Enumerable.Repeat(100.0, 9)], shown, 220);
        Assert.True(line.More);
        Assert.True(line.Holds(shown));
        Assert.True(line.Widths.Count > 1);
        Assert.InRange(line.Width, 0, 220);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    [InlineData(45)]
    public void S25057_in_next_to_no_room_the_shown_one_stands_alone(double room)
    {
        var line = HeadTabFit.Of([100, 100, 100], 1, room);
        Assert.Equal((1, 1, false), (line.First, line.Widths.Count, line.More));
        Assert.InRange(line.Width, 0, room);
    }

    [Theory]
    [InlineData(-5, 2)]
    [InlineData(40, 2)]
    [InlineData(60, 3)]
    [InlineData(149, 3)]
    [InlineData(151, 4)]
    [InlineData(900, 4)]
    public void S25054_a_tab_let_go_stands_before_the_first_whose_middle_is_past_it(double x, int gap)
        => Assert.Equal(gap, HeadTabFit.Gap(new HeadTabLine(2, [100, 100], true), x));

    [Fact]
    public void S25060_ctrl_tab_is_the_next_tab_and_with_shift_the_one_before()
    {
        Assert.Equal(WidgetKey.NextTab, WidgetKeys.FromVirtualKey(0x09, shift: false, ctrl: true, alt: false));
        Assert.Equal(WidgetKey.PreviousTab, WidgetKeys.FromVirtualKey(0x09, shift: true, ctrl: true, alt: false));
        Assert.Null(WidgetKeys.FromVirtualKey(0x09, shift: false, ctrl: true, alt: true));
        Assert.Equal(WidgetKey.Tab, WidgetKeys.FromVirtualKey(0x09, shift: false, ctrl: false, alt: false));
    }
}
