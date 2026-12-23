using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-20874] [S-20875] Stacked and Full art at every size: the track wins, the cover alone is the last form.</summary>
public sealed class MusicFormsTests
{
    private static List<MusicPart> All => [.. PartRules.All<MusicPart>()];

    private static MusicPlace At(MusicStyle style, double width, double height) => MusicForms.Fit(style, All, width, height);

    [Theory]
    [InlineData(MusicStyle.Stacked, PictureItemAt.Under)]
    [InlineData(MusicStyle.FullArt, PictureItemAt.Over)]
    public void S20874_a_new_card_is_every_part_on_the_row_at_scale_1(MusicStyle style, PictureItemAt at)
    {
        var card = MusicFace.Card(style, All).Natural;
        var place = At(style, card.Width, card.Height);
        Assert.Equal((All.Count, 1.0), (place.Parts.Count, place.Scale));
        Assert.Equal((ItemBase.Row, at, 60.0), (place.Spec.Item, place.Spec.At, place.Spec.ItemRoom));
    }

    [Fact]
    public void S20874_the_buttons_leave_first_then_the_progress_then_the_artist_and_the_title_last()
    {
        int First(MusicPart part) => MusicForms.All.ToList().FindIndex(f => f.Without.Contains(part));
        Assert.True(First(MusicPart.Elapsed) < First(MusicPart.Previous));
        Assert.True(First(MusicPart.Previous) < First(MusicPart.PlayPause));
        Assert.True(First(MusicPart.PlayPause) < First(MusicPart.Bar));
        Assert.True(First(MusicPart.Bar) < First(MusicPart.Artist));
        Assert.Equal(-1, First(MusicPart.Title));
        Assert.Equal(-1, First(MusicPart.Cover));
    }

    [Theory]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    public void S20874_the_least_card_is_the_cover_alone_and_a_strip_has_the_title_beside_it(MusicStyle style)
    {
        Assert.Same(PictureSpec.Bare, At(style, 20, 20).Spec);
        var strip = At(style, 600, 20);
        Assert.Equal((PictureItemAt.Beside, 580.0), (strip.Spec.At, strip.Spec.ItemRoom));
        Assert.Contains(MusicPart.Title, strip.Parts);
        Assert.DoesNotContain(MusicPart.PlayPause, strip.Parts);
    }

    [Theory]
    [InlineData(60, 36)]
    [InlineData(120, 74)]
    [InlineData(200, 120)]
    [InlineData(383, 324)]
    [InlineData(800, 710)]
    public void S20875_the_glyph_stands_clear_of_the_foot_and_in_the_middle_where_it_can(double height, double clear)
    {
        var size = MusicForms.GlyphSize(height, clear);
        var lift = MusicForms.GlyphLift(height, clear, size);
        Assert.InRange((height / 2) - lift + (size / 2), 0, clear);
        Assert.InRange((height / 2) - lift - (size / 2), 0, clear);
        Assert.Equal(height > 300, lift == 0);
    }

    [Theory]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    public void S20874_no_box_draws_a_button_without_the_title_or_an_illegible_part(MusicStyle style)
    {
        for (var width = 20; width <= 820; width += 20)
        {
            for (var height = 20; height <= 820; height += 20)
            {
                var place = At(style, width, height);
                if (place.Spec.Item is null)
                {
                    continue;
                }

                Assert.True(place.Parts.Contains(MusicPart.Title), $"{width}x{height}");
                Assert.True(place.Scale * 14 >= ScaleFloor.Text - LayoutMath.Tolerance, $"{width}x{height}: {place.Scale}");
                Assert.True(place.Spec.Controls == 0 || place.Scale * (place.Spec.Item == ItemBase.Thin ? 11 : 14) >= ScaleFloor.Glyph - LayoutMath.Tolerance, $"{width}x{height}: {place.Scale}");
                var lay = PictureLayout.Lay(place.Spec, width, height);
                Assert.True(lay.Picture.Width > 0 && lay.Picture.Height > 0 && lay.Item!.Value.Width > 0, $"{width}x{height}");
            }
        }
    }

    [Theory]
    [InlineData(MusicStyle.Stacked)]
    [InlineData(MusicStyle.FullArt)]
    public void S20874_a_card_grown_both_ways_never_says_less(MusicStyle style)
    {
        for (var ratio = 0.25; ratio <= 4; ratio *= 1.25)
        {
            var before = 0;
            for (var width = 20; width <= 1200; width += 5)
            {
                var height = Math.Max(20, width / ratio);
                var place = At(style, width, height);
                Assert.True(place.Detail >= before, $"{style} {width}x{height:0}: {place.Detail} after {before}");
                before = place.Detail;
            }
        }
    }

    [Fact]
    public void S20874_a_part_hidden_is_in_no_form_and_buttons_alone_still_show()
    {
        List<MusicPart> buttons = [MusicPart.Cover, MusicPart.PlayPause];
        var place = MusicForms.Fit(MusicStyle.Stacked, buttons, 200, 200);
        Assert.Equal(1, place.Spec.Controls);
        Assert.Same(PictureSpec.Bare, MusicForms.Fit(MusicStyle.Stacked, buttons, 20, 20).Spec);
        Assert.Same(PictureSpec.Bare, MusicForms.Fit(MusicStyle.Stacked, [MusicPart.Cover], 400, 400).Spec);
    }

    [Theory]
    [InlineData("Northern Lights", "NL")]
    [InlineData("  (Intro) to nothing", "IT")]
    [InlineData("solo", "S")]
    [InlineData("...", "")]
    [InlineData(null, "")]
    public void S20875_a_cover_that_is_missing_reads_as_the_titles_first_letters(string? title, string letters)
        => Assert.Equal(letters, MusicForms.Letters(title));

    [Fact]
    public void S20875_the_music_glyph_keeps_its_size_on_a_new_card_and_fits_the_least()
    {
        Assert.Equal(32, MusicForms.GlyphSize(383, 383));
        Assert.Equal(12, MusicForms.GlyphSize(20, 20));
        Assert.True(MusicForms.GlyphSize(800, 800) > 100);
    }
}
