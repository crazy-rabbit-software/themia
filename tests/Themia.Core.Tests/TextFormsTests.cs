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
            return (wide + (form.Lead ? lead : 0), (lines * step.LineHeight) - 12 + (form.Under ? 20 : 0));
        })
        {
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

    [Fact]
    public void S20761_a_card_with_room_draws_the_lead_and_the_line_under_and_the_least_neither()
    {
        var least = TextForms.Fit(Of("Water", under: true, lead: 28), 50, 20).Form;
        Assert.False(least.Lead || least.Under);

        var large = TextForms.Fit(Of("Water the plants", under: true, lead: 28), 400, 400).Form;
        Assert.True(large.Lead && large.Under);
    }
}
