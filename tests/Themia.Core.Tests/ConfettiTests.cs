using Themia.Core.Motion;
using Xunit;

namespace Themia.Core.Tests;

public sealed class ConfettiTests
{
    private const double W = 580;
    private const double H = 420;

    [Fact]
    public void S23624_a_seed_gives_the_same_burst_every_time_and_another_seed_another()
    {
        var burst = Confetti.Burst(23, W, H, 7);

        Assert.Equal(Confetti.Count, burst.Count);
        Assert.Equal(burst, Confetti.Burst(23, W, H, 7));
        Assert.NotEqual(burst, Confetti.Burst(24, W, H, 7));
        Assert.Equal(Enumerable.Range(0, 7), burst.Select(p => p.Hue).Distinct().Order());
    }

    [Fact]
    public void S23624_a_burst_is_short_every_piece_unseen_before_its_throw_and_from_the_end_on()
    {
        Assert.InRange(Confetti.DurationMs, 1500, 2500);
        foreach (var piece in Confetti.Burst(23, W, H, 7))
        {
            Assert.InRange(piece.DelayMs, 0, Confetti.ThrowMs);
            Assert.Equal(0, Confetti.At(piece, piece.DelayMs - 1).Opacity);
            Assert.Equal(1, Confetti.At(piece, piece.DelayMs + 1).Opacity);
            Assert.Equal(0, Confetti.At(piece, Confetti.DurationMs).Opacity, 9);
            Assert.Equal(0, Confetti.At(piece, Confetti.DurationMs * 2).Opacity, 9);
        }
    }

    [Theory]
    [InlineData(1, W, H)]
    [InlineData(2, W, 160)]
    [InlineData(3, 300, 900)]
    public void S23624_no_piece_leaves_the_panels_sides_or_its_top(int seed, double width, double height)
    {
        foreach (var piece in Confetti.Burst(seed, width, height, 7))
        {
            for (var ms = 0.0; ms <= Confetti.DurationMs; ms += 20)
            {
                var at = Confetti.At(piece, ms);
                Assert.InRange(at.X, 0, width);
                Assert.True(at.Y >= 0, $"over the top at {ms} ms");
                Assert.InRange(at.Seen, 0.1, 1);
                Assert.True(double.IsFinite(at.Degrees));
            }
        }
    }

    [Fact]
    public void S23624_it_is_thrown_from_below_the_two_lower_corners_and_sinks_after_its_rise()
    {
        var burst = Confetti.Burst(23, W, H, 7);

        Assert.Equal(burst.Count / 2, burst.Count(p => p.X == 0 && p.Reach > 0));
        Assert.Equal(burst.Count / 2, burst.Count(p => p.X == W && p.Reach < 0));
        foreach (var piece in burst)
        {
            Assert.True(Confetti.At(piece, 0).Y > H);
            var ys = Enumerable.Range(0, 111).Select(i => Confetti.At(piece, i * 20).Y).ToList();
            var top = ys.IndexOf(ys.Min());
            Assert.True(top < ys.Count - 1, "it never sank");
            Assert.Equal(ys.Skip(top).Order(), ys.Skip(top));
        }
    }

    [Theory]
    [InlineData(0, 100, 7)]
    [InlineData(100, 0, 7)]
    [InlineData(double.NaN, 100, 7)]
    [InlineData(100, double.PositiveInfinity, 7)]
    [InlineData(100, 100, 0)]
    public void S23624_there_is_no_burst_over_no_panel(double width, double height, int hues)
        => Assert.Empty(Confetti.Burst(23, width, height, hues));

    [Fact]
    public void S23623_confetti_falls_as_pro_comes_into_sight_and_not_as_the_page_is_drawn_again()
    {
        var cue = new ConfettiCue();

        // Another tab, the licence's, drawn again, away, back.
        Assert.Equal([false, true, false, false, false, true], new[] { false, true, true, true, false, true }.Select(cue.Falls));
    }
}
