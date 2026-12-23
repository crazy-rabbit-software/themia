using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-20775]..[S-20778] The sun's day in every box.</summary>
public sealed class SunFormsTests
{
    private const double Time = 56;

    [Theory]
    [InlineData(SunStyle.Arc, 280, 152, SunForm.Arc)]
    [InlineData(SunStyle.Arc, 60, 60, SunForm.Arc)]
    [InlineData(SunStyle.Arc, 800, 800, SunForm.Arc)]
    [InlineData(SunStyle.Arc, 600, 20, SunForm.Strip)]
    [InlineData(SunStyle.Arc, 30, 400, SunForm.Column)]
    [InlineData(SunStyle.Arc, 20, 20, SunForm.Next)]
    [InlineData(SunStyle.Arc, 80, 20, SunForm.Next)]
    [InlineData(SunStyle.DayBar, 280, 36, SunForm.Bar)]
    [InlineData(SunStyle.DayBar, 80, 20, SunForm.Bar)]
    [InlineData(SunStyle.DayBar, 20, 80, SunForm.Column)]
    [InlineData(SunStyle.DayBar, 200, 800, SunForm.Column)]
    [InlineData(SunStyle.DayBar, 40, 40, SunForm.Next)]
    public void S20775_a_card_draws_the_day_as_its_shape_holds_it(SunStyle style, double width, double height, SunForm form)
        => Assert.Equal(form, SunForms.Fit(style, width, height, Time));

    [Fact]
    public void S20776_a_day_without_a_sunrise_has_no_strip()
        => Assert.Equal(SunForm.Next, SunForms.Fit(SunStyle.Arc, 600, 20, 0));

    [Fact]
    public void S20777_the_marks_are_their_own_size_in_a_new_card_and_grow_with_the_axis_that_grew_least()
    {
        Assert.Equal(1, SunForms.Marks(280, 152, 280, 152));
        Assert.Equal(1, SunForms.Marks(2000, 152, 280, 152));
        Assert.Equal(2, SunForms.Marks(560, 600, 280, 152));
        Assert.Equal(SunForms.MarksLeast, SunForms.Marks(48, 48, 280, 152));
    }

    [Theory]
    [InlineData(SunForm.Arc, 280, 152, false)]
    [InlineData(SunForm.Arc, 400, 400, true)]
    [InlineData(SunForm.Arc, 800, 200, true)]
    [InlineData(SunForm.Bar, 280, 36, false)]
    [InlineData(SunForm.Bar, 400, 400, true)]
    [InlineData(SunForm.Column, 200, 800, true)]
    [InlineData(SunForm.Column, 30, 400, false)]
    [InlineData(SunForm.Strip, 600, 20, false)]
    public void S20778_a_large_plot_says_its_times_a_new_cards_does_not(SunForm form, double width, double height, bool says)
    {
        var scale = SunForms.TimesScale(form, width, height, Time);
        Assert.Equal(says, scale > 0);
        Assert.True(!says || scale * SunForms.StripStep.FontSize >= ScaleFloor.Text);
        Assert.Equal(0, SunForms.TimesScale(form, width, height, 0));
    }

    [Fact]
    public void S20778_the_times_stand_outside_a_short_day_inside_a_long_one_and_never_over_each_other()
    {
        Assert.Equal((400 * 0.35 - 8 - 50, (400 * 0.7) + 8), SunForms.TimesAt((0.35, 0.7), 400, 50, 50, 8));
        Assert.Equal(((400 * 0.1) + 8, (400 * 0.95) - 8 - 50), SunForms.TimesAt((0.1, 0.95), 400, 50, 50, 8));
        Assert.Null(SunForms.TimesAt((0.2, 0.6), 200, 50, 50, 8));
    }
}
