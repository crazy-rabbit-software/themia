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
                var need = RowForms.Need(parts, fit.Form)!.Value;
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
                var small = RowForms.Need(parts, RowForms.Fit(parts, side, Math.Max(20, side * shape)).Form)!.Value;
                var large = RowForms.Need(parts, RowForms.Fit(parts, side + 10, Math.Max(20, (side + 10) * shape)).Form)!.Value;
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
        Assert.Equal(20, RowForms.Need(Meeting, RowForm.Bare)!.Value.Height);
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
