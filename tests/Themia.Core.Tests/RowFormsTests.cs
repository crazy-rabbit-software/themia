using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20604] The forms of a lone row and thin row, from the least size to the largest and at every shape.</summary>
public sealed class RowFormsTests
{
    private static readonly RowParts Thin = new()
    {
        Thin = true, Lead = 16, Glyph = 16, Title = 90, End = 41, EndHeight = 20, EndText = 14, Reading = true, Number = 24, Line = 20,
    };

    private static readonly RowParts Row = new()
    {
        Lead = 36, Glyph = 28, Title = 50, Subtitle = 130, End = 47, EndHeight = 24, EndText = 16, Reading = true, Number = 28, Bar = 60, Line = 36,
    };

    /// <summary>A timer: a value and three buttons.</summary>
    private static readonly RowParts Timer = Row with { Bar = 0, Controls = 92, ControlsHeight = 32 };

    /// <summary>A meeting with its Join: no value, a button at the end.</summary>
    private static readonly RowParts Meeting = Row with { Lead = 0, Glyph = 0, Bar = 0, Reading = false, Number = 0, Action = true, End = 52, EndHeight = 28, EndText = 14, Title = 190 };

    private static readonly RowParts Contact = Row with { End = 0, EndHeight = 0, EndText = 0, Reading = false, Number = 0, Bar = 0 };

    public static TheoryData<string> Kinds => ["thin", "row", "timer", "meeting", "contact"];

    private static RowParts Of(string kind) => kind switch { "thin" => Thin, "row" => Row, "timer" => Timer, "meeting" => Meeting, _ => Contact };

    [Fact]
    public void S20604_at_its_natural_size_it_is_the_row_a_list_draws()
    {
        Assert.Equal((RowForm.Full, 1.0), (RowForms.Fit(Thin, 300, 30).Form, RowForms.Fit(Thin, 300, 30).Scale));
        Assert.Equal((RowForm.Full, 1.0), (RowForms.Fit(Row, 300, 60).Form, RowForms.Fit(Row, 300, 60).Scale));

        // A longer name in the same card is cut: rows under each other keep one type size.
        Assert.Equal(1, RowForms.Fit(Thin with { Title = 400 }, 300, 30).Scale);
    }

    [Theory]
    [InlineData(20, 20, RowForm.Number)]
    [InlineData(40, 20, RowForm.Bare)]
    [InlineData(80, 20, RowForm.Brief)]
    [InlineData(600, 20, RowForm.Full)]
    [InlineData(30, 400, RowForm.Number)]
    [InlineData(60, 60, RowForm.BriefStack)]
    [InlineData(110, 100, RowForm.FullStack)]
    [InlineData(800, 200, RowForm.Full)]
    [InlineData(800, 800, RowForm.FullStack)]
    public void S20604_the_thin_row_gives_its_parts_up_in_order(double width, double height, RowForm form)
        => Assert.Equal(form, RowForms.Fit(Thin, width, height).Form);

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20604_every_box_shows_something_legible_inside_it(string kind)
    {
        var parts = Of(kind);
        foreach (var width in new[] { 20.0, 30, 40, 60, 80, 110, 160, 240, 300, 600, 800, 3840 })
        {
            foreach (var height in new[] { 20.0, 30, 40, 60, 80, 100, 160, 240, 400, 800, 2160 })
            {
                var fit = RowForms.Fit(parts, width, height);
                var need = fit.Need;
                var least = need.Cut > 0 ? Math.Min(need.Cut, need.Width) : need.Width;
                Assert.True(least * fit.Scale <= width - (2 * fit.Inset.X) + 0.001, $"{width}x{height} {fit}");
                Assert.True(need.Height * fit.Scale <= height - (2 * fit.Inset.Y) + 0.001, $"{width}x{height} {fit}");

                // From 80 x 30 every kind says something that can be read, its lead alone never.
                if (width >= 80 && height >= 30)
                {
                    Assert.True(FormFit.Legible(need, fit.Scale), $"{width}x{height} {fit}");
                    Assert.NotEqual(RowForm.Mark, fit.Form);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20604_a_wider_and_taller_card_never_says_less(string kind)
    {
        var parts = Of(kind);
        for (var side = 20.0; side < 800; side += 10)
        {
            foreach (var shape in new[] { 0.25, 1.0, 4.0 })
            {
                var small = RowForms.Fit(parts, side, Math.Max(20, side * shape)).Need;
                var large = RowForms.Fit(parts, side + 10, Math.Max(20, (side + 10) * shape)).Need;
                Assert.True(large.Detail >= small.Detail, $"{side} {shape}");
            }
        }
    }

    [Fact]
    public void S20604_a_button_too_small_to_press_is_left_out_and_never_stands_for_the_item()
    {
        Assert.True(RowForms.Fit(Timer, 400, 60).Controls);
        Assert.Equal(RowForm.Quiet, RowForms.Fit(Timer, 600, 20).Form);
        var meeting = RowForms.Fit(Meeting, 100, 30);
        Assert.Equal(RowForm.Bare, meeting.Form);
        Assert.Equal(20, meeting.Need.Height);
    }

    [Fact]
    public void S20607_the_last_form_is_the_one_thing_it_is_about()
    {
        // The figure of the moment, not the widest: "52" stands where "100" would not.
        Assert.Equal(RowForm.Number, RowForms.Fit(Thin with { Number = 18 }, 20, 20).Form);
        Assert.Equal(RowForm.Mark, RowForms.Fit(Thin with { Number = 60 }, 20, 20).Form);

        // A meeting: when it starts, before a name too short to know it by; a person: their lead.
        var soon = Meeting with { Short = 58, Number = 22, Lead = 36, Glyph = 28 };
        Assert.Equal(RowForm.Number, RowForms.Fit(soon, 20, 20).Form);
        Assert.Equal(RowForm.Short, RowForms.Fit(soon, 40, 20).Form);
        Assert.Equal(RowForm.Mark, RowForms.Fit(Contact, 20, 20).Form);

        // A toggle: its icon, which tells whether it is on, before a name that does not.
        var toggle = new RowParts { Thin = true, Lead = 16, Glyph = 16, Title = 34, Controls = 40, ControlsHeight = 20, Switch = true, Line = 20 };
        Assert.Equal(RowForm.Mark, RowForms.Fit(toggle, 40, 40).Form);
        Assert.Equal(RowForm.Quiet, RowForms.Fit(toggle, 80, 20).Form);

        Assert.Equal(["3d", "5h"], RowForms.Column("3d 5h", string.Empty).Lines);

        // A track: its name before its buttons, its times and buttons gone with their form.
        var track = new RowParts { Thin = true, Title = 90, Subtitle = 80, End = 80, EndHeight = 20, EndText = 14, Controls = 74, ControlsHeight = 22, Slider = 48, Line = 22 };
        Assert.Equal(RowForm.Bare, RowForms.Fit(track, 60, 60).Form);
        Assert.False(RowForms.Fit(track, 60, 60).Controls);
    }

    [Fact]
    public void S20608_a_card_much_taller_than_wide_stands_figure_and_unit_under_each_other()
    {
        var column = Thin with { ColumnWidth = 48, ColumnHeight = 72 };
        Assert.Equal(RowForm.Column, RowForms.Fit(column, 30, 400).Form);
        Assert.Equal(RowForm.Column, RowForms.Fit(column, 20, 80).Form);
        Assert.NotEqual(RowForm.Column, RowForms.Fit(column, 300, 30).Form);
        Assert.Equal(24, RowForms.Fit(column, 30, 400).Scale * 48, 3);
    }

    [Theory]
    [InlineData("52", "°C", "52", "°C")]
    [InlineData("1:14:05", "", "1|14|05", "")]
    [InlineData("%55", "", "55", "%")]
    [InlineData("3.4 GB / 7.8 GB", "", "3.4", "GB")]
    [InlineData("--", "", "--", "")]
    public void S20608_a_reading_as_a_column(string value, string unit, string lines, string under)
    {
        var column = RowForms.Column(value, unit);
        Assert.Equal((lines, under), (string.Join('|', column.Lines), column.Unit));
    }

    [Theory]
    [InlineData(400, 400)]
    [InlineData(800, 800)]
    [InlineData(800, 200)]
    [InlineData(200, 800)]
    public void S20609_a_card_with_room_cuts_no_text(double width, double height)
    {
        foreach (var kind in Kinds)
        {
            foreach (var title in new[] { 90.0, 300, 520 })
            {
                var fit = RowForms.Fit(Of(kind) with { Title = title, Subtitle = 260 }, width, height);
                Assert.True(fit.Extras, $"{kind} {title} {fit}");
                Assert.True(fit.Wraps || fit.Need.Width * fit.Scale <= width - (2 * fit.Inset.X) + 0.001, $"{kind} {title} {fit}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20609_a_line_is_cut_at_the_natural_size_or_not_at_all(string kind)
    {
        var parts = Of(kind) with { Title = 150, Subtitle = 330 };
        for (var width = 40.0; width <= 800; width += 20)
        {
            foreach (var height in new[] { 20.0, 30, 60, 120, 240, 400 })
            {
                var fit = RowForms.Fit(parts, width, height);
                var cut = !fit.Wraps && fit.Need.Width * fit.Scale > width - (2 * fit.Inset.X) + 0.01;
                Assert.True(!cut || fit.Form == RowForm.Bare || Math.Abs(fit.Scale - 1) < 0.001, $"{width}x{height} {fit}");
            }
        }
    }

    [Fact]
    public void S20612_the_status_mark_has_its_room_or_is_not_drawn()
    {
        // A reading with a name and a second line.
        var parts = new RowParts { Lead = 36, Glyph = 28, Title = 118, Subtitle = 162, End = 50, EndHeight = 28, EndText = 20, Reading = true, Number = 14, ColumnWidth = 34, ColumnHeight = 72, ColumnUnit = 28, Line = 36 };
        const double mark = 24;
        for (var width = 20.0; width <= 800; width += 20)
        {
            foreach (var height in new[] { 20.0, 30, 60, 100, 240, 400 })
            {
                var plain = RowForms.Fit(parts, width, height);
                var fit = RowForms.Fit(parts, width, height, mark);
                Assert.True(fit.Marked || fit == plain, $"{width}x{height} {fit}");
                if (fit.Marked)
                {
                    // It never takes the icon and the value.
                    Assert.True(fit.Need.Detail >= Math.Min(10, plain.Need.Detail), $"{width}x{height} {fit}");
                }
            }
        }

        Assert.False(RowForms.Fit(parts, 20, 20, mark).Marked);
        Assert.True(RowForms.Fit(parts, 300, 60, mark).Marked);
        Assert.True(RowForms.Fit(parts, 400, 400, mark).Marked);
    }

    [Fact]
    public void S20612_a_second_line_leaves_before_it_is_a_few_letters()
    {
        var parts = new RowParts { Lead = 36, Glyph = 28, Title = 28, Subtitle = 120, End = 45, EndHeight = 28, EndText = 20, Reading = true, Line = 36 };
        Assert.False(RowForms.Fit(parts, 160, 60) is { Wraps: false, Extras: true });
    }

    [Fact]
    public void S20611_a_transparent_card_takes_back_no_more_than_its_view_keeps()
    {
        for (var length = 20.0; length <= 400; length += 10)
        {
            var taken = Themia.Sdk.Kit.FamilySpace.TakenAt(length);
            Assert.True(taken <= Themia.Sdk.Kit.FamilySpace.CentredInsetAt(length + (2 * taken)) + 0.001, $"{length}");
            Assert.True(taken <= Themia.Sdk.Kit.FamilySpace.InsetAt(length + (2 * taken)) + 0.001, $"{length}");
        }

        // The family's whole inset from 96 on, as before.
        Assert.Equal((-12.0, 0.0, -12.0, 0.0), CardContent.Margins(true, ContentInset.Rows, bare: true, 300, 30));
        Assert.Equal((-2.5, 0.0, -2.5, 0.0), CardContent.Margins(true, ContentInset.Rows, bare: true, 20, 20));
        Assert.Equal((0.0, 0.0, 0.0, 0.0), CardContent.Margins(true, ContentInset.Rows, bare: false, 20, 20));
    }

    [Fact]
    public void S20604_an_arrow_gives_way_before_the_icon_and_a_second_text_with_no_room_before_the_name()
    {
        var trend = Thin with { End = Thin.End + 24, Arrow = 24 };
        Assert.Equal(RowForms.Fit(Thin, 100, 30), RowForms.Fit(trend, 100, 30));
        Assert.True(RowForms.Fit(trend, 300, 30).Arrow);

        var second = Thin with { Title = 45, Subtitle = 125 };
        Assert.Equal((RowForm.Full, 1.0), (RowForms.Fit(second, 300, 30).Form, RowForms.Fit(second, 300, 30).Scale));
        Assert.Equal(RowForm.Name, RowForms.Fit(second, 120, 30).Form);
        Assert.Equal(RowForm.NameStack, RowForms.Fit(second, 110, 100).Form);
    }

    [Theory]
    [InlineData("100", "100")]
    [InlineData("%55", "55")]
    [InlineData("-12°", "-12")]
    [InlineData("3.4 GB / 7.8 GB", "3.4")]
    [InlineData("--", "--")]
    [InlineData(null, "")]
    public void S20604_the_figure_alone(string? value, string figure) => Assert.Equal(figure, RowForms.Number(value));
}
