using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-6590]..[S-6593] A widget's own background image: the path rule and how the fill lies over it.</summary>
public class BackgroundImageTests
{
    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(0.52, 0.5)]
    [InlineData(0, 0.1)]
    [InlineData(-3, 0.1)]
    [InlineData(7, 1)]
    [InlineData(double.NaN, 1)]
    public void S24839_an_opacity_is_on_its_steps_and_never_none(double given, double held)
        => Assert.Equal(held, BackgroundImage.Opacity(given));

    [Fact]
    public void S24839_a_picture_that_shows_in_part_lies_on_the_cards_own_fill()
    {
        var fill = new CardFill(FillKind.Default, new RgbColor(28, 28, 28), 0.72);
        Assert.Equal(fill, BackgroundImage.Under(fill, hasImage: true, 0.5));
        Assert.False(BackgroundImage.Under(fill, hasImage: true, 1).Painted);
        Assert.False(BackgroundImage.Under(fill, hasImage: false, 0.5).Painted);
    }

    [Theory]
    [InlineData(@"C:\Users\me\Pictures\lake.jpg")]
    [InlineData(@"D:\photo.PNG")]
    [InlineData(@"\\nas\share\walls\forest.webp")]
    [InlineData(@"C:\a b\c.jpeg")]
    public void S6591_a_picture_files_full_path_is_kept(string path)
    {
        Assert.True(BackgroundImage.IsImagePath(path));
        Assert.Equal((path, (string?)null), BackgroundImage.Repair(path));
    }

    [Theory]
    [InlineData(@"lake.jpg")]
    [InlineData(@"..\lake.jpg")]
    [InlineData(@"C:\Users\me\notes.txt")]
    [InlineData(@"C:\Users\me\Pictures")]
    [InlineData("https://example.com/lake.jpg")]
    [InlineData("C:\\bad\u0001name.png")]
    public void S6591_anything_else_is_no_image_loudly(string path)
    {
        Assert.False(BackgroundImage.IsImagePath(path));
        var (kept, repair) = BackgroundImage.Repair(path);
        Assert.Equal(string.Empty, kept);
        Assert.NotNull(repair);
    }

    [Fact]
    public void S6591_none_is_no_repair_and_a_path_too_long_is()
    {
        Assert.Equal((string.Empty, (string?)null), BackgroundImage.Repair(null));
        Assert.Equal((string.Empty, (string?)null), BackgroundImage.Repair("   "));

        var long_ = @"C:\" + new string('a', BackgroundImage.MaxPathLength) + ".png";
        Assert.NotNull(BackgroundImage.Repair(long_).Repair);
    }

    [Fact]
    public void S6592_over_an_image_only_a_colour_of_the_widgets_own_is_painted()
    {
        var colour = new CardFill(FillKind.Colour, new RgbColor(0, 0, 0), 0.4);

        Assert.Equal(colour, BackgroundImage.Over(colour, Black(0.4), hasImage: true));
        Assert.Equal(FillKind.Transparent, BackgroundImage.Over(new CardFill(FillKind.Default, null, 1), FillChoice.Default(), hasImage: true).Kind);
        Assert.False(BackgroundImage.Over(new CardFill(FillKind.Default, null, 1), FillChoice.Default(), hasImage: true).Painted);
        Assert.False(BackgroundImage.Over(new CardFill(FillKind.Transparent, null, 0), FillChoice.Transparent(), hasImage: true).Painted);
    }

    private static FillChoice Black(double opacity) => FillChoice.Default().With(dark: true, "#000000", opacity);

    [Fact]
    public void S24886_a_colour_of_ones_own_hides_a_picture_only_where_it_lets_nothing_through()
    {
        Assert.True(BackgroundImage.Hidden(Black(1)));
        Assert.False(BackgroundImage.Hidden(Black(0.4)));
        Assert.False(BackgroundImage.Hidden(FillChoice.Default()));

        // The app-wide card's colour is no colour of the widget's own: its picture lies on it.
        Assert.False(BackgroundImage.Over(new CardFill(FillKind.Colour, new RgbColor(0, 0, 0), 1), FillChoice.Default(), hasImage: true).Painted);
    }

    /// <summary>[S-24839] The words stopped at half while the picture went on fading.</summary>
    [Theory]
    [InlineData(0.3, "30%")]
    [InlineData(0.1, "10%")]
    [InlineData(1, "100%")]
    public void S24839_the_words_say_the_opacity_all_the_way_down(double opacity, string said) => Assert.Equal(said, BackgroundImage.OpacityText(opacity));

    [Fact]
    public void S6592_without_an_image_the_fill_is_drawn_as_it_is()
    {
        var fill = new CardFill(FillKind.Default, null, 1);

        Assert.Equal(fill, BackgroundImage.Over(fill, FillChoice.Default(), hasImage: false));
    }

    [Fact]
    public void S6593_the_menu_line_names_the_file()
    {
        Assert.Equal("lake.jpg", BackgroundImage.Name(@"C:\Users\me\Pictures\lake.jpg"));
        Assert.Equal(string.Empty, BackgroundImage.Name(""));
    }
}
