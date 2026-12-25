using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22840] Where a level's bar and its button stand (volume, brightness), in every box.</summary>
public sealed class LevelLayoutTests
{
    private static LevelFace Fit(double width, double height, bool button = true, bool edgeless = false)
    {
        var bar = width >= 100 && height >= 60 ? HeadLayout.NaturalBand : 0;
        return LevelLayout.Fit(new MeterRoom(width, height, bar, Edgeless: edgeless), button);
    }

    [Fact]
    public void S22840_a_new_card_is_the_glyph_and_a_thick_bar_under_the_title_bar()
    {
        Assert.Equal((300.0, 60.0), (LevelLayout.Natural(new HeadConfig()).Natural.Width, LevelLayout.Natural(new HeadConfig()).Natural.Height));
        var face = Fit(300, 60);
        Assert.False(face.Plated);
        Assert.Equal(12 + FamilyShape.Icon + 8, face.Bar.X);
        Assert.Equal(288, face.Bar.X + face.Bar.Width);
        Assert.InRange(face.Bar.Height, 12, 16);
    }

    [Fact]
    public void S22840_a_higher_card_has_a_plated_button_as_high_as_its_bar()
    {
        var face = Fit(300, 130);
        Assert.True(face.Plated);
        Assert.Equal((face.Bar.Y, face.Bar.Height), (face.Lead.Y, face.Lead.Height));
        Assert.Equal(LevelLayout.WidestButton, face.Lead.Width);
        Assert.Equal(8, face.Bar.X - face.Lead.X - face.Lead.Width);
    }

    [Fact]
    public void S22965_a_level_without_a_button_has_its_icon_before_the_bar_where_a_buttons_glyph_stands()
    {
        foreach (var height in new[] { 60.0, 130, 400 })
        {
            var face = Fit(300, height, button: false);
            Assert.False(face.Plated);
            Assert.Equal((12.0, (double)FamilyShape.Icon, (double)FamilyShape.Icon), (face.Lead.X, face.Lead.Width, face.Lead.Height));
            Assert.InRange(face.Lead.Y + (face.Lead.Height / 2) - face.Bar.Y - (face.Bar.Height / 2), -1, 1);
            Assert.Equal((12.0 + FamilyShape.Icon + 8, 288.0), (face.Bar.X, face.Bar.X + face.Bar.Width));
        }

        // Volume over Brightness, as new cards: their bars and glyphs stand under each other.
        var (volume, brightness) = (Fit(300, 60), Fit(300, 60, button: false));
        Assert.Equal(volume.Bar, brightness.Bar);
        Assert.Equal(volume.Lead.X + (volume.Lead.Width / 2), brightness.Lead.X + (brightness.Lead.Width / 2));
    }

    [Fact]
    public void S22965_in_a_small_card_the_plate_goes_before_the_icon()
    {
        var face = Fit(90, 50);
        Assert.False(face.Plated);
        Assert.True(face.Lead.Width >= FamilyShape.Icon);
        Assert.Equal(Fit(90, 50, button: false).Bar, face.Bar);
    }

    [Fact]
    public void S22840_every_part_stands_in_the_body_on_whole_places_and_a_wider_card_never_has_a_shorter_bar_nor_loses_its_icon()
    {
        foreach (var (edgeless, button) in new[] { (false, true), (true, true), (false, false), (true, false) })
        {
            for (var height = 20.0; height <= 600; height += 10)
            {
                var before = default(LevelFace);
                for (var width = 20.0; width <= 800; width += 10)
                {
                    var (face, at) = (Fit(width, height, button, edgeless), $"{width}x{height}");
                    Assert.True(face.Bar.Width >= 1 && face.Bar.Height >= 1, at);
                    foreach (var box in new[] { face.Bar, face.Lead })
                    {
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{at}: {box}");
                        Assert.Equal((Math.Floor(box.X), Math.Floor(box.Y)), (box.X, box.Y));
                    }

                    if (face.Lead.Width > 0)
                    {
                        Assert.True(face.Bar.Width >= LevelLayout.LeastBar, at);
                    }

                    // The title bar comes at 100 wide and takes the body's height; between its steps nothing is lost.
                    if (width is not 100 and not 20)
                    {
                        Assert.True(before.Lead.Width <= 0 || face.Lead.Width > 0, at);
                    }

                    before = face;
                }
            }
        }
    }
}
