using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20705] [S-20707] The forms of the button: a quick toggle's and a power button's Tile and Round.</summary>
public sealed class ButtonFormsTests
{
    private static readonly ButtonWords Rest = new(98) { NameLines = 54 };
    private static readonly ButtonWords Failed = new(98, 160, 2) { NameLines = 54, WhyWord = 40 };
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
    [MemberData(nameof(Buttons))]
    public void S20707_a_larger_card_never_says_less_nor_draws_its_glyph_smaller(TileLook look, bool failed)
    {
        var words = failed ? Failed : Rest;
        foreach (var box in new Func<double, (double Width, double Height)>[]
        {
            s => (s, 20), s => (s, 40), s => (s, 60), s => (s, 100), s => (s, 300), s => (20, s), s => (60, s), s => (100, s), s => (300, s),
            s => (s, s), s => (s, Math.Max(20, s / 4)), s => (Math.Max(20, s / 4), s),
        })
        {
            ButtonFace? before = null;
            for (var side = 20.0; side <= 800; side += 10)
            {
                var (width, height) = box(side);
                if (ButtonForms.Natural(width, height))
                {
                    continue;
                }

                var face = ButtonForms.Face(look, width, height, words);
                if (before is { } small)
                {
                    var at = $"{width}x{height}: {small} to {face}";
                    Assert.True((face.Form.Why || !small.Form.Why) && (face.Form.Named || !small.Form.Named), at);
                    Assert.True(face.MarkSize >= small.MarkSize - 0.01 && face.Glyph * face.Scale >= (small.Glyph * small.Scale) - 0.01, at);
                }

                before = face;
            }
        }
    }

    [Theory]
    [MemberData(nameof(Buttons))]
    public void S20705_every_card_draws_a_legible_glyph_and_whole_words_inside_it(TileLook look, bool failed)
    {
        var words = failed ? Failed : Rest;
        foreach (var width in Sides)
        {
            foreach (var height in Sides.Where(h => !ButtonForms.Natural(width, h)))
            {
                var face = ButtonForms.Face(look, width, height, words);
                var at = $"{width}x{height} {face}";
                Assert.True(face.Glyph * face.Scale >= ScaleFloor.Glyph - LayoutMath.Tolerance && face.Glyph <= face.Mark + 0.001, at);
                var tall = !face.Form.Named ? 0 : (face.NameLines * 20) + (face.Strip ? 0 : face.WhyLines * 16);
                var (across, down) = face.Form.Beside
                    ? (face.Mark + FamilySpace.GlyphGap + face.Words, Math.Max(face.Mark, tall))
                    : (Math.Max(face.Mark, face.Words), face.Mark + (face.Form.Named ? FamilySpace.S2 + tall : 0));
                Assert.True(across * face.Scale <= width + 0.001 && down * face.Scale <= height + 0.001, at);
                if (face.Form.Named)
                {
                    Assert.True(face.NameSize >= ScaleFloor.Text - 0.01 && face.Words >= (face.NameLines > 1 ? words.NameLines : words.Name) - 0.01, at);
                }
            }
        }
    }

    [Fact]
    public void S20705_a_sentence_is_said_wherever_a_strip_or_a_column_holds_it()
    {
        foreach (var (width, height) in new[] { (600.0, 20.0), (200, 60), (160, 60), (120, 100), (80, 120), (100, 200) })
        {
            Assert.True(ButtonForms.Face(TileLook.Tile, width, height, Failed).Form.Why, $"{width}x{height}");
        }
    }

    [Fact]
    public void S20705_the_least_round_button_is_its_circle_with_a_legible_glyph_in_it()
    {
        var least = ButtonForms.Face(TileLook.Round, 20, 20, Rest);
        Assert.Equal(16, least.MarkSize, 2);
        Assert.Equal(12, least.Glyph * least.Scale, 2);
        Assert.Equal(2, least.InsetX, 2);
    }
}
