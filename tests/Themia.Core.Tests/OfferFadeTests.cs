using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25125] The menu of a drawn area and the area fade as one with the pointer's way from the menu.</summary>
public sealed class OfferFadeTests
{
    private static readonly DipRect Menu = new(500, 400, 180, 40);

    [Fact]
    public void S25125_whole_on_it_and_near_it_less_with_every_step_away_and_gone_far_from_it()
    {
        var fade = new OfferFade(Menu, 500, 400);

        Assert.Equal(1, fade.Strength(590, 420, fades: true));
        Assert.Equal(1, fade.Strength(500 - OfferFade.Near, 420, fades: true));
        var last = 1.0;
        for (var away = OfferFade.Near + 1; away < OfferFade.Far; away++)
        {
            var now = fade.Strength(500 - away, 420, fades: true);
            Assert.InRange(now, double.Epsilon, last - double.Epsilon);
            last = now;
        }

        Assert.Equal(0, fade.Strength(500 - OfferFade.Far, 420, fades: true));
        Assert.Equal(0, fade.Strength(-5000, 9000, fades: true));
    }

    [Fact]
    public void S25125_turning_round_brings_it_back()
    {
        var fade = new OfferFade(Menu, 500, 400);
        var away = fade.Strength(500, 540, fades: true);

        Assert.InRange(away, 0.01, 0.99);
        Assert.True(fade.Strength(500, 520, fades: true) > away);
        Assert.Equal(1, fade.Strength(520, 410, fades: true));
    }

    [Fact]
    public void S25125_a_menu_that_opened_away_from_the_pointer_is_whole_there_and_all_the_way_to_it()
    {
        // At a display's edge the menu stands 120 away from where the button let go.
        var fade = new OfferFade(Menu, 800, 420);

        for (var x = 800.0; x >= 680; x--)
        {
            Assert.Equal(1, fade.Strength(x, 420, fades: true));
        }

        Assert.Equal(0, fade.Strength(680 + 120 + OfferFade.Far, 420, fades: true));
    }

    [Fact]
    public void S25125_without_animations_it_is_whole_until_it_goes_at_once()
    {
        var fade = new OfferFade(Menu, 500, 400);

        Assert.Equal(1, fade.Strength(500 - OfferFade.Far + 0.5, 420, fades: false));
        Assert.Equal(0, fade.Strength(500 - OfferFade.Far, 420, fades: false));
    }
}
