using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>[S-20780] The moon in every box: its picture always, its words as they fit.</summary>
public sealed class MoonFormsTests
{
    private static (double Width, double Height) Natural => (MoonLayout.Sizing(new MoonConfig()).Natural.Width, MoonLayout.Sizing(new MoonConfig()).Natural.Height);

    private static MoonFit Fit(double width, double height) => MoonForms.Fit(MoonForms.Words(Locale.En, text => 0.88 * HeroFit.Ems(text)), width, height, Natural, FormGrowth.InsetAt);

    [Theory]
    [InlineData(20, 20, MoonForm.Disc)]
    [InlineData(20, 80, MoonForm.Disc)]
    [InlineData(50, 20, MoonForm.ShareLine)]
    [InlineData(80, 20, MoonForm.ShareLine)]
    [InlineData(40, 40, MoonForm.ShareStack)]
    [InlineData(30, 400, MoonForm.ShareStack)]
    [InlineData(600, 20, MoonForm.Line)]
    [InlineData(90, 90, MoonForm.NameStack)]
    [InlineData(60, 160, MoonForm.NameTall)]
    [InlineData(160, 60, MoonForm.NameWrapped)]
    [InlineData(200, 50, MoonForm.NameBeside)]
    [InlineData(300, 60, MoonForm.Row)]
    [InlineData(300, 100, MoonForm.Beside)]
    [InlineData(400, 400, MoonForm.Stack)]
    [InlineData(800, 200, MoonForm.Beside)]
    [InlineData(200, 800, MoonForm.Stack)]
    public void S20780_the_picture_stands_with_the_words_its_card_holds(double width, double height, MoonForm form)
        => Assert.Equal(form, Fit(width, height).Form);

    /// <summary>[S-20780] The disc never shrinks and no word leaves as the card grows; the new card's row, a strip of heights, stands apart.</summary>
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ta)]
    public void S20780_a_larger_card_never_draws_a_smaller_moon_and_never_says_less(Locale locale)
    {
        var words = MoonForms.Words(locale);
        GrowthWalk.Over((width, height) =>
        {
            var fit = MoonForms.Fit(words, width, height, (double.PositiveInfinity, 0), FormGrowth.InsetAt);
            var (look, need) = (MoonForms.Of(fit.Form), MoonForms.Need(words, fit.Form));
            Assert.True((need.Width * fit.Scale) + (2 * fit.InsetX) <= width + 0.01 && (need.Height * fit.Scale) + (2 * fit.InsetY) <= height + 0.01, $"{locale} {width}x{height}: {fit}");
            Assert.True(FormFit.Legible(need, fit.Scale), $"{locale} {width}x{height}: {fit}");
            return (0, look.Disc * fit.Scale, (1 << look.Says) - 1);
        });
    }

    [Fact]
    public void S20780_a_new_card_is_the_item_it_always_was() => Assert.Equal(MoonForm.Row, Fit(Natural.Width, Natural.Height).Form);

    [Fact]
    public void S20780_a_phase_called_as_the_next_event_is_said_once()
    {
        var at = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(MoonPhaseName.FullMoon, MoonPhase.At(at).Name);
        Assert.Single(MoonLayout.Item(Locale.En, at, TimeZoneInfo.Utc).Subtitle!.Split(MoonPhase.Label(Locale.En, MoonPhaseName.FullMoon))[1..]);
    }
}
