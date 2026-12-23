using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Core.Tests;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>[S-20763] [S-20765] The clock in every box: the time always, its details as they fit.</summary>
public sealed class ClockFormsTests
{
    private static readonly double[] Sides = [20, 24, 30, 40, 48, 60, 80, 100, 110, 160, 200, 240, 300, 400, 600, 800, 2000];

    private static readonly ClockFigure Digital = new(ClockStyle.Digital, false, "AM", 0);

    private static readonly ClockFigure World = new(ClockStyle.Digital, true, "AM", 80);

    public static TheoryData<ClockStyle, bool, string, double> Figures()
    {
        var data = new TheoryData<ClockStyle, bool, string, double>();
        foreach (var style in new[] { ClockStyle.Digital, ClockStyle.Stacked, ClockStyle.Minimal, ClockStyle.Flip, ClockStyle.Analog, ClockStyle.Word })
        {
            foreach (var meridiem in new[] { "", "AM" })
            {
                data.Add(style, false, meridiem, 0);
                data.Add(style, true, meridiem, 80);
            }
        }

        return data;
    }

    [Theory]
    [InlineData(20, 20, ClockShape.Stack, false)]
    [InlineData(40, 20, ClockShape.Row, false)]
    [InlineData(600, 20, ClockShape.Row, true)]
    [InlineData(30, 400, ClockShape.Stack, false)]
    [InlineData(160, 60, ClockShape.Row, true)]
    [InlineData(400, 400, ClockShape.Stack, true)]
    [InlineData(800, 200, ClockShape.Row, true)]
    [InlineData(200, 800, ClockShape.Stack, true)]
    public void S20763_a_digital_clock_is_a_line_where_it_is_wide_and_hours_over_minutes_where_it_is_not(double width, double height, ClockShape shape, bool meridiem)
    {
        var form = ClockForms.Fit(Digital, width, height, FormGrowth.InsetAt).Form;
        Assert.Equal((shape, meridiem), (form.Shape, form.Meridiem));
    }

    [Fact]
    public void S20763_a_strip_says_the_city_after_the_time_and_a_small_card_the_time_alone()
    {
        var strip = ClockForms.Fit(World, 600, 20, FormGrowth.InsetAt).Form;
        Assert.Equal(ClockShape.Line, strip.Shape);
        Assert.True(strip.Under && strip.Seconds && strip.Meridiem);

        var least = ClockForms.Fit(World, 20, 20, FormGrowth.InsetAt).Form;
        Assert.False(least.Under || least.Seconds || least.Meridiem);
    }

    [Theory]
    [MemberData(nameof(Figures))]
    public void S20763_every_box_shows_the_time_legible_and_inside_its_insets(ClockStyle style, bool seconds, string meridiem, double line)
    {
        var figure = new ClockFigure(style, seconds, meridiem, line);
        foreach (var width in Sides)
        {
            foreach (var height in Sides)
            {
                var fit = ClockForms.Fit(figure, width, height, FormGrowth.InsetAt);
                if (fit.Form.HasDial)
                {
                    Assert.True(fit.Scale * ClockFace.DialSide >= ClockForms.DialLeast - 0.01, $"{style} {width}x{height}: {fit}");
                    continue;
                }

                var need = ClockForms.Need(figure, fit.Form);
                Assert.True((need.Width * fit.Scale) + (2 * fit.InsetX) <= width + 0.01 && (need.Height * fit.Scale) + (2 * fit.InsetY) <= height + 0.01, $"{style} {width}x{height}: {fit}");

                // In the least cards there are the figures are as large as they stand there.
                Assert.True(FormFit.Legible(need, fit.Scale + 0.001) || Math.Min(width, height) < 24, $"{style} {width}x{height}: {need.Text * fit.Scale}");
            }
        }
    }

    /// <summary>[S-20763] Along an axis or the diagonal, on a card and on none: the figures never shrink and no part leaves.</summary>
    [Theory]
    [MemberData(nameof(Figures))]
    public void S20763_a_larger_card_never_draws_the_time_smaller_and_never_says_less(ClockStyle style, bool seconds, string meridiem, double line)
    {
        var figure = new ClockFigure(style, seconds, meridiem, line);
        foreach (var inset in new Func<double, double>[] { FormGrowth.InsetAt, FormGrowth.NoInset })
        {
            GrowthWalk.Over((width, height) =>
            {
                var fit = ClockForms.Fit(figure, width, height, inset);
                var form = fit.Form;
                var parts = (form.HasDial ? 1 : 0) | (form.Under ? 2 : 0) | (form.Meridiem ? 4 : 0) | (form.Seconds ? 8 : 0) | (form.Cards ? 16 : 0);

                // A dial and figures are two looks: each is compared with its own.
                return (form.HasDial ? 1 : 0, fit.Scale, parts);
            });
        }
    }

    [Fact]
    public void S20763_a_world_clock_says_its_city_before_anything_more_of_its_time()
    {
        GrowthWalk.Over((width, height) =>
        {
            var form = ClockForms.Fit(World, width, height, FormGrowth.InsetAt).Form;
            Assert.True(form.Under || (!form.Meridiem && !form.Seconds), $"{width}x{height}: {form}");
            return (0, 0, 0);
        });
    }

    [Fact]
    public void S20765_a_dial_gives_way_to_the_figures_where_its_hands_cannot_be_read()
    {
        var analog = new ClockFigure(ClockStyle.Analog, false, "", 0);
        Assert.False(ClockForms.Fit(analog, 20, 20, FormGrowth.InsetAt).Form.HasDial);
        Assert.Equal(ClockShape.Dial, ClockForms.Fit(analog, 40, 40, FormGrowth.InsetAt).Form.Shape);
        Assert.Equal(ClockShape.Dial, ClockForms.Fit(analog, 400, 400, FormGrowth.InsetAt).Form.Shape);

        // The time in figures only in the room the dial leaves.
        Assert.Equal(ClockShape.DialRow, ClockForms.Fit(analog, 800, 200, FormGrowth.InsetAt).Form.Shape);
        Assert.Equal(ClockShape.DialStack, ClockForms.Fit(analog, 200, 800, FormGrowth.InsetAt).Form.Shape);
    }

    [Fact]
    public void S20763_a_new_card_draws_the_whole_face_at_its_own_size_in_the_familys_inset()
    {
        foreach (var style in new[] { ClockStyle.Digital, ClockStyle.Minimal, ClockStyle.Stacked, ClockStyle.Flip, ClockStyle.Analog })
        {
            foreach (var meridiem in new[] { "", "AM" })
            {
                var natural = ClockFace.Sizing(new ClockConfig { Style = style }, meridiem).Natural;
                var figure = new ClockFigure(style, false, meridiem, 0);
                var fit = ClockForms.Fit(figure, natural.Width, natural.Height, FormGrowth.InsetAt);
                Assert.InRange(fit.Scale, 0.99, 1.05);
                Assert.Equal((12.0, 12.0), (fit.InsetX, fit.InsetY));
                Assert.Equal(style == ClockStyle.Analog || meridiem.Length == 0, !fit.Form.Meridiem);
            }
        }
    }

    [Fact]
    public void S20763_the_seconds_leave_before_the_meridiem()
    {
        foreach (var form in ClockForms.Of(World))
        {
            Assert.True(!form.Seconds || form.Meridiem);
        }

        Assert.Contains(ClockForms.Of(World with { Meridiem = "" }), f => f.Seconds);
    }
}
