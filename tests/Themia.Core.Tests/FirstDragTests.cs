using Themia.Core.Shell;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-13060] The first press on a desktop icon that moves is its move ([S-12950]: no other widget moves outside edit mode), and
/// a slider's track acts on the release of a click or follows a drag.
/// </summary>
public sealed class FirstDragTests
{
    private static bool Moves(bool isIcon, bool typing = false, bool editMode = false, bool preview = false, bool leftButton = true)
        => CardGestures.MovesLocked(editMode, preview, leftButton, isIcon, typing);

    [Fact]
    public void S13060_a_desktop_icon_moves_on_the_first_press_but_not_from_its_rename_box()
    {
        Assert.True(Moves(isIcon: true));
        Assert.False(Moves(isIcon: true, typing: true));
        Assert.False(Moves(isIcon: true, leftButton: false));
        Assert.False(Moves(isIcon: true, preview: true));
        Assert.False(Moves(isIcon: true, editMode: true));   // the edit press moves it there
    }

    [Fact]
    public void S12950_no_other_widget_moves_by_a_press_outside_edit_mode()
        => Assert.False(Moves(isIcon: false));

    [Fact]
    public void S13060_the_first_press_after_another_app_never_takes_the_foreground_while_it_is_held()
    {
        // The lease the press asks for waits for the release: activating the surface mid-press takes the pointer from the move.
        Assert.Equal(ForegroundStep.AfterPress, PressForeground.When(isForeground: false, mayTake: true, pressHeld: true, shellDrag: false));
    }

    [Fact]
    public void S13060_one_drag_threshold_for_the_card_and_the_parts_that_wait_for_the_release()
    {
        Assert.Equal(PressGesture.DragThreshold, CardGestures.DragThreshold);
        Assert.False(CardGestures.Travelled(PressGesture.DragThreshold - 0.5, 0));
        Assert.True(CardGestures.Travelled(0, -PressGesture.DragThreshold));

        var track = new TrackPress();
        track.Press(10, 10);
        Assert.Equal(TrackStep.Wait, track.Move(10 + PressGesture.DragThreshold - 0.5, 10));
        Assert.Equal(TrackStep.Follow, track.Move(10 + PressGesture.DragThreshold, 10));
    }

    [Fact]
    public void S13060_a_click_on_a_track_jumps_on_the_release_where_it_was_pressed()
    {
        var track = new TrackPress();
        track.Press(40, 6);
        Assert.True(track.Pending);
        Assert.Equal(TrackStep.Wait, track.Move(41, 6));
        Assert.Equal(TrackStep.Click, track.Release());
        Assert.Equal((40d, 6d), track.At);
        Assert.False(track.Pending);
    }

    [Fact]
    public void S13060_a_track_press_whose_pointer_was_taken_does_nothing()
    {
        var track = new TrackPress();
        track.Press(40, 6);
        track.Lost();
        Assert.False(track.Pending);
        Assert.Equal(TrackStep.Wait, track.Release());
        Assert.Equal(TrackStep.Wait, track.Move(80, 6));
    }

    [Fact]
    public void S13060_a_track_press_dragged_follows_the_pointer_as_a_slider_does()
    {
        var track = new TrackPress();
        track.Press(40, 6);
        Assert.Equal(TrackStep.Follow, track.Move(48, 6));
        Assert.Equal(TrackStep.Follow, track.Move(52, 6));
        Assert.True(track.Following);
        Assert.Equal(TrackStep.Follow, track.Move(41, 6));
        Assert.Equal(TrackStep.Follow, track.Release());
        Assert.False(track.Following);
    }

    [Fact]
    public void S13060_a_track_with_no_press_does_nothing()
    {
        var track = new TrackPress();
        Assert.Equal(TrackStep.Wait, track.Move(100, 100));
        Assert.Equal(TrackStep.Wait, track.Release());
    }

    [Theory]
    [InlineData(10, 0)]      // the thumb's middle at the start
    [InlineData(0, 0)]       // before it: clamped
    [InlineData(100, 50)]
    [InlineData(190, 100)]   // the thumb's middle at the end
    [InlineData(200, 100)]
    [InlineData(55.5, 25)]   // 45.5 / 180 = 25.28 %: the nearest whole step
    public void S13060_a_click_on_a_slider_track_lands_where_winui_puts_the_thumb(double offset, double value)
        => Assert.Equal(value, SliderTrack.ValueAt(offset, length: 200, thumb: 20, minimum: 0, maximum: 100, step: 1));

    [Fact]
    public void S13060_a_slider_track_click_keeps_its_steps_its_direction_and_its_ends()
    {
        Assert.Equal(30, SliderTrack.ValueAt(73, length: 200, thumb: 20, minimum: 0, maximum: 100, step: 10));
        Assert.Equal(100, SliderTrack.ValueAt(10, length: 200, thumb: 20, minimum: 0, maximum: 100, step: 1, reversed: true));
        Assert.Equal(5, SliderTrack.ValueAt(double.NaN, length: 200, thumb: 20, minimum: 5, maximum: 100, step: 1));
        Assert.Equal(5, SliderTrack.ValueAt(50, length: 200, thumb: 20, minimum: 5, maximum: 5, step: 1));
        Assert.Equal(0, SliderTrack.ValueAt(10, length: 10, thumb: 20, minimum: 0, maximum: 100, step: 1));
    }
}
