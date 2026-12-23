using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20720]..[S-20724] The forms of the gauge, from the least size to the largest and at every shape.</summary>
public sealed class GaugeFormsTests
{
    private static readonly GaugeParts Load = Parts(new(new ReadoutText("100", "%"), Title: true), 26);

    private static readonly GaugeParts Index = Parts(new(new ReadoutText("500", " US AQI"), Title: true), 60);

    /// <summary>A stopwatch: a long value and three controls, "1:23" now.</summary>
    private static readonly GaugeParts Timer = Parts(new(new ReadoutText("88:88:88"), Title: true, Controls: 3), 72) with { Now = "8:88" };

    private static readonly GaugeParts Focus = Parts(new(new ReadoutText("88:88"), Title: true, Controls: 1), 150);

    public static TheoryData<string> Kinds => ["load", "index", "timer", "focus"];

    private static GaugeParts Parts(GaugeSpec spec, double name) => new(spec, name, GaugeForms.Figure(spec.Worst.Value), Marked: true);

    private static GaugeParts Of(string kind) => kind switch { "load" => Load, "index" => Index, "timer" => Timer, _ => Focus };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20720_at_its_natural_size_it_is_the_gauge_as_it_was(string kind)
    {
        var parts = Of(kind);
        var natural = GaugeLayout.Sizing(parts.Spec).Natural;
        var fit = GaugeForms.Fit(parts, natural.Width, natural.Height);
        Assert.Equal((GaugeForm.Full, parts.Spec.Controls > 0), (fit.Form, fit.Controls));

        // Whole cells round the card up by less than one, which its face fills ([S-17840]).
        Assert.InRange(fit.Scale, 1, 1 + (ItemGrid.DefaultCell / GaugeLayout.Face(parts.Spec).Width));
        var places = GaugeForms.Place(parts, fit, natural.Width, natural.Height);
        Assert.Equal(GaugeLayout.TextTop(parts.Spec), places.Value.Y - places.Arc.Y, 6);
        Assert.Equal(places.Value.Bottom, places.Name.Y, 6);
    }

    [Theory]
    [InlineData(20, 20, GaugeForm.Figure)]
    [InlineData(40, 20, GaugeForm.Value)]
    [InlineData(80, 20, GaugeForm.Value)]
    [InlineData(200, 20, GaugeForm.Strip)]
    [InlineData(600, 20, GaugeForm.Strip)]
    [InlineData(60, 60, GaugeForm.Ring)]
    [InlineData(110, 100, GaugeForm.Column)]
    [InlineData(100, 80, GaugeForm.Ring)]
    [InlineData(160, 60, GaugeForm.Beside)]
    [InlineData(30, 400, GaugeForm.Upright)]
    [InlineData(120, 240, GaugeForm.Column)]
    [InlineData(400, 400, GaugeForm.Full)]
    [InlineData(800, 200, GaugeForm.Beside)]
    [InlineData(200, 800, GaugeForm.Column)]
    [InlineData(800, 800, GaugeForm.Full)]
    public void S20720_the_arc_stays_while_it_can_be_read_then_a_bar_then_the_value(double width, double height, GaugeForm form)
        => Assert.Equal(form, GaugeForms.Fit(Load, width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20721_every_box_shows_something_legible_with_every_part_inside_it(string kind)
    {
        var parts = Of(kind);
        foreach (var width in new[] { 20.0, 30, 40, 60, 80, 110, 160, 240, 300, 600, 800, 3840 })
        {
            foreach (var height in new[] { 20.0, 30, 40, 60, 80, 100, 160, 240, 400, 800, 2160 })
            {
                var fit = GaugeForms.Fit(parts, width, height);
                var said = $"{width}x{height} {fit}";
                var used = fit.Now ? parts with { Figure = parts.Now! } : parts;
                Assert.True(FormFit.Legible(GaugeForms.Need(used, fit.Form, fit.Controls)!.Value, fit.Scale), said);
                var places = GaugeForms.Place(parts, fit, width, height);
                var boxes = new[] { places.Arc, places.Value, places.Name, places.Mark, places.Controls }.Where(b => b is { Width: > 0, Height: > 0 }).ToList();
                Assert.NotEmpty(boxes);
                foreach (var box in boxes)
                {
                    Assert.True(box.X * fit.Scale >= fit.Inset.X - 0.001 && box.Y * fit.Scale >= fit.Inset.Y - 0.001, said);
                    Assert.True(box.Right * fit.Scale <= width - fit.Inset.X + 0.001 && box.Bottom * fit.Scale <= height - fit.Inset.Y + 0.001, said);
                }

                if (width >= 80 && height >= 30)
                {
                    Assert.True(places.Value.Width > 0, said);
                }

                // Nothing over anything else, but the text and the glyph inside the arc.
                var apart = fit.Arc ? boxes.Where(b => b != places.Arc && b != places.Mark).ToList() : boxes;
                for (var i = 0; i < apart.Count; i++)
                {
                    for (var j = i + 1; j < apart.Count; j++)
                    {
                        var (a, b) = (apart[i], apart[j]);
                        Assert.True(a.Right <= b.X + 0.001 || b.Right <= a.X + 0.001 || a.Bottom <= b.Y + 0.001 || b.Bottom <= a.Y + 0.001, said);
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20720_a_wider_and_taller_card_never_says_less(string kind)
    {
        var parts = Of(kind);
        int Detail(double width, double height)
        {
            var fit = GaugeForms.Fit(parts, width, height);
            return GaugeForms.Need(parts, fit.Form, fit.Controls)!.Value.Detail;
        }

        for (var side = 20.0; side < 800; side += 10)
        {
            foreach (var shape in new[] { 0.25, 0.5, 1.0, 2.0, 4.0 })
            {
                Assert.True(Detail(side + 10, Math.Max(20, (side + 10) * shape)) >= Detail(side, Math.Max(20, side * shape)), $"{side} {shape}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20720_a_strip_that_grows_taller_becomes_the_arc_never_a_thin_line_in_a_tall_card(string kind)
    {
        var parts = Of(kind);
        for (var width = 60.0; width <= 800; width += 10)
        {
            Assert.NotEqual(GaugeForm.Strip, GaugeForms.Fit(parts, width, 80).Form);
        }
    }

    [Fact]
    public void S20720_the_controls_leave_with_their_form_and_the_reading_stays()
    {
        Assert.True(GaugeForms.Fit(Timer, 800, 200) is { Form: GaugeForm.Beside, Controls: true });
        Assert.True(GaugeForms.Fit(Timer, 120, 240) is { Form: GaugeForm.Column, Controls: true });
        Assert.False(GaugeForms.Fit(Timer, 110, 100).Controls);
        Assert.Null(GaugeForms.Need(Load, GaugeForm.Full, controls: true));
    }

    [Fact]
    public void S20720_where_the_widest_time_cannot_be_read_the_one_now_is_then_the_glyph()
    {
        Assert.Equal(GaugeForm.Figure, GaugeForms.Fit(Timer, 40, 20).Form);
        Assert.Equal(GaugeForm.UprightFigure, GaugeForms.Fit(Timer, 30, 400).Form);
        Assert.Equal(GaugeForm.Mark, GaugeForms.Fit(Timer, 20, 20).Form);
    }

    [Fact]
    public void S20720_a_value_longer_than_its_kinds_widest_takes_a_form_it_fits()
    {
        var spec = Focus.Spec;
        Assert.Equal(spec, GaugeForms.Holding(spec, "8:88"));
        var hours = GaugeForms.Holding(spec, "8:88:88");
        Assert.Equal("8:88:88", hours.Worst.Value);
        Assert.Equal(spec.Controls, hours.Controls);
        Assert.True(GaugeForms.Need(Focus with { Spec = hours }, GaugeForm.Ring)!.Value.Width > GaugeForms.Need(Focus, GaugeForm.Ring)!.Value.Width);
    }

    [Fact]
    public void S20721_the_block_stands_where_its_kind_aligns_it_and_the_bar_takes_the_room()
    {
        var fit = GaugeForms.Fit(Load, 800, 200);
        double Left(ContentAlign align) => GaugeForms.Place(Load, fit, 800, 200, align).Arc.X * fit.Scale;
        Assert.Equal(fit.Inset.X, Left(ContentAlign.Left), 6);
        Assert.True(Left(ContentAlign.Left) < Left(ContentAlign.Center) && Left(ContentAlign.Center) < Left(ContentAlign.Right));

        var strip = GaugeForms.Fit(Load, 600, 20);
        var places = GaugeForms.Place(Load, strip, 600, 20);
        Assert.Equal(600 - strip.Inset.X, places.Value.Right * strip.Scale, 6);
        Assert.True(places.Arc.Width * strip.Scale > 400);
    }

    [Fact]
    public void S20722_a_long_name_is_drawn_smaller_before_it_is_cut_and_never_at_the_natural_size()
    {
        var caption = FamilyType.Caption;
        Assert.Equal(caption.FontSize, GaugeForms.NameSize(caption, 80, 100, 2, 9));
        Assert.Equal(caption.FontSize, GaugeForms.NameSize(caption, 200, 100, 1, caption.FontSize));
        Assert.Equal(caption.FontSize / 2, GaugeForms.NameSize(caption, 200, 100, 4, caption.FontSize), 9);
        Assert.Equal(9, GaugeForms.NameSize(caption, 400, 100, 1, 9), 9);
    }

    [Fact]
    public void S20723_the_glyph_leads_the_value_only_where_both_stand_inside_the_arc()
    {
        Assert.True(GaugeForms.Leads(MetricGauge.Percent.Widest is var percent ? new(percent, Title: true) : default));
        Assert.False(GaugeForms.Leads(new(MetricGauge.Drive(used: true).Widest, Title: true)));
    }

    [Theory]
    [InlineData("31", "31")]
    [InlineData("3d 5h", "3d")]
    [InlineData("12 days", "12")]
    [InlineData("25:00", "25:00")]
    [InlineData("in a moment", "in a moment")]
    [InlineData("--", "--")]
    [InlineData(null, "")]
    public void S20724_a_figure_alone_is_the_first_of_a_span(string? value, string figure) => Assert.Equal(figure, GaugeForms.Figure(value));
}
