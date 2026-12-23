using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20720]..[S-20729] The forms of the gauge, from the least size to the largest and at every shape.</summary>
public sealed class GaugeFormsTests
{
    private static readonly GaugeParts Cpu = Parts(new(new ReadoutText("100", "%"), Title: true), 26, "31");

    private static readonly GaugeParts AirQuality = Parts(new(new ReadoutText("500", " US AQI"), Title: true), 60, "25");

    private static readonly GaugeParts AirIndex = Parts(new(new ReadoutText("500") { Lead = true }, Title: true), 95, "25");

    /// <summary>A stopwatch: a long worst time and three controls.</summary>
    private static readonly GaugeParts Stopwatch = Parts(new(new ReadoutText("88:88:88"), Title: true, Controls: 3), 72, "1:23");

    private static readonly GaugeParts Hours = Stopwatch with { Value = "1:02:03" };

    private static readonly GaugeParts Focus = Parts(new(new ReadoutText("88:88"), Title: true, Controls: 1), 140, "30:00");

    private static readonly GaugeParts Countdown = Parts(new(new ReadoutText("88 minutes ago"), Title: true), 40, "3d 5h");

    public static TheoryData<string> Kinds => ["cpu", "airQuality", "airIndex", "stopwatch", "hours", "focus", "countdown"];

    private static GaugeParts Parts(GaugeSpec spec, double name, string value) => new(spec, name, value) { Marked = true, Half = 0.55 };

    private static GaugeParts Of(string kind) => kind switch
    {
        "cpu" => Cpu,
        "airQuality" => AirQuality,
        "airIndex" => AirIndex,
        "stopwatch" => Stopwatch,
        "hours" => Hours,
        "focus" => Focus,
        _ => Countdown,
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20720_at_its_natural_size_it_is_the_gauge_as_it_was(string kind)
    {
        var parts = Of(kind);
        var spec = parts.Spec;
        var natural = GaugeLayout.Sizing(spec).Natural;
        var fit = GaugeForms.Fit(parts, natural.Width, natural.Height);
        var face = GaugeLayout.Face(spec);
        var scale = Math.Min((natural.Width - 24) / face.Width, (natural.Height - 24) / face.Height);

        Assert.Equal((GaugeForm.Arc, true, true), (fit.Form, fit.Natural, fit.Whole));
        Assert.Equal(FamilyType.Big28.FontSize * scale, fit.Text, 6);
        Assert.Equal(face.Width * scale, fit.Arc.Width, 6);
        Assert.Equal(GaugeLayout.Stroke * scale, fit.Stroke, 6);
        var over = (GaugeLayout.Line - FamilyType.Big28.FontSize) / 2;
        Assert.Equal((GaugeLayout.TextTop(spec) + over) * scale, fit.Value.Y - fit.Arc.Y, 6);
        Assert.Equal((GaugeLayout.TextTop(spec) + GaugeLayout.Line) * scale, fit.Name.Y - fit.Arc.Y, 6);
        if (spec.Controls > 0)
        {
            Assert.Equal(ItemControls.Square * scale, fit.Square, 6);
            Assert.Equal(GaugeLayout.ControlsTop(spec) * scale, fit.Controls.Y - fit.Arc.Y, 6);
        }
    }

    [Theory]
    [InlineData(20, 20, GaugeForm.Alone)]
    [InlineData(80, 20, GaugeForm.Alone)]
    [InlineData(200, 20, GaugeForm.Strip)]
    [InlineData(600, 20, GaugeForm.Strip)]
    [InlineData(100, 30, GaugeForm.Strip)]
    [InlineData(20, 80, GaugeForm.Upright)]
    [InlineData(30, 400, GaugeForm.Upright)]
    [InlineData(60, 160, GaugeForm.Upright)]
    [InlineData(60, 60, GaugeForm.Arc)]
    [InlineData(110, 100, GaugeForm.Arc)]
    [InlineData(400, 400, GaugeForm.Arc)]
    [InlineData(800, 800, GaugeForm.Arc)]
    [InlineData(160, 60, GaugeForm.Beside)]
    [InlineData(300, 100, GaugeForm.Beside)]
    [InlineData(800, 200, GaugeForm.Beside)]
    [InlineData(120, 240, GaugeForm.Column)]
    [InlineData(200, 800, GaugeForm.Column)]
    public void S20725_the_cards_shape_decides_the_form(double width, double height, GaugeForm form)
        => Assert.Equal(form, GaugeForms.Fit(Cpu, width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20725_a_growing_card_never_draws_the_arc_or_the_value_smaller(string kind)
    {
        // WR-157: dragged from 20 to 800, square, along each side at every other side, and in both strips.
        var parts = Of(kind);
        var walks = new List<IEnumerable<(double W, double H)>> { Every().Select(s => (s, s)), Every().Select(s => (s, 20.0)), Every().Select(s => (20.0, s)) };
        foreach (var other in Sides().Where(s => s <= 400 || s % 100 == 0))
        {
            walks.Add(Sides().Select(s => (s, other)));
            walks.Add(Sides().Select(s => (other, s)));
        }

        var wrong = new List<string>();
        foreach (var walk in walks)
        {
            GaugeFit? last = null;
            var from = (W: 0.0, H: 0.0);
            foreach (var box in walk)
            {
                var fit = GaugeForms.Fit(parts, box.W, box.H);
                if (last is { } before)
                {
                    if (fit.Text < before.Text - 0.01)
                    {
                        wrong.Add($"value {before.Text:0.0} > {fit.Text:0.0} from {from} {before.Form} to {box} {fit.Form}");
                    }

                    var upright = fit.Form == GaugeForm.Upright && before.Form != GaugeForm.Upright;
                    if (!before.Bar && !upright && fit.Arc.Width < before.Arc.Width - 0.01)
                    {
                        wrong.Add($"arc {before.Arc.Width:0.0} > {fit.Arc.Width:0.0} from {from} {before.Form} to {box} {fit.Form}");
                    }
                }

                (last, from) = (fit, box);
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("\n", wrong.Take(25)));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20725_the_form_never_comes_back_as_the_card_grows(string kind)
    {
        var parts = Of(kind);
        var wrong = new List<string>();
        void Walk(string name, IEnumerable<(double W, double H)> boxes)
        {
            var forms = new List<GaugeForm>();
            foreach (var (w, h) in boxes)
            {
                var form = GaugeForms.Fit(parts, w, h).Form;
                if (forms.Count == 0 || forms[^1] != form)
                {
                    forms.Add(form);
                }
            }

            if (forms.Distinct().Count() != forms.Count)
            {
                wrong.Add($"{name}: {string.Join(" ", forms)}");
            }
        }

        Walk("square", Every().Select(s => (s, s)));
        Walk("flat strip", Every().Select(s => (s, 20.0)));
        Walk("upright strip", Every().Select(s => (20.0, s)));
        foreach (var other in Sides())
        {
            Walk($"height {other}", Sides().Select(s => (s, other)));
            Walk($"width {other}", Sides().Select(s => (other, s)));
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("\n", wrong.Take(25)));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20726_a_growing_card_never_loses_its_controls_and_none_is_too_small_to_press(string kind)
    {
        var parts = Of(kind);
        var wrong = new List<string>();
        foreach (var width in Sides())
        {
            foreach (var height in Sides())
            {
                var fit = GaugeForms.Fit(parts, width, height);
                if (fit.Controls.Width <= 0)
                {
                    continue;
                }

                Assert.True(fit.Square >= GaugeForms.SquareLeast - 0.01, $"{width}x{height} {fit}");
                if (GaugeForms.Fit(parts, width + 10, height).Controls.Width <= 0 || GaugeForms.Fit(parts, width, height + 10).Controls.Width <= 0)
                {
                    wrong.Add($"{width}x{height} {fit.Form}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}: " + string.Join("\n", wrong.Take(25)));
        Assert.Equal(parts.Spec.Controls > 0, GaugeForms.Fit(parts, 400, 400).Controls.Width > 0);
        Assert.Equal(0, GaugeForms.Fit(parts, 600, 20).Controls.Width);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20721_every_box_shows_a_legible_value_with_every_part_inside_it(string kind)
    {
        var parts = Of(kind);
        foreach (var width in Sides().Append(3840))
        {
            foreach (var height in Sides().Append(2160))
            {
                var fit = GaugeForms.Fit(parts, width, height);
                var said = $"{width}x{height} {fit}";
                Assert.True(fit.Value is { Width: > 0, Height: > 0 } && fit.Text >= ScaleFloor.Text - 0.01, said);
                Assert.True(fit.Name.Width <= 0 || fit.NameSize >= ScaleFloor.Text - 0.01, said);
                Assert.True(fit.Mark.Width <= 0 || fit.Mark.Width >= ScaleFloor.Glyph, said);
                var boxes = new[] { fit.Arc, fit.Value, fit.Name, fit.Mark, fit.Controls }.Where(b => b is { Width: > 0, Height: > 0 }).ToList();
                foreach (var box in boxes)
                {
                    Assert.True(box.X >= 2 - 0.01 && box.Y >= 2 - 0.01 && box.Right <= width - 2 + 0.01 && box.Bottom <= height - 2 + 0.01, said + " " + box);
                }

                // Nothing over anything else, but the text and the glyph inside the arc.
                var apart = boxes.Where(b => b != fit.Mark && (fit.Form != GaugeForm.Arc || b != fit.Arc)).ToList();
                for (var i = 0; i < apart.Count; i++)
                {
                    for (var j = i + 1; j < apart.Count; j++)
                    {
                        var (a, b) = (apart[i], apart[j]);
                        Assert.True(a.Right <= b.X + 0.01 || b.Right <= a.X + 0.01 || a.Bottom <= b.Y + 0.01 || b.Bottom <= a.Y + 0.01, said + $" {a} {b}");
                    }
                }
            }
        }
    }

    /// <summary>The widest a drive's figure is.</summary>
    private static readonly ReadoutText DriveWidest = new("888.8", "GB");

    [Fact]
    public void S20727_a_time_past_the_hour_keeps_its_bar_and_the_figure_is_as_wide()
    {
        foreach (var (width, height) in new[] { (20.0, 20.0), (20, 80), (30, 400) })
        {
            var (minutes, hours) = (GaugeForms.Fit(Stopwatch, width, height), GaugeForms.Fit(Hours, width, height));
            Assert.Equal(minutes.Form, hours.Form);
            Assert.Equal(minutes.Arc.Height > 0, hours.Arc.Height > 0);
            Assert.False(hours.Whole);
        }
    }

    [Theory]
    [InlineData("24:10", "24")]
    [InlineData("09:24", "9")]
    [InlineData("0:45", "0")]
    [InlineData("1:02:03", "1h")]
    [InlineData("12:02:03", "12h")]
    [InlineData("3d 5h", "3d")]
    public void S20727_a_clocks_first_unit_never_reads_an_hour_as_a_minute(string clock, string first)
        => Assert.Equal(first, GaugeForms.First(Locale.En, clock));

    [Fact]
    public void S20724_a_figure_whose_widest_is_not_read_is_shown_as_it_is_now()
    {
        // A drive's widest is "888.8": 9 DIP of it are wider than the least card, "512" and the whole number of "120.5" are not.
        var drive = Parts(new(DriveWidest, Title: true), 30, "512");
        foreach (var height in new[] { 20.0, 80 })
        {
            var fit = GaugeForms.Fit(drive, 20, height);
            Assert.Equal(fit, GaugeForms.Fit(drive with { Value = "120.5" }, 20, height));
            Assert.True(fit.Value.Width > 0 && fit.Text >= ScaleFloor.Text - 0.01, fit.ToString());
        }
    }

    [Fact]
    public void S20727_a_time_is_held_at_its_shape_so_only_a_new_unit_changes_it()
    {
        Assert.Equal("88:88", GaugeForms.Shape(Stopwatch.Spec, "9:24"));
        Assert.Equal("88:88", GaugeForms.Shape(Stopwatch.Spec, "10:24.3"));
        Assert.Equal("8:88:88", GaugeForms.Shape(Stopwatch.Spec, "1:02:03"));
        Assert.Equal("88d 88h", GaugeForms.Shape(Countdown.Spec, "3d 5h"));
        Assert.Null(GaugeForms.Shape(Cpu.Spec, "31"));
        Assert.Null(GaugeForms.Shape(AirIndex.Spec, "25"));
        foreach (var side in Sides())
        {
            Assert.Equal(GaugeForms.Fit(Stopwatch, side, side), GaugeForms.Fit(Stopwatch with { Value = "59:59" }, side, side));
        }
    }

    [Fact]
    public void S20728_a_name_that_fits_the_card_is_whole_in_the_arc_or_under_it()
    {
        // "Air quality index" and a break's name at 110 x 100; a longer status leaves rather than being cut; a user's long name is cut.
        Assert.True(GaugeForms.Fit(AirIndex, 110, 100).NameSize > 0);
        var phase = GaugeForms.Fit(Cpu with { Name = 112 }, 110, 100);
        Assert.True(phase.NameSize * 112 / FamilyType.Caption.FontSize <= phase.Name.Width);
        Assert.True(phase.Name.Y >= phase.Arc.Bottom - 0.01);
        Assert.Equal(0, GaugeForms.Fit(Focus, 110, 100).NameSize);
        Assert.Equal(ScaleFloor.Text, GaugeForms.Fit(Cpu with { Name = 400, Own = true }, 160, 130).NameSize);
        Assert.Equal(0, GaugeForms.Fit(Cpu with { Name = 400 }, 200, 20).NameSize);
        Assert.Equal(2, GaugeForms.Fit(Focus, 120, 240).NameLines);

        // Beside the arc as well, but never through a word.
        Assert.Equal(2, GaugeForms.Fit(AirIndex, 160, 60).NameLines);
        Assert.Equal(0, GaugeForms.Fit(AirIndex with { Half = 1 }, 160, 60).NameSize);
        Assert.Equal(1, GaugeForms.Halved("Luftqualitätsindex"));
        Assert.InRange(GaugeForms.Halved("Turns on do not disturb"), 0.5, 0.65);
        Assert.Equal(1, GaugeForms.Halved(null));
        Assert.Equal("Short break\n4 of 8", GaugeForms.Broken("Short break · 4 of 8"));
        Assert.Equal("Turns on do not disturb", GaugeForms.Broken("Turns on do not disturb"));
    }

    [Fact]
    public void S20721_the_block_stands_where_its_kind_aligns_it()
    {
        double Left(ContentAlign align) => GaugeForms.Fit(Cpu, 800, 200, align).Arc.X;
        Assert.Equal(FamilySpace.CentredInsetAt(800), Left(ContentAlign.Left), 6);
        Assert.True(Left(ContentAlign.Left) < Left(ContentAlign.Center) && Left(ContentAlign.Center) < Left(ContentAlign.Right));
    }

    [Fact]
    public void S20720_a_value_longer_than_its_kinds_widest_takes_the_room_it_needs()
    {
        Assert.Equal(Focus.Spec, GaugeForms.Holding(Focus.Spec, "8:88"));
        Assert.Equal("8:88:88", GaugeForms.Holding(Focus.Spec, "8:88:88").Worst.Value);
    }

    [Fact]
    public void S20723_the_glyph_leads_the_value_only_where_both_stand_inside_the_arc()
    {
        Assert.True(GaugeForms.Leads(new(new("100", "%"), Title: true)));
        Assert.False(GaugeForms.Leads(new(DriveWidest, Title: true)));
    }

    [Theory]
    [InlineData("31", "31")]
    [InlineData("3d 5h", "3d")]
    [InlineData("12 days", "12")]
    [InlineData("in a moment", "in a moment")]
    [InlineData("--", "--")]
    [InlineData(null, "")]
    public void S20724_a_figure_alone_is_the_first_of_a_span(string? value, string figure) => Assert.Equal(figure, GaugeForms.Figure(value));

    [Theory]
    [InlineData(GaugeForm.Arc, true)]
    [InlineData(GaugeForm.Beside, true)]
    [InlineData(GaugeForm.Column, true)]
    [InlineData(GaugeForm.Upright, true)]
    [InlineData(GaugeForm.Strip, false)]
    [InlineData(GaugeForm.Alone, false)]
    public void S18910_the_graph_behind_the_gauge_is_never_drawn_stronger_than_behind_any_item(GaugeForm form, bool drawn)
        => Assert.Equal(drawn ? ItemGraphs.BehindStrength : 0, GaugeForms.Behind(form));

    [Fact]
    public void S20056_a_transparent_cards_gauge_stands_on_the_cards_edges_at_every_size()
    {
        foreach (var length in Every())
        {
            var over = GaugeForms.Over(length);
            Assert.Equal(length, over - (2 * FamilySpace.CentredInsetAt(over)), 6);
        }
    }

    /// <summary>The status mark as it stands on a card: 16 square, 12 in from the end, 16 under the top.</summary>
    private static DipRect Mark(double width) => new(width - FamilySpace.Inset - FamilyShape.Icon, FamilySpace.Inset + FamilySpace.S1, FamilyShape.Icon, FamilyShape.Icon);

    private static bool Marked(GaugeParts parts, double width, double height) => GaugeForms.Clears(GaugeForms.Fit(parts, width, height), Mark(width), width, height);

    [Theory]
    [InlineData("airQuality")]
    [InlineData("airIndex")]
    [InlineData("cpu")]
    public void S20729_the_status_mark_is_drawn_only_where_it_has_room_of_its_own(string kind)
    {
        var parts = Of(kind);
        foreach (var (width, height) in new[] { (20, 20), (40, 20), (20, 80), (200, 20), (600, 20), (30, 400), (60, 60), (110, 100) })
        {
            Assert.False(Marked(parts, width, height), $"{kind} {width}x{height}");
        }

        var natural = GaugeLayout.Sizing(parts.Spec).Natural;
        foreach (var (width, height) in new[] { (natural.Width, natural.Height), (120, 240), (240, 240), (300, 100) })
        {
            Assert.True(Marked(parts, width, height), $"{kind} {width}x{height}");
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20729_a_drawn_mark_stands_on_the_card_and_over_no_part(string kind)
    {
        var parts = Of(kind);
        foreach (var width in Sides())
        {
            foreach (var height in Sides())
            {
                var fit = GaugeForms.Fit(parts, width, height);
                var mark = Mark(width);
                if (!GaugeForms.Clears(fit, mark, width, height))
                {
                    continue;
                }

                var at = $"{kind} {width}x{height} {fit.Form}";
                Assert.True(mark.X >= 0 && mark.Right <= width && mark.Bottom <= height, at);
                Assert.False(Meets(fit.Controls, mark) || Meets(fit.Name, mark) || (fit.Form != GaugeForm.Arc && Meets(fit.Held > 0 ? fit.Value with { Width = fit.Held } : fit.Value, mark)) || (fit.Bar && Meets(fit.Arc, mark)), at);
                if (!fit.Bar && fit.Arc.Width > 0)
                {
                    // The corner nearest to the ring's centre is outside the ring.
                    var radius = fit.Arc.Width / 2;
                    var (x, y) = (fit.Arc.X + radius, fit.Arc.Y + radius);
                    Assert.True(Math.Pow(Math.Clamp(x, mark.X, mark.Right) - x, 2) + Math.Pow(Math.Clamp(y, mark.Y, mark.Bottom) - y, 2) >= radius * radius, at);
                }
            }
        }
    }

    private static bool Meets(DipRect part, DipRect mark)
        => part is { Width: > 0, Height: > 0 } && part.X < mark.Right && mark.X < part.Right && part.Y < mark.Bottom && mark.Y < part.Bottom;

    /// <summary>Every DIP of the drag, for the squares and the strips.</summary>
    private static IEnumerable<double> Every() => Enumerable.Range(20, 781).Select(i => (double)i);

    private static IEnumerable<double> Sides() => Enumerable.Range(2, 79).Select(i => i * 10.0);
}
