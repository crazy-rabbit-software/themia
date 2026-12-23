using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20705] [S-20706] The forms of the button: a quick toggle's and a power button's Tile and Round.</summary>
public sealed class ButtonFormsTests
{
    private static readonly ButtonWords Rest = new(98);
    private static readonly ButtonWords Failed = new(98, 160, 2);
    private static readonly double[] Sides = [20, 30, 40, 60, 80, 100, 110, 160, 240, 300, 400, 600, 800, 2160];

    public static TheoryData<TileLook, bool> Buttons => new() { { TileLook.Tile, false }, { TileLook.Tile, true }, { TileLook.Round, false }, { TileLook.Round, true } };

    [Theory]
    [InlineData(TileLook.Tile, 28)]
    [InlineData(TileLook.Round, 16)]
    public void S20705_at_its_natural_size_its_glyph_stands_over_its_name(TileLook look, double glyph)
    {
        foreach (var width in new[] { 100.0, 110 })
        {
            var face = ButtonForms.Face(look, width, 100, Rest);
            Assert.Equal((new ButtonForm(false, true, false), 1.0, 28.0, glyph), (face.Form, face.Scale, face.Mark, face.Glyph));

            // [S-17153] One box for the words, whatever they say.
            Assert.Equal(width - 24, face.Words);
        }
    }

    [Theory]
    [InlineData(20, 20, false, false)]
    [InlineData(40, 40, false, false)]
    [InlineData(60, 60, true, false)]
    [InlineData(600, 20, true, true)]
    [InlineData(160, 60, true, true)]
    [InlineData(300, 100, true, true)]
    [InlineData(800, 200, true, true)]
    [InlineData(240, 120, true, false)]
    [InlineData(120, 240, true, false)]
    [InlineData(30, 400, false, false)]
    public void S20705_the_name_stands_beside_the_glyph_in_a_strip_and_goes_first(double width, double height, bool named, bool beside)
        => Assert.Equal(new ButtonForm(false, named, beside), ButtonForms.Face(TileLook.Round, width, height, Rest).Form);

    [Theory]
    [MemberData(nameof(Buttons))]
    public void S20705_every_box_draws_a_legible_glyph_inside_it(TileLook look, bool failed)
    {
        var words = failed ? Failed : Rest;
        foreach (var width in Sides)
        {
            foreach (var height in Sides)
            {
                var face = ButtonForms.Face(look, width, height, words);
                var need = ButtonForms.Need(look, face.Form, words);
                Assert.True(FormFit.Legible(need, face.Scale), $"{width}x{height} {face}");
                Assert.True(face.Glyph * face.Scale >= ScaleFloor.Glyph - 0.001, $"{width}x{height} {face}");
                Assert.True(face.Glyph <= face.Mark, $"{width}x{height} {face}");

                var across = (face.Form.Beside ? face.Mark + FamilySpace.GlyphGap : 0) + face.Words;
                var down = face.Form.Beside ? need.Height : need.Height - ButtonForms.Mark + face.Mark;
                Assert.True(Math.Max(across, face.Mark) * face.Scale <= width - (2 * face.InsetX) + 0.001, $"{width}x{height} {face}");
                Assert.True((face.Form.Named ? down : face.Mark) * face.Scale <= height - (2 * face.InsetY) + 0.001, $"{width}x{height} {face}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Buttons))]
    public void S20705_a_wider_and_taller_card_never_says_less_nor_draws_its_glyph_smaller(TileLook look, bool failed)
    {
        var words = failed ? Failed : Rest;
        foreach (var shape in new[] { 0.25, 1.0, 4.0 })
        {
            for (var side = 20.0; side < 800; side += 10)
            {
                var small = ButtonForms.Face(look, side, Math.Max(20, side * shape), words);
                var large = ButtonForms.Face(look, side + 10, Math.Max(20, (side + 10) * shape), words);
                Assert.True((large.Form.Why || !small.Form.Why) && (large.Form.Named || !small.Form.Named), $"{side} {shape}: {small} to {large}");
                if (large.Form == small.Form)
                {
                    Assert.True(large.Mark * large.Scale >= (small.Mark * small.Scale) - 0.001, $"{side} {shape}: {small} to {large}");
                }
            }
        }
    }

    [Fact]
    public void S20706_the_glyph_takes_the_height_a_tall_card_has_left()
    {
        // Two and a half times the natural glyph and no more, its name keeping the scale the width gives it.
        var tall = ButtonForms.Face(TileLook.Round, 200, 800, Rest);
        Assert.Equal(ButtonForms.MarkMost, tall.Mark);
        Assert.Equal(tall.Mark / 2, tall.Glyph);
        Assert.Equal(176 / 98.0, tall.Scale, 6);
    }

    [Fact]
    public void S20705_the_least_round_button_is_its_circle_with_a_legible_glyph_in_it()
    {
        var least = ButtonForms.Face(TileLook.Round, 20, 20, Rest);
        Assert.Equal((16.0, 12.0, 2.0), (least.Mark * least.Scale, least.Glyph * least.Scale, least.InsetX));
    }
}
