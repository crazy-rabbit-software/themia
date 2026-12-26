using Themia.Core.Geometry;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24304] The local grid's lines as a picture no larger than its fade.</summary>
public sealed class LocalGridPictureTests
{
    private static readonly ScreenMetrics Screen = new(1920, 1080);

    /// <summary>Colours that are their own step.</summary>
    private static readonly uint[] Steps = [.. Enumerable.Range(0, LocalGrid.Steps + 1).Select(k => (uint)k)];

    private static FracRect Target(double x, double y) => GridGeometry.Settle(new FracRect(x, y, 0.15, 0.2), Screen);

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void S24304_a_line_is_drawn_at_its_places_strength_and_nothing_else_is(double scale)
    {
        var target = Target(0.4, 0.3);
        var picture = new LocalGridPicture(Screen, scale);
        var (left, top, width, height) = picture.Box(target);
        var pixels = new uint[width * height];
        Array.Fill(pixels, 99u);

        picture.Draw(target, pixels, Steps);

        var line = GridGeometry.LineWidthsPx(scale).Minor;
        var (columns, rows) = GridGeometry.GridDims(Screen);
        var upright = LineStrip.Covered(4000, Enumerable.Range(0, columns + 1).Select(c => LineStrip.FirstPixel(GridGeometry.LinePixel(c, true, Screen, scale), scale, line)), line);
        var level = LineStrip.Covered(4000, Enumerable.Range(0, rows + 1).Select(r => LineStrip.FirstPixel(GridGeometry.LinePixel(r, false, Screen, scale), scale, line)), line);
        var box = LocalGrid.Lit(target, Screen);
        var radius = LocalGrid.RadiusDip(Screen);
        for (var y = 0; y < height; y += 3)
        {
            for (var x = 0; x < width; x++)
            {
                var at = pixels[(y * width) + x];
                if (!upright[left + x] && !level[top + y])
                {
                    Assert.Equal(0u, at);
                    continue;
                }

                var strength = LocalGrid.Strength(box, (left + x + 0.5) / scale, (top + y + 0.5) / scale, radius) * LocalGrid.Steps;
                if (Math.Abs(strength - Math.Round(strength)) > 1e-6)
                {
                    Assert.Equal((uint)Math.Ceiling(strength), at);
                }
            }
        }
    }

    [Fact]
    public void S24304_the_picture_is_the_fade_and_no_more_and_the_same_size_wherever_the_box_is()
    {
        var picture = new LocalGridPicture(Screen, 1.5);
        var here = picture.Box(Target(0.1, 0.1));
        var there = picture.Box(Target(0.5, 0.6));

        Assert.Equal((here.Width, here.Height), (there.Width, there.Height));
        var box = LocalGrid.Lit(Target(0.1, 0.1), Screen);
        var reach = 2 * LocalGrid.RadiusDip(Screen);
        Assert.InRange(here.Width, (box.Width + reach) * 1.5, ((box.Width + reach) * 1.5) + 2);
        Assert.InRange(here.Height, (box.Height + reach) * 1.5, ((box.Height + reach) * 1.5) + 2);
    }

    [Fact]
    public void S24304_no_line_runs_past_the_screens_edge()
    {
        var target = Target(0, 0);
        var picture = new LocalGridPicture(Screen, 1);
        var (left, top, width, height) = picture.Box(target);
        var pixels = new uint[width * height];

        picture.Draw(target, pixels, Steps);

        Assert.True(left < 0 && top < 0);
        Assert.All(Enumerable.Range(0, width * -top), i => Assert.Equal(0u, pixels[i]));
        Assert.All(Enumerable.Range(0, height), y => Assert.Equal(0u, pixels[y * width]));
    }

    [Fact]
    public void S24304_an_opaque_line_is_as_strong_as_the_levels_make_it()
    {
        var strengths = LocalGridPicture.Strengths(1);
        Assert.Equal(0, strengths[0]);
        Assert.Equal(LocalGrid.PeakOpacity / LocalGrid.Steps, strengths[1], 9);
        Assert.Equal(LocalGrid.PeakOpacity, strengths[^1], 9);
        Assert.All(LocalGridPicture.Strengths(0.5).Zip(strengths), pair => Assert.True(pair.First <= pair.Second));
    }

    [Fact]
    public void S24304_an_unusable_screen_has_no_picture()
        => Assert.Equal(default, new LocalGridPicture(new ScreenMetrics(0, 0), 1).Box(new FracRect(0, 0, 0.1, 0.1)));
}
