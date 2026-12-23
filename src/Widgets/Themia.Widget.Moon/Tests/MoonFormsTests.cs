using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>[S-20780] The moon in every box: its picture always, its words as they fit.</summary>
public sealed class MoonFormsTests
{
    private static readonly double[] Sides = [20, 24, 30, 40, 48, 60, 80, 100, 110, 160, 200, 240, 300, 400, 600, 800, 2000];

    [Theory]
    [InlineData(20, 20, MoonForm.Disc)]
    [InlineData(40, 40, MoonForm.Disc)]
    [InlineData(20, 80, MoonForm.Disc)]
    [InlineData(80, 20, MoonForm.ShareLine)]
    [InlineData(600, 20, MoonForm.Line)]
    [InlineData(60, 60, MoonForm.ShareStack)]
    [InlineData(160, 60, MoonForm.NameBeside)]
    [InlineData(300, 60, MoonForm.Row)]
    [InlineData(400, 400, MoonForm.Stack)]
    [InlineData(800, 200, MoonForm.Beside)]
    [InlineData(200, 800, MoonForm.Stack)]
    public void S20780_the_picture_stands_with_the_words_its_card_holds(double width, double height, MoonForm form)
        => Assert.Equal(form, MoonForms.Fit(MoonForms.Words(Locale.En), width, height).Form);

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ta)]
    public void S20780_every_form_stands_legible_inside_its_insets_and_a_larger_card_never_says_less(Locale locale)
    {
        var words = MoonForms.Words(locale);
        foreach (var width in Sides)
        {
            foreach (var height in Sides)
            {
                var said = -1;
                for (var grown = 1.0; grown < 6; grown *= 1.3)
                {
                    var (w, h) = (width * grown, height * grown);
                    var fit = MoonForms.Fit(words, w, h);
                    var need = MoonForms.Need(words, fit.Form);
                    Assert.True((need.Width * fit.Scale) + (2 * fit.InsetX) <= w + 0.01 && (need.Height * fit.Scale) + (2 * fit.InsetY) <= h + 0.01, $"{locale} {w}x{h}");
                    Assert.True(FormFit.Legible(need, fit.Scale), $"{locale} {w}x{h}: {fit}");
                    Assert.True(need.Detail >= said, $"{locale} {w}x{h}: {need.Detail} after {said}");
                    said = need.Detail;
                }
            }
        }
    }

    [Fact]
    public void S20780_a_new_card_is_the_item_it_always_was()
    {
        var natural = MoonLayout.Sizing(new MoonConfig()).Natural;
        Assert.Equal(MoonForm.Row, MoonForms.Fit(MoonForms.Words(Locale.En), natural.Width, natural.Height).Form);
    }
}
