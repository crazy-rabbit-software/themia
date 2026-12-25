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
        Assert.Equal((face.Bar.Y, face.Bar.Height), (face.Button.Y, face.Button.Height));
        Assert.Equal(LevelLayout.WidestButton, face.Button.Width);
        Assert.Equal(8, face.Bar.X - face.Button.X - face.Button.Width);
    }

    [Fact]
    public void S22840_without_a_button_the_bar_has_the_whole_body()
    {
        var face = Fit(300, 130, button: false);
        Assert.Equal(0, face.Button.Width);
        Assert.Equal((12.0, 276.0), (face.Bar.X, face.Bar.Width));
    }

    [Fact]
    public void S22840_every_part_stands_in_the_body_on_whole_places_and_a_wider_card_never_has_a_shorter_bar_nor_loses_its_button()
    {
        foreach (var edgeless in new[] { false, true })
        {
            for (var height = 20.0; height <= 600; height += 10)
            {
                var before = default(LevelFace);
                for (var width = 20.0; width <= 800; width += 10)
                {
                    var (face, at) = (Fit(width, height, edgeless: edgeless), $"{width}x{height}");
                    Assert.True(face.Bar.Width >= 1 && face.Bar.Height >= 1, at);
                    foreach (var box in new[] { face.Bar, face.Button })
                    {
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{at}: {box}");
                        Assert.Equal((Math.Floor(box.X), Math.Floor(box.Y)), (box.X, box.Y));
                    }

                    if (face.Button.Width > 0)
                    {
                        Assert.True(face.Bar.Width >= LevelLayout.LeastBar, at);
                    }

                    // The title bar comes at 100 wide and takes the body's height; between its steps nothing is lost.
                    if (width is not 100 and not 20)
                    {
                        Assert.True(before.Button.Width <= 0 || face.Button.Width > 0, at);
                    }

                    before = face;
                }
            }
        }
    }
}
