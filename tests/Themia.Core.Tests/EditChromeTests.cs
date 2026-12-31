using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23580]..[S-23592] What edit mode shows, how it comes and goes, and what a click does to a widget's settings.</summary>
public sealed class EditChromeTests
{
    [Fact]
    public void S24390_while_a_view_is_added_edit_mode_draws_nothing_and_its_end_is_the_locked_desktop()
    {
        var adds = EditChrome.Wanted(editing: true, holds: false, addsView: true);

        Assert.Equal(new EditChromeLook(1, 0, 0, 0, 0, 0), adds);
        Assert.Equal(EditChromeLook.None, EditChrome.Wanted(editing: false, holds: false, addsView: true));

        // The bar slides away as fast as it does for a move, and back.
        Assert.Equal(EditChrome.AsideMs, EditChrome.Ms(adds));
    }

    [Fact]
    public void S23580_a_gesture_leaves_the_centre_lines_and_the_held_widgets_marks_alone()
    {
        Assert.Equal(EditChromeLook.Whole, EditChrome.Wanted(editing: true, holds: false));

        var held = EditChrome.Wanted(editing: true, holds: true);
        Assert.Equal(new EditChromeLook(Editing: 1, Bar: 0, Grid: 0, Centre: 1, Marks: 1, OtherMarks: 0), held);
    }

    [Fact]
    public void S24884_a_lasso_takes_the_bar_out_of_its_way_as_a_move_does_and_leaves_the_grid_and_the_marks()
    {
        var lassos = EditChrome.Wanted(editing: true, holds: false, lassos: true);
        Assert.Equal(EditChromeLook.Whole with { Bar = 0 }, lassos);
        Assert.Equal(EditChrome.AsideMs, EditChrome.Ms(lassos));
        Assert.Equal(EditChromeLook.None, EditChrome.Wanted(editing: false, holds: false, lassos: true));
    }

    [Fact]
    public void S24183_an_appearance_page_leaves_the_bar_alone_and_a_gesture_shows_what_it_always_does()
    {
        var judged = EditChrome.Wanted(editing: true, holds: false, judgesLook: true);
        Assert.Equal(new EditChromeLook(Editing: 1, Bar: 1, Grid: 0, Centre: 0, Marks: 0, OtherMarks: 0), judged);
        Assert.Equal(EditChrome.Wanted(editing: true, holds: true), EditChrome.Wanted(editing: true, holds: true, judgesLook: true));
        Assert.Equal(EditChromeLook.None, EditChrome.Wanted(editing: false, holds: false, judgesLook: true));

        // Dropped with the page still open, edit mode itself never dips.
        for (var ms = 0.0; ms <= EditChrome.AsideMs; ms += 10)
        {
            Assert.Equal(1, EditChrome.At(EditChrome.Wanted(editing: true, holds: true), judged, ms).Editing);
        }
    }

    [Fact]
    public void S24183_the_appearance_page_and_the_selections_appearance_tab_judge_the_look_and_nothing_else()
    {
        Assert.True(OpenFlyout.Of(SettingsPageId.Appearance).JudgesLook(tab: "any"));
        Assert.True(OpenFlyout.Selection.JudgesLook("appearance"));
        Assert.False(OpenFlyout.Selection.JudgesLook("style"));
        Assert.False(OpenFlyout.Selection.JudgesLook(null));
        Assert.All(Enum.GetValues<SettingsPageId>().Where(p => p != SettingsPageId.Appearance), p => Assert.False(OpenFlyout.Of(p).JudgesLook("appearance")));
        Assert.All(new[] { OpenFlyout.None, OpenFlyout.Gallery, OpenFlyout.Icons }, o => Assert.False(o.JudgesLook("appearance")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S23580_the_locked_desktop_shows_none_of_it_whatever_is_held(bool holds)
        => Assert.Equal(EditChromeLook.None, EditChrome.Wanted(editing: false, holds));

    [Fact]
    public void S23588_a_widget_near_the_held_one_shows_its_marks_as_strongly_as_the_local_grid_there()
    {
        var held = EditChrome.Wanted(editing: true, holds: true);
        Assert.Equal(1, held.MarksOf(held: true, near: 0));
        Assert.Equal(0.6, held.MarksOf(held: false, near: 0.6));
        Assert.Equal(0, held.MarksOf(held: false, near: 0));
        Assert.Equal(0, held.MarksOf(held: false, near: double.NaN));
        Assert.Equal(1, EditChromeLook.Whole.MarksOf(held: false, near: 0));

        // Let go: from its strength up to whole, never below it.
        for (var ms = 0.0; ms <= EditChrome.ComeMs; ms += 25)
        {
            Assert.True(EditChrome.At(held, EditChromeLook.Whole, ms).MarksOf(held: false, near: 0.6) >= 0.6);
        }
    }

    [Fact]
    public void S23582_every_part_starts_where_it_is_drawn_and_ends_where_it_belongs()
    {
        var half = new EditChromeLook(0.4, 0.4, 0.4, 0.4, 0.4, 0.4);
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
    public void S23590_S23753_the_first_click_selects_and_every_one_after_flips_the_settings_however_quick()
    {
        var view = ViewState.Create("view");
        var (selection, open) = (new WidgetSelection(), false);

        // A click as the card and the surface go through it: what the press selects closes another widget's settings.
        bool Click(string id)
        {
            var kept = !selection.Press(view, id);
            open &= kept;
            if (kept)
            {
                open ^= selection.FlipsSettings(view, id);
                selection.Click(view, id);
            }

            return open;
        }

        // Owner, 2026-12-25: "i have to click twice for it to toggle": the click soon after one that flipped them did nothing.
        Assert.Equal([false, true, false, true, false, true], Enumerable.Range(0, 6).Select(_ => Click("clock")));

        // Another widget starts over, and one of several is narrowed to first.
        Assert.Equal([false, true], [Click("notes"), Click("notes")]);
        selection.Replace(view.Id, ["clock", "notes"]);
        open = false;
        Assert.Equal([false, true], [Click("clock"), Click("clock")]);
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(4.9, -4.9, false)]
    [InlineData(5, 0, true)]
    [InlineData(0, -5, true)]
    public void S23754_a_press_in_edit_mode_is_a_move_from_half_a_cell_on(double dx, double dy, bool moves)
        => Assert.Equal(moves, CardGestures.MovesInEdit(dx, dy));
}
