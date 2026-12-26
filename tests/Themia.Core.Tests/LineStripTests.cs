using Themia.Core.Geometry;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24302] A grid's lines from strips one pixel high.</summary>
public sealed class LineStripTests
{
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void S24302_a_line_covers_the_pixels_its_crisp_centre_names(double scale)
    {
        for (var width = 1; width <= 4; width++)
        {
            for (var dip = 0.0; dip < 60; dip += 3.7)
            {
                var first = LineStrip.FirstPixel(dip, scale, width);
                Assert.Equal(GridGeometry.CrispLine(dip, scale, width) * scale, first + (width / 2.0), 6);
            }
        }
    }

    [Fact]
    public void S24302_what_lies_past_an_end_is_left_out()
    {
        Assert.Equal([true, false, false, true], LineStrip.Covered(4, [-1, 3, 9], 2));
        Assert.Empty(LineStrip.Covered(-3, [0], 1));
    }

    [Fact]
    public void S24302_the_two_strips_together_draw_every_pixel_of_a_level_line_once()
    {
        var covered = LineStrip.Covered(100, [0, 20, 40, 60, 80], 2);
        var upright = LineStrip.Pixels(covered, true, 128, 255, 255, 255);
        var level = LineStrip.Pixels(covered, false, 128, 255, 255, 255);
        for (var i = 0; i < covered.Length; i++)
        {
            Assert.Equal(128, upright[(i * 4) + 3] + level[(i * 4) + 3]);
        }
    }

    [Fact]
    public void S24302_the_colour_is_premultiplied()
        => Assert.Equal<byte>([20, 40, 80, 102, 0, 0, 0, 0], LineStrip.Pixels([true, false], true, 102, 200, 100, 50));
}
