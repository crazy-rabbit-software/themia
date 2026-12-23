using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20602] [S-20603] What a widget shows at a size: the richest legible of its forms, at the largest scale its box holds.</summary>
public sealed class FormFitTests
{
    // A name and a value; the same stood up, its value larger; the value alone.
    private static readonly FormNeed[] Forms =
    [
        new(2, 200, 20, 14) { Cut = 150 },
        new(2, 100, 60, 14) { Reads = 28 },
        new(1, 40, 20, 14) { Centred = true },
    ];

    [Fact]
    public void S20602_the_richest_legible_form_is_taken_and_the_last_one_never_fails()
    {
        Assert.Equal(0, FormFit.Fit(Forms, 300, 30).Index);
        Assert.Equal(2, FormFit.Fit(Forms, 60, 30).Index);

        // Nothing is legible in it: the last is drawn all the same.
        var tiny = FormFit.Fit(Forms, 10, 10);
        Assert.Equal(2, tiny.Index);
        Assert.True(tiny.Scale > 0);
        Assert.Equal(-1, FormFit.Fit([], 100, 100).Index);
    }

    [Fact]
    public void S20602_of_two_forms_of_one_detail_the_one_that_reads_larger_wins()
    {
        Assert.Equal(1, FormFit.Fit(Forms, 400, 400).Index);
        Assert.Equal(0, FormFit.Fit(Forms, 800, 80).Index);
    }

    [Fact]
    public void S20602_the_scale_fills_one_axis_to_the_inset()
    {
        foreach (var (width, height) in new[] { (300.0, 100.0), (800, 800), (200, 800), (1600, 90), (60, 30) })
        {
            var fit = FormFit.Fit(Forms, width, height);
            var form = Forms[fit.Index];
            var across = form.Width * fit.Scale / (width - (2 * form.InsetAt(width)));
            var down = form.Height * fit.Scale / (height - (2 * form.InsetAt(height)));
            Assert.Equal(1, Math.Max(across, down), 6);
        }
    }

    [Fact]
    public void S20602_a_long_text_is_cut_rather_than_drawn_under_its_natural_size()
    {
        // 200 wide whole, 176 there: its natural size with the name cut, never 0.88.
        Assert.Equal(1, FormFit.ScaleOf(Forms[0], 200, 60));

        // Over its natural size it is whole.
        Assert.Equal(276.0 / 200, FormFit.ScaleOf(Forms[0], 300, 60), 6);
    }

    [Fact]
    public void S20602_a_glyph_has_its_own_floor()
    {
        var form = new FormNeed(1, 20, 20, 0, 16);
        Assert.True(FormFit.Legible(form, 0.75));
        Assert.False(FormFit.Legible(form, 0.7));
    }

    [Fact]
    public void S20603_the_inset_is_the_familys_on_a_card_and_less_on_a_small_one()
    {
        Assert.Equal(FamilySpace.LeastInset, FamilySpace.InsetAt(Least));
        Assert.Equal(5, FamilySpace.InsetAt(30), 6);
        Assert.Equal(FamilySpace.Inset, FamilySpace.InsetAt(60));
        Assert.Equal(FamilySpace.Inset, FamilySpace.InsetAt(3840));
        for (var length = 20.0; length < 400; length += 10)
        {
            Assert.True(FamilySpace.InsetAt(length + 10) >= FamilySpace.InsetAt(length));
            Assert.InRange(FamilySpace.CentredInsetAt(length), FamilySpace.LeastInset, FamilySpace.InsetAt(length) + 0.001);
            Assert.True(FamilySpace.Within(length + 10) > FamilySpace.Within(length));
        }
    }

    private const double Least = Themia.Sdk.WidgetSizing.Least;
}
