using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.Notes.Tests;

/// <summary>[S-20847] What a note shows at every size.</summary>
public sealed class NoteFormsTests
{
    [Theory]
    [InlineData(20, 20, NoteForm.Glance)]
    [InlineData(600, 20, NoteForm.Glance)]
    [InlineData(60, 160, NoteForm.Glance)]
    [InlineData(160, 60, NoteForm.Glance)]
    [InlineData(120, 240, NoteForm.Glance)]
    [InlineData(160, 80, NoteForm.Glance)]
    [InlineData(160, 120, NoteForm.Titled)]
    [InlineData(300, 230, NoteForm.Titled)]
    public void S20847_a_card_too_small_to_write_in_shows_the_notes_words(double w, double h, NoteForm form)
        => Assert.Equal(form, NoteForms.Fit(new HeadConfig(), w, h));

    [Fact]
    public void S20847_a_larger_note_never_goes_back_to_words_to_read()
    {
        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 800; h += 10)
            {
                var here = NoteForms.Fit(new HeadConfig(), w, h);
                Assert.True(NoteForms.Fit(new HeadConfig(), w + 10, h) <= here && NoteForms.Fit(new HeadConfig(), w, h + 10) <= here, $"{w}x{h}");
            }
        }
    }

    [Fact]
    public void S20853_a_heading_shrinks_to_its_longest_word_and_never_under_the_text()
    {
        Assert.Equal(20, NoteForms.HeadingSize(276, 8, 20, 14));
        Assert.Equal(16.5, NoteForms.HeadingSize(116, 7, 20, 14));
        Assert.Equal(14, NoteForms.HeadingSize(60, 8, 20, 14));
        Assert.Equal(20, NoteForms.HeadingSize(0, 8, 20, 14));
    }

    [Fact]
    public void S20853_a_long_heading_shrinks_in_a_low_card_and_a_short_one_does_not()
    {
        Assert.Equal(20, NoteForms.HeadingSizeIn(216, 73, 7, 20, 14));
        Assert.Equal(14, NoteForms.HeadingSizeIn(216, 73, 30, 20, 14));
        Assert.Equal(20, NoteForms.HeadingSizeIn(276, 400, 30, 20, 14));
        Assert.Equal(20, NoteForms.HeadingSizeIn(0, 0, 30, 20, 14));
    }

    [Theory]
    [InlineData(20, 20, false, GlanceWay.Letter, GlanceMark.None)]
    [InlineData(20, 80, false, GlanceWay.Turned, GlanceMark.None)]
    [InlineData(600, 20, false, GlanceWay.Row, GlanceMark.None)]
    [InlineData(100, 60, false, GlanceWay.Lines, GlanceMark.None)]
    [InlineData(20, 20, true, GlanceWay.Letter, GlanceMark.Alone)]
    [InlineData(40, 40, true, GlanceWay.Row, GlanceMark.Under)]
    [InlineData(40, 120, false, GlanceWay.Turned, GlanceMark.None)]
    [InlineData(20, 80, true, GlanceWay.Letter, GlanceMark.Under)]
    [InlineData(600, 20, true, GlanceWay.Row, GlanceMark.Beside)]
    public void S20854_the_words_stand_as_the_card_lets_them_and_the_mark_beside_them(double w, double h, bool unsaved, GlanceWay way, GlanceMark mark)
    {
        var plan = NoteGlance.Plan(w, h, 5, unsaved);
        Assert.Equal((way, mark), (plan.Way, plan.Mark));
        Assert.InRange(plan.Size, 9, 14);
    }

    [Fact]
    public void S20854_a_larger_card_never_holds_fewer_letters()
    {
        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 800; h += 10)
            {
                Assert.True(Letters(w + 10, h) >= Letters(w, h) - 0.001 && Letters(w, h + 10) >= Letters(w, h) - 0.001, $"{w}x{h}");
            }
        }

        // A first line of one long word: the letters of it in one line at the size it is set in, capped at the part of it that is worth a line.
        static double Letters(double w, double h)
        {
            var plan = NoteGlance.Plan(w, h, 5.5, unsaved: false);
            var room = plan.Way == GlanceWay.Turned ? h - (2 * plan.Over) : w - (2 * plan.Side);
            return plan.Way == GlanceWay.Letter ? 0 : Math.Min(5.5 * 0.85, room / plan.Size);
        }
    }

    [Fact]
    public void S20854_a_line_with_a_word_too_long_is_cut_at_its_end_and_never_inside_the_word()
    {
        GlanceLine[] note = [new("Oat milk", false, false), new("Donaudampfschiff", false, false)];
        Assert.True(NoteGlance.Wraps(note, 1, 12, 60));
        Assert.False(NoteGlance.Wraps(note, 2, 12, 60));
    }

    [Fact]
    public void S20854_the_words_are_the_notes_without_its_marks()
        => Assert.Equal(
            [new GlanceLine("Groceries", true, false), new GlanceLine("Oat milk", false, true), new GlanceLine("Bread", false, false)],
            NoteGlance.LinesOf("\n# **Groceries**\n- [x] Oat milk\n\n- [ ] Bread"));

    [Fact]
    public void S20847_the_text_starts_where_a_list_does_under_a_bar_and_in_the_inset_without_one()
    {
        Assert.Equal(5, NoteForms.TopOf(new HeadConfig(), bar: true));
        Assert.Equal(12, NoteForms.TopOf(new HeadConfig(), bar: false));
        Assert.Equal(12, NoteForms.TopOf(new HeadConfig { Place = HeadPlace.Bottom }, bar: true));
    }
}
