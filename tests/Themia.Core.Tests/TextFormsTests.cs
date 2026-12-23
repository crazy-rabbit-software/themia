using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20760] [S-20761] Words that wrap to their card and fill it, measured here at 10 a letter.</summary>
public sealed class TextFormsTests
{
    private const double Letter = 10;

    private static readonly double[] Sides = [20, 24, 30, 40, 48, 60, 80, 100, 110, 160, 200, 240, 300, 400, 600, 800, 2000];

    /// <summary>The lines <paramref name="text"/> takes set at a width, a word never broken.</summary>
    private static (double Width, int Lines) Wrap(string text, double set)
    {
        var (lines, used, widest) = (1, 0.0, 0.0);
        foreach (var word in text.Split(' '))
        {
            var wide = word.Length * Letter;
            var next = used > 0 ? used + Letter + wide : wide;
            if (used > 0 && next > set + 0.01)
            {
                (lines, next) = (lines + 1, wide);
            }

            (used, widest) = (next, Math.Max(widest, next));
        }

        return (widest, lines);
    }

    private static TextMeasure Of(string text, bool under = false, double lead = 0)
    {
        var step = FamilyType.Title;
        return new TextMeasure(step, under ? 14 : 0, false, text.Split(' ').Max(w => w.Length) * Letter, text.Length * Letter, (form, set) =>
        {
            var (wide, lines) = Wrap(text, set);
            return (wide + (form.Lead && !form.Over ? lead : 0), (lines * step.LineHeight) - 12 + (form.Under ? 20 : 0) + (form.Over ? 28 : 0));
        })
        {
            First = text.Split(' ')[0].Length * Letter,
            Lead = lead,
            Glyph = lead > 0 ? 20 : 0,
        };
    }

    private const string Long = "the best time to plant a tree was twenty years ago the second best time is now";

    [Fact]
    public void S20760_a_text_is_set_at_the_width_it_is_largest_at()
    {
        (double, double) At(double set)
        {
            var (wide, lines) = Wrap(Long, set);
            return (wide, lines * 28.0);
        }

        foreach (var (width, height) in new[] { (400.0, 400.0), (800.0, 60.0), (120.0, 600.0) })
        {
            var set = TextFill.Fit(width, height, 60, Long.Length * Letter, At);
            var best = Enumerable.Range(6, Long.Length).Max(n => At(n * Letter) is var (w, h) ? Math.Min(width / w, height / h) : 0);
            Assert.InRange(set.Scale, best * 0.93, best + 0.001);
        }
    }

    [Fact]
    public void S20760_the_lines_of_its_own_card_are_kept_while_the_text_is_about_as_large_there()
    {
        static (double, double) At(double set) => Wrap(Long, set) is var (w, l) ? (w, l * 28.0) : default;
        var own = TextFill.Fit(300, 112, 60, 780, At, held: 200, hold: 0.5);
        Assert.Equal(200, own.Width);
        Assert.NotEqual(200, TextFill.Fit(2000, 40, 60, 780, At, held: 200, hold: 0.9).Width);
    }

    [Fact]
    public void S20760_a_script_without_spaces_breaks_at_any_character()
    {
        Assert.Equal(["Buy", "milk"], TextFill.Words("Buy  milk"));
        Assert.Equal(["今", "日", "OK"], TextFill.Words("今日OK"));
    }

    [Theory]
    [InlineData("Focus", 20, 20, TextShape.Glyph)]
    [InlineData("Focus", 80, 20, TextShape.Upright)]
    [InlineData("Focus", 20, 80, TextShape.Turned)]
    [InlineData("Donaudampfschifffahrt", 20, 80, TextShape.CutTurned)]
    [InlineData("Donaudampfschifffahrt", 60, 160, TextShape.Cut)]
    [InlineData(Long, 40, 40, TextShape.Cut)]
    [InlineData(Long, 60, 100, TextShape.Cut)]
    [InlineData(Long, 47, 300, TextShape.Cut)]
    [InlineData("Focus", 800, 800, TextShape.Upright)]
    [InlineData(Long, 160, 20, TextShape.Cut)]
    [InlineData(Long, 400, 400, TextShape.Upright)]
    [InlineData(Long, 200, 800, TextShape.Upright)]
    public void S20761_the_words_are_whole_wherever_they_are_read(string text, double width, double height, TextShape shape)
        => Assert.Equal(shape, TextForms.Fit(Of(text), width, height).Form.Shape);

    [Theory]
    [InlineData("Focus")]
    [InlineData("Water the plants")]
    [InlineData(Long)]
    public void S20761_every_box_is_legible_and_a_text_is_cut_only_where_it_would_stand_under_the_floor(string text)
    {
        var measure = Of(text, under: true, lead: 28);
        foreach (var width in Sides)
        {
            foreach (var height in Sides)
            {
                var plan = TextForms.Fit(measure, width, height);
                var name = $"{width}x{height}: {plan}";
                if (plan.Form.Shape == TextShape.Glyph)
                {
                    continue;
                }

                Assert.True(plan.Scale * measure.Step.FontSize >= ScaleFloor.Text - LayoutMath.Tolerance, name);
                Assert.True(!plan.Form.Turned || (width < TextForms.TurnWithin && plan.Form is { Lead: false, Under: false }), name);
                Assert.True(!plan.Form.Under || plan.Scale * measure.Under >= ScaleFloor.Text - LayoutMath.Tolerance, name);
                var (along, across) = plan.Form.Turned ? (height, width) : (width, height);
                if (plan.Form.Cuts)
                {
                    // Nowhere whole: on one line and at its longest word it is under the floor both ways up.
                    var set = TextFill.Fit(width - (2 * FamilySpace.InsetAt(width)), height - (2 * FamilySpace.InsetAt(height)), measure.Least, measure.Whole, at => measure.Block(new TextForm(TextShape.Upright), at));
                    Assert.True(set.Scale * measure.Step.FontSize < ScaleFloor.Text, name);
                    Assert.True(plan.Lines >= 1, name);
                    continue;
                }

                var (wide, tall) = measure.Block(plan.Form, plan.Set);
                Assert.True((wide * plan.Scale) + (2 * plan.Along) <= along + 0.01 && (tall * plan.Scale) + (2 * plan.Across) <= across + 0.01, name);
            }
        }
    }

    [Theory]
    [InlineData("Focus")]
    [InlineData(Long)]
    [InlineData(Long + " " + Long + " " + Long)]
    public void S20766_from_its_own_card_up_a_face_keeps_every_part_and_its_size(string text)
    {
        var measure = Of(text, under: true, lead: 28) with { Natural = (240, 120) };
        foreach (var (width, height) in new[] { (240.0, 120.0), (240.0, 200.0), (400.0, 120.0), (400.0, 400.0), (2000.0, 2000.0) })
        {
            var plan = TextForms.Fit(measure, width, height);
            Assert.True(plan.Form is { Under: true, Lead: true, Turned: false }, $"{width}x{height}: {plan}");
            Assert.True(plan.Scale >= 0.97, $"{width}x{height}: {plan}");
            Assert.True(!plan.Form.Cuts || plan.Lines >= 3, $"{width}x{height}: {plan}");
        }
    }

    /// <summary>[S-20767] The words never shrink and no part leaves as the card grows; the columns that may turn them stand apart, and lines kept from a card's own cost 3 % at most.</summary>
    [Theory]
    [InlineData("Focus")]
    [InlineData("Water the plants")]
    [InlineData(Long)]
    [InlineData(Long + " " + Long + " " + Long)]
    public void S20767_a_larger_card_never_draws_the_words_smaller_and_never_says_less(string text)
    {
        foreach (var measure in new[] { Of(text), Of(text, under: true) with { Natural = (240, 120) }, Of(text, under: true, lead: 28) with { Natural = (240, 120) }, Of(text, lead: 28) with { Natural = (240, 52), Shrinks = true } })
        {
            GrowthWalk.Over((width, height) =>
            {
                var plan = TextForms.Fit(measure, width, height);
                var said = plan.Form.Shape != TextShape.Glyph;
                return width < TextForms.TurnWithin ? (0, 0, 0) : (said ? 1 : 0, said ? plan.Scale : 0, (said ? 1 : 0) | (plan.Form.Under ? 2 : 0) | (plan.Form.Lead ? 4 : 0));
            }, slack: 0.03);
        }
    }

    /// <summary>[S-20766] Under its own card a text that is cut there keeps its size, cut, while two lines and the line under stand; then it shrinks a little at a time.</summary>
    [Fact]
    public void S20766_a_long_text_does_not_jump_from_large_and_cut_to_small_and_whole()
    {
        var measure = Of(Long + " " + Long + " " + Long, under: true) with { Natural = (285, 124) };
        // Its own card's three lines fill it, as a quote that is whole there does.
        var own = TextForms.Fit(measure, 285, 124);
        Assert.Equal((100 / 92.0, true, 3), (own.Scale, own.Form.Cuts, own.Lines));
        var last = 1.0;
        for (var height = 124.0; height >= 40; height--)
        {
            var plan = TextForms.Fit(measure, 284, height);
            Assert.True(height < 100 || plan is { Scale: 1, Form: { Under: true, Cuts: true }, Lines: >= 2 }, $"{height}: {plan}");
            Assert.InRange(plan.Scale, last - 0.03, last + 0.001);
            last = plan.Scale;
        }
    }

    /// <summary>[S-20761] A text cut by its lines ends at a whole word that stands there with the ellipsis, never inside one.</summary>
    [Theory]
    [InlineData("The weather where the family lives", 1, 80, "The\u2026")]
    [InlineData("The weather where the family lives", 2, 80, "The weather\u2026")]
    [InlineData("Well, now then", 1, 50, "Well\u2026")]
    [InlineData("Weather", 1, 40, "")]
    public void S20761_a_cut_ends_at_a_word_that_stands_with_the_ellipsis(string text, int lines, double width, string drawn)
        => Assert.Equal(drawn, TextFill.Cut(text, words => Wrap(words, width).Lines <= lines, last => last.Length * Letter <= width));

    /// <summary>[S-20761] A long narrow column whose words would stand in it only under the floor says its line turned, not its first word cut.</summary>
    [Fact]
    public void S20761_a_column_too_narrow_to_read_its_words_upright_turns_the_line_whole()
    {
        var measure = Of("The weather where we live") with { Inset = FormGrowth.NoInset };
        Assert.Equal(TextShape.Turned, TextForms.Fit(measure, 28, 190).Form.Shape);
    }

    [Theory]
    [InlineData("We are knowledgeable folk", 50, "We are\u2026")]
    [InlineData("What we", 100, "What we")]
    [InlineData("Incomprehensible things", 50, "")]
    public void S20761_a_cut_text_ends_before_the_first_word_no_line_holds(string text, double width, string drawn)
        => Assert.Equal(drawn, TextFill.Held(text, word => word.Length * Letter <= width));

    [Fact]
    public void S20761_a_card_with_room_draws_the_lead_and_the_line_under_and_the_least_neither()
    {
        var least = TextForms.Fit(Of("Water", under: true, lead: 28), 50, 20).Form;
        Assert.False(least.Lead || least.Under);

        var large = TextForms.Fit(Of("Water the plants", under: true, lead: 28), 400, 400).Form;
        Assert.True(large.Lead && large.Under);
    }
}
