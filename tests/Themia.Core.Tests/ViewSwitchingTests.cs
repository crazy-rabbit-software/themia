using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-904] [S-25035]..[S-25041] Another view by key, wheel, swipe, or held at a side edge.</summary>
public sealed class ViewSwitchingTests
{
    private const int VkLeft = 0x25, VkUp = 0x26, VkRight = 0x27;

    // ---- keys ------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0x31, false, true, false, 1, 0)]
    [InlineData(0x39, false, true, false, 9, 0)]
    [InlineData(0x63, false, true, false, 3, 0)] // the keypad's 3
    [InlineData(VkLeft, false, false, true, 0, -1)]
    [InlineData(VkRight, false, false, true, 0, 1)]
    public void S904_S25035_ctrl_and_a_digit_or_alt_and_an_arrow(int vk, bool shift, bool ctrl, bool alt, int number, int step)
        => Assert.Equal(new ViewKey(number, step), ViewKeys.Decide(vk, shift, ctrl, alt));

    [Theory]
    [InlineData(0x30, false, true, false)] // Ctrl+0
    [InlineData(0x31, false, false, false)] // a digit typed
    [InlineData(0x31, false, true, true)] // AltGr+1
    [InlineData(0x31, true, true, false)]
    [InlineData(VkLeft, false, false, false)]
    [InlineData(VkLeft, false, true, false)] // moves the focus without the selection
    [InlineData(VkLeft, true, false, true)]
    [InlineData(VkUp, false, false, true)]
    public void S25035_nothing_else_is_a_view_key(int vk, bool shift, bool ctrl, bool alt)
        => Assert.Null(ViewKeys.Decide(vk, shift, ctrl, alt));

    [Fact]
    public void S25035_no_widget_has_a_use_for_a_view_key()
    {
        foreach (var vk in Enumerable.Range(0x31, 9).Concat(Enumerable.Range(0x61, 9)))
        {
            Assert.Null(Widgets.WidgetKeys.FromVirtualKey(vk, shift: false, ctrl: true, alt: false));
        }

        Assert.Null(Widgets.WidgetKeys.FromVirtualKey(VkLeft, shift: false, ctrl: false, alt: true));
        Assert.Null(Widgets.WidgetKeys.FromVirtualKey(VkRight, shift: false, ctrl: false, alt: true));
    }

    // ---- which view ------------------------------------------------------------------------------

    private static AppState Three()
    {
        List<ViewState> views = [ViewState.Create("a"), ViewState.Create("b"), ViewState.Create("c")];
        var state = new AppState { Views = views, ActiveViewId = views[0].Id };
        state.ShowViewOn("m1", views[0].Id);
        return state;
    }

    [Fact]
    public void S25036_a_step_goes_round_as_the_bars_wheel_does()
    {
        var state = Three();
        Assert.Equal(state.Views[1].Id, ViewBarRules.StepOn(state, "m1", 1));
        Assert.Equal(state.Views[2].Id, ViewBarRules.StepOn(state, "m1", -1));
        state.ShowViewOn("m1", state.Views[2].Id);
        Assert.Equal(state.Views[0].Id, ViewBarRules.StepOn(state, "m1", 1));
    }

    [Fact]
    public void S25036_a_view_the_bar_leaves_out_is_stepped_over_while_the_bar_shows()
    {
        var state = Three();
        ViewBarRules.Update(state, "m1", bar => bar.VisibleViews = [state.Views[0].Id, state.Views[2].Id]);
        Assert.Equal(state.Views[2].Id, ViewBarRules.StepOn(state, "m1", 1));
        ViewBarRules.Update(state, "m1", bar => bar.Hidden = true);
        Assert.Equal(state.Views[1].Id, ViewBarRules.StepOn(state, "m1", 1));
    }

    [Fact]
    public void S25036_one_view_alone_is_nowhere_to_go()
    {
        var view = ViewState.Create("a");
        Assert.Null(ViewBarRules.StepOn(new AppState { Views = [view], ActiveViewId = view.Id }, "m1", 1));
    }

    // ---- the sideways wheel ----------------------------------------------------------------------

    /// <summary>The views a run of events shows, one event every <paramref name="every"/> milliseconds from <paramref name="from"/>.</summary>
    private static List<int> Run(ViewSwipe swipe, IEnumerable<double> deltas, double from = 1000, double every = 12)
        => [.. deltas.Select((d, i) => swipe.Wheel(d, sideways: true, from + (i * every))).Where(s => s != 0)];

    /// <summary>What a touchpad sends for one swipe: the fingers' push, then a long run-out that dies down.</summary>
    private static IEnumerable<double> Pushed(int sign = 1)
    {
        foreach (var d in new double[] { 4, 12, 30, 55, 80, 96, 90 })
        {
            yield return sign * d;
        }

        for (double d = 85; d >= 1; d *= 0.94)
        {
            yield return sign * Math.Round(d);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void S25037_one_swipe_is_one_view_however_long_it_runs_out(int sign)
        => Assert.Equal([sign], Run(new ViewSwipe(), Pushed(sign)));

    [Fact]
    public void S25037_an_uneven_run_out_is_still_the_same_swipe()
        => Assert.Equal([1], Run(new ViewSwipe(), Pushed().Select((d, i) => i % 3 == 2 ? Math.Max(1, Math.Round(d / 3)) : d)));

    [Fact]
    public void S25037_a_tilt_is_one_view_and_held_over_it_stays_one()
    {
        var swipe = new ViewSwipe();
        Assert.Equal([1], Run(swipe, Enumerable.Repeat(120.0, 20), every: 90));
        Assert.Equal([1], Run(swipe, [120.0], from: 9000));
    }

    [Fact]
    public void S25037_after_a_pause_the_next_swipe_counts()
    {
        var swipe = new ViewSwipe();
        Assert.Equal([1], Run(swipe, Pushed()));
        Assert.Equal([1], Run(swipe, Pushed(), from: 5000));
    }

    [Fact]
    public void S25037_a_second_push_into_the_run_out_is_the_next_swipe()
        => Assert.Equal([1, 1], Run(new ViewSwipe(), Pushed().Take(40).Concat(Pushed())));

    [Fact]
    public void S25037_turned_round_it_goes_back()
        => Assert.Equal([1, -1], Run(new ViewSwipe(), Pushed().Take(20).Concat(Pushed(-1))));

    [Fact]
    public void S25037_fingers_that_scroll_do_not_swipe()
    {
        var swipe = new ViewSwipe();
        for (var i = 0; i < 60; i++)
        {
            Assert.Equal(0, swipe.Wheel(-30, sideways: false, 1000 + (i * 12)));
            Assert.Equal(0, swipe.Wheel(12, sideways: true, 1004 + (i * 12)));
        }
    }

    [Fact]
    public void S25037_a_small_touch_is_no_swipe_and_is_forgotten()
    {
        var swipe = new ViewSwipe();
        Assert.Empty(Run(swipe, [20, 30, 20]));
        Assert.Empty(Run(swipe, [30, 30, 20], from: 3000));
        Assert.Equal(0, swipe.Wheel(double.NaN, sideways: true, 3100));
    }

    // ---- two fingers -----------------------------------------------------------------------------

    private static List<int> Drag(TouchSwipe touch, double dx, double dy, params uint[] fingers)
    {
        var shown = new List<int>();
        for (var i = 1; i <= 20; i++)
        {
            shown.AddRange(fingers.Select(f => touch.Move(f, (f * 100) + (dx * i / 20), 300 + (dy * i / 20))).Where(s => s != 0));
        }

        return shown;
    }

    [Theory]
    [InlineData(-200, 1)]
    [InlineData(200, -1)]
    public void S25038_two_fingers_to_the_left_show_the_next_view_once(double dx, int step)
    {
        var touch = new TouchSwipe();
        Assert.False(touch.Press(1, 100, 300));
        Assert.True(touch.Press(2, 200, 300));
        Assert.Equal([step], Drag(touch, dx, 10, 1, 2));
    }

    [Fact]
    public void S25038_one_finger_three_or_two_that_go_up_or_apart_show_none()
    {
        var one = new TouchSwipe();
        _ = one.Press(1, 100, 300);
        Assert.Empty(Drag(one, -200, 0, 1));

        var three = new TouchSwipe();
        foreach (var finger in new uint[] { 1, 2, 3 })
        {
            _ = three.Press(finger, finger * 100, 300);
        }

        Assert.Empty(Drag(three, -200, 0, 1, 2, 3));

        var up = new TouchSwipe();
        _ = up.Press(1, 100, 300);
        _ = up.Press(2, 200, 300);
        Assert.Empty(Drag(up, -60, 200, 1, 2));

        var apart = new TouchSwipe();
        _ = apart.Press(1, 100, 300);
        _ = apart.Press(2, 200, 300);
        Assert.Equal(0, apart.Move(1, 0, 300));
        Assert.Equal(0, apart.Move(2, 300, 300));
    }

    [Fact]
    public void S25038_what_the_first_finger_drew_alone_is_no_part_of_it_and_a_lift_ends_it()
    {
        var touch = new TouchSwipe();
        _ = touch.Press(1, 400, 300);
        _ = touch.Move(1, 100, 300);
        _ = touch.Press(2, 200, 300);
        Assert.Equal(0, touch.Move(2, 140, 300));
        touch.Release(2);
        Assert.True(touch.Press(3, 300, 300));
        Assert.Empty(Drag(touch, -200, 0, 1, 3)); // one finger never left
        touch.Release(1);
        touch.Release(3);
        _ = touch.Press(1, 100, 300);
        _ = touch.Press(2, 200, 300);
        Assert.Equal([1], Drag(touch, -200, 0, 1, 2));
    }

    // ---- the side edges --------------------------------------------------------------------------

    private static readonly DeviceRect Main = new(0, 0, 1920, 1080);
    private static readonly DeviceRect Work = new(0, 0, 1920, 1032);

    [Theory]
    [InlineData(0, -1)]
    [InlineData(11, -1)]
    [InlineData(12, 0)]
    [InlineData(960, 0)]
    [InlineData(1907, 0)]
    [InlineData(1908, 1)]
    [InlineData(1919, 1)]
    [InlineData(1920, 0)] // off the display
    public void S25039_the_edge_is_the_last_few_pixels_of_the_display(double x, int side)
        => Assert.Equal(side, ViewEdge.Side(Main, Work, [Main], x, 500, 1));

    [Fact]
    public void S25039_an_edge_towards_a_display_beside_it_is_the_way_there()
    {
        // A smaller display right of it, at its foot: above that one the edge is a view's.
        DeviceRect[] displays = [Main, new(1920, 400, 1280, 720)];
        Assert.Equal(0, ViewEdge.Side(Main, Work, displays, 1915, 500, 1));
        Assert.Equal(1, ViewEdge.Side(Main, Work, displays, 1915, 300, 1));
        Assert.Equal(-1, ViewEdge.Side(Main, Work, displays, 3, 500, 1));
        Assert.Equal(0, ViewEdge.Side(displays[1], displays[1], displays, 1925, 500, 1));
    }

    [Fact]
    public void S25039_a_taskbar_at_the_side_moves_the_edge_in_and_the_scale_widens_it()
    {
        var work = new DeviceRect(64, 0, 1856, 1080);
        Assert.Equal(-1, ViewEdge.Side(Main, work, [Main], 70, 500, 1));
        Assert.Equal(0, ViewEdge.Side(Main, work, [Main], 80, 500, 1));
        Assert.Equal(-1, ViewEdge.Side(Main, Work, [Main], 20, 500, 2));
    }

    // ---- the keys, where they are shown ----------------------------------------------------------

    [Fact]
    public void S25041_the_first_nine_views_have_a_key()
    {
        Assert.Null(ViewSwitchRules.NumberKey(0));
        Assert.Null(ViewSwitchRules.NumberKey(10));
        Assert.Equal("Ctrl+1", KeyChordText.Format(ViewSwitchRules.NumberKey(1)!.Value, Locale.En));
        Assert.Equal("Strg+9", KeyChordText.Format(ViewSwitchRules.NumberKey(9)!.Value, Locale.De));
        Assert.Equal("Alt+\u2190", KeyChordText.Format(ViewSwitchRules.StepKey(-1), Locale.En));
        Assert.Equal("Alt+\u2192", KeyChordText.Format(ViewSwitchRules.StepKey(1), Locale.En));
    }

    [Theory]
    [InlineData(ViewBarLabels.IconAndText, 2, "Work (Ctrl+2)")]
    [InlineData(ViewBarLabels.IconOnly, 2, "Work (Ctrl+2)")]
    [InlineData(ViewBarLabels.IconAndText, 12, null)]
    [InlineData(ViewBarLabels.IconOnly, 12, "Work")]
    public void S25041_a_chips_tooltip_says_its_key(ViewBarLabels labels, int number, string? tip)
        => Assert.Equal(tip, ViewSwitchRules.ChipTip(labels, "Work", null, number));
}
