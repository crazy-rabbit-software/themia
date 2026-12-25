using Themia.Core.Geometry;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23580]..[S-23592] What edit mode shows, how it comes and goes, and what a click does to a widget's settings.</summary>
public sealed class EditChromeTests
{
    [Fact]
    public void S23580_a_gesture_leaves_the_centre_lines_and_the_held_widgets_marks_alone()
    {
        Assert.Equal(EditChromeLook.Whole, EditChrome.Wanted(editing: true, holds: false));

        var held = EditChrome.Wanted(editing: true, holds: true);
        Assert.Equal(new EditChromeLook(Bar: 0, Grid: 0, Centre: 1, Marks: 1, OtherMarks: 0), held);

        // The gallery's Not on view tab takes the icons moved onto it: it and its bar stay.
        Assert.Equal(held with { Bar = 1 }, EditChrome.Wanted(editing: true, holds: true, barTakesDrop: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S23580_the_locked_desktop_shows_none_of_it_whatever_is_held(bool holds)
        => Assert.Equal(EditChromeLook.None, EditChrome.Wanted(editing: false, holds, barTakesDrop: true));

    [Fact]
    public void S23582_every_part_starts_where_it_is_drawn_and_ends_where_it_belongs()
    {
        var half = new EditChromeLook(0.4, 0.4, 0.4, 0.4, 0.4);
        Assert.Equal(half, EditChrome.At(half, EditChromeLook.None, 0));
        Assert.Equal(EditChromeLook.None, EditChrome.At(half, EditChromeLook.None, EditChrome.GoMs));
        Assert.Equal(EditChromeLook.Whole, EditChrome.At(half, EditChromeLook.Whole, double.NaN));

        // Always toward its end, never past it.
        var before = 0.4;
        for (var ms = 10; ms <= EditChrome.ComeMs; ms += 10)
        {
            var now = EditChrome.At(half, EditChromeLook.Whole, ms).Bar;
            Assert.InRange(now, before, 1);
            before = now;
        }
    }

    [Fact]
    public void S23582_a_part_that_does_not_change_never_moves()
    {
        var held = EditChrome.Wanted(editing: true, holds: true);
        for (var ms = 0; ms <= EditChrome.AsideMs; ms += 10)
        {
            var at = EditChrome.At(EditChromeLook.Whole, held, ms);
            Assert.Equal(1, at.Centre, 12);
            Assert.Equal(1, at.Marks, 12);
        }
    }

    [Fact]
    public void S23582_it_steps_aside_as_fast_as_the_local_grid_comes_and_goes_faster_than_it_came()
    {
        Assert.Equal(LocalGrid.FadeInMs, EditChrome.Ms(EditChrome.Wanted(editing: true, holds: true)));
        Assert.Equal(EditChrome.ComeMs, EditChrome.Ms(EditChromeLook.Whole));
        Assert.True(EditChrome.Ms(EditChromeLook.None) < EditChrome.ComeMs);
    }

    [Fact]
    public void S23583_every_widgets_marks_fade_with_the_bar_never_twice()
    {
        var going = EditChrome.At(EditChromeLook.Whole, EditChromeLook.None, 60);
        Assert.InRange(going.Bar, 0.05, 0.95);
        Assert.Equal(going.Bar, going.Marks * going.OthersOnPlates, 12);
    }

    [Fact]
    public void S23583_the_bar_comes_from_past_the_top_edge()
    {
        Assert.Equal(-56, EditChrome.Lift(0, 56));
        Assert.Equal(-14, EditChrome.Lift(0.75, 56));
        Assert.Equal(0, EditChrome.Lift(1, 56));
    }

    [Fact]
    public void S23590_the_first_click_selects_and_each_one_after_flips_the_settings()
    {
        var clicks = new SettingsClicks();
        Assert.False(clicks.Flips("clock", selectedAlone: false, atMs: 0, doubleClickMs: 500));
        Assert.True(clicks.Flips("clock", selectedAlone: true, atMs: 2_000, doubleClickMs: 500));
        Assert.True(clicks.Flips("clock", selectedAlone: true, atMs: 4_000, doubleClickMs: 500));
    }

    [Fact]
    public void S23591_a_double_click_flips_once()
    {
        var clicks = new SettingsClicks();

        // On a selected widget: its second click does not undo the first; a click after the double-click's time does.
        Assert.True(clicks.Flips("clock", selectedAlone: true, atMs: 1_000, doubleClickMs: 500));
        Assert.False(clicks.Flips("clock", selectedAlone: true, atMs: 1_200, doubleClickMs: 500));
        Assert.True(clicks.Flips("clock", selectedAlone: true, atMs: 1_600, doubleClickMs: 500));

        // On another one: selected by the first click, opened by the second, a third changes nothing.
        Assert.False(clicks.Flips("notes", selectedAlone: false, atMs: 1_700, doubleClickMs: 500));
        Assert.True(clicks.Flips("notes", selectedAlone: true, atMs: 1_800, doubleClickMs: 500));
        Assert.False(clicks.Flips("notes", selectedAlone: true, atMs: 1_900, doubleClickMs: 500));
    }
}
