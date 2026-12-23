using Themia.Core.Astronomy;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-20775]..[S-20778] The sun's day in every box.</summary>
public sealed class SunFormsTests
{
    // "10:58 PM" and "10:58" for each DIP of their size.
    private const double Time = 4, Figures = 2.45;

    [Theory]
    [InlineData(SunStyle.Arc, 280, 152, SunForm.Arc)]
    [InlineData(SunStyle.Arc, 60, 60, SunForm.ArcOver)]
    [InlineData(SunStyle.Arc, 110, 100, SunForm.ArcOver)]
    [InlineData(SunStyle.Arc, 800, 800, SunForm.Arc)]
    [InlineData(SunStyle.Arc, 600, 20, SunForm.Strip)]
    [InlineData(SunStyle.Arc, 200, 20, SunForm.Strip)]
    [InlineData(SunStyle.Arc, 30, 400, SunForm.Upright)]
    [InlineData(SunStyle.Arc, 20, 80, SunForm.Column)]
    [InlineData(SunStyle.Arc, 20, 20, SunForm.Glyph)]
    [InlineData(SunStyle.Arc, 40, 20, SunForm.NextBeside)]
    [InlineData(SunStyle.Arc, 80, 20, SunForm.NextBeside)]
    [InlineData(SunStyle.Arc, 40, 40, SunForm.NextUnder)]
    [InlineData(SunStyle.DayBar, 280, 36, SunForm.Bar)]
    [InlineData(SunStyle.DayBar, 200, 20, SunForm.Strip)]
    [InlineData(SunStyle.DayBar, 60, 160, SunForm.Upright)]
    [InlineData(SunStyle.DayBar, 200, 800, SunForm.Column)]
    [InlineData(SunStyle.DayBar, 40, 40, SunForm.NextUnder)]
    public void S20775_a_card_draws_the_day_as_its_shape_holds_it(SunStyle style, double width, double height, SunForm form)
        => Assert.Equal(form, SunForms.Fit(style, width, height, Time, Figures, both: true).Form);

    /// <summary>[S-20775] Along an axis or the diagonal the times never shrink and neither they nor the drawing leave.</summary>
    [Theory]
    [InlineData(SunStyle.Arc, Time)]
    [InlineData(SunStyle.Arc, Figures)]
    [InlineData(SunStyle.Arc, 6)]
    [InlineData(SunStyle.DayBar, Time)]
    [InlineData(SunStyle.DayBar, Figures)]
    [InlineData(SunStyle.DayBar, 6)]
    public void S20775_a_larger_card_never_draws_the_times_smaller_and_never_says_less(SunStyle style, double time)
        => GrowthWalk.Over((width, height) =>
        {
            var fit = SunForms.Fit(style, width, height, time, Figures, both: true);
            var drawn = fit.Form >= SunForm.Strip;
            Assert.True(fit.Time == 0 || fit.Time >= SunForms.Least);
            return (0, fit.Time, (fit.Time > 0 ? 1 : 0) | (fit.Both ? 2 : 0) | (drawn ? 4 : 0) | (fit.Both && fit.Meridiem ? 8 : 0));
        });

    [Theory]
    [InlineData(SunStyle.Arc)]
    [InlineData(SunStyle.DayBar)]
    public void S20778_a_new_card_says_both_times_whole(SunStyle style)
    {
        var natural = SunLayout.Natural(style);
        var fit = SunForms.Fit(style, natural.Width, natural.Height, Time, Figures, both: true);
        Assert.True(fit.Both && fit.Meridiem);
    }

    [Fact]
    public void S20775_a_day_without_a_sunrise_draws_no_times()
    {
        Assert.Equal((SunForm.Arc, 0.0), (SunForms.Fit(SunStyle.Arc, 280, 152, Time, Figures, false).Form, SunForms.Fit(SunStyle.Arc, 280, 152, Time, Figures, false).Time));
        Assert.Equal(SunForm.NextBeside, SunForms.Fit(SunStyle.Arc, 600, 20, Time, Figures, false).Form);
    }

    [Fact]
    public void S20778_the_corners_hold_the_times_clear_of_the_path_in_every_season()
    {
        foreach (var latitude in new[] { 0.0, 30, 47, 60, 65, -34 })
        {
            foreach (var declination in new[] { -23.4, 0, 23.4 })
            {
                foreach (var (width, height) in new[] { (280.0, 152.0), (400.0, 400.0), (800.0, 200.0), (200.0, 800.0) })
                {
                    var fit = SunForms.Fit(SunStyle.Arc, width, height, Time, Figures, both: true);
                    if (fit.Form != SunForm.Arc)
                    {
                        continue;
                    }

                    var plot = SunPathPlot.For(width, height, latitude, declination);
                    var end = 12 + (fit.Time * Time);
                    var path = SunPathGeometry.Curve(SkyPath.Samples(declination, latitude, false, 400), plot).Where(p => p.X <= end).Min(p => p.Y);
                    Assert.True(path >= 12 + (fit.Time * 0.7), $"{latitude} {declination} {width}x{height}: the path at {path}");
                }
            }
        }
    }

    [Fact]
    public void S20777_the_marks_are_their_own_size_in_a_new_card_and_grow_with_the_axis_that_grew_least()
    {
        Assert.Equal(1, SunForms.Marks(280, 152, 280, 152));
        Assert.Equal(1, SunForms.Marks(2000, 152, 280, 152));
        Assert.Equal(2, SunForms.Marks(560, 600, 280, 152));
        Assert.Equal(SunForms.MarksLeast, SunForms.Marks(48, 48, 280, 152));
    }

    [Fact]
    public void S20778_a_bars_times_stand_outside_the_daylight_inside_the_card_and_never_over_each_other()
    {
        Assert.Equal((400 * 0.35 - 8 - 50, (400 * 0.7) + 8), SunForms.TimesAt((0.35, 0.7), 400, 50, 50, 8, 12));
        for (var from = 0.0; from <= 1; from += 0.05)
        {
            for (var to = from; to <= 1; to += 0.05)
            {
                var (rise, set) = SunForms.TimesAt((from, to), 140, 50, 50, 8, 12);
                Assert.True(rise >= 12 && rise + 50 + 8 <= set + 0.001 && set + 50 <= 128.001, $"{from} {to}: {rise} {set}");
            }
        }
    }
}
