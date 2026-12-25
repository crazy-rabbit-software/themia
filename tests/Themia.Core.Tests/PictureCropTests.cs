using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21340] Which part of a picture a box shows.</summary>
public class PictureCropTests
{
    [Fact]
    public void S21340_a_wide_picture_is_centred_across_and_a_tall_ones_band_stands_above_its_middle()
    {
        Assert.Equal(new GraphBox(-50, 0, 200, 100), PictureCrop.Of(100, 100, 2));
        Assert.Equal(new GraphBox(0, -30, 100, 200), PictureCrop.Of(100, 100, 0.5));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(0.2)]
    [InlineData(3)]
    public void S21340_the_box_is_covered_and_the_picture_keeps_its_shape(double aspect)
    {
        for (var width = 20.0; width <= 800; width += 39)
        {
            for (var height = 20.0; height <= 800; height += 39)
            {
                var box = PictureCrop.Of(width, height, aspect);
                Assert.True(box.X <= 0.001 && box.Y <= 0.001 && box.X + box.Width >= width - 0.001 && box.Y + box.Height >= height - 0.001);
                Assert.Equal(aspect, box.Width / box.Height, 6);
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void S21340_a_picture_of_no_shape_has_the_box(double aspect)
        => Assert.Equal(new GraphBox(0, 0, 80, 60), PictureCrop.Of(80, 60, aspect));
}
