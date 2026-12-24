using Themia.Core.Astronomy;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21270] A pass across the sky as points to draw.</summary>
public sealed class SkyTrackTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);

    private static readonly SkySpan Pass = new(Start, Start.AddHours(8));

    /// <summary>A body that climbs to 20 degrees in the middle of the pass.</summary>
    private static double Bow(DateTimeOffset at) => 20 * Math.Sin(Math.PI * Pass.ShareOf(at));

    [Fact]
    public void S21270_a_pass_stands_on_the_horizon_at_both_ends_and_reaches_the_top_once()
    {
        var points = SkyTrack.Points(Pass, Bow, 0);

        Assert.Equal((0, 0), (points[0].X, Math.Round(points[0].Y, 9)));
        Assert.Equal((1, 0), (points[^1].X, Math.Round(points[^1].Y, 9)));
        Assert.Equal(1, points.Max(p => p.Y), 9);
        Assert.Equal(0.5, points.MaxBy(p => p.Y).X, 9);
    }

    [Fact]
    public void S21270_a_part_of_the_pass_is_the_same_curve_on_the_same_scale()
    {
        var part = SkyTrack.Points(Pass, Bow, 0, 0, 0.25);

        Assert.Equal(0.25, part[^1].X, 9);
        Assert.Equal(Math.Sin(Math.PI / 4), part[^1].Y, 6);
    }

    [Fact]
    public void S21270_an_end_a_fraction_of_a_degree_off_the_horizon_runs_into_it_without_a_kink()
    {
        var points = SkyTrack.Points(Pass, at => Bow(at) + 0.6, 0);

        Assert.Equal(0, points[0].Y, 9);
        Assert.Equal(0, points[^1].Y, 9);
        Assert.InRange(points[1].Y / points[2].Y, 0.49, 0.51);
    }

    [Theory]
    [InlineData(300, 60, 60)]
    [InlineData(200, 600, 100)]
    [InlineData(800, 560, 400)]
    [InlineData(100, -4, 0)]
    public void S21270_a_path_is_never_higher_than_half_its_width(double width, double room, double high)
        => Assert.Equal(high, SkyTrack.Rise(width, room));

    [Fact]
    public void S21270_a_body_that_stays_under_the_horizon_draws_nothing()
        => Assert.Empty(SkyTrack.Points(Pass, _ => -3, 0));

    [Fact]
    public void S21270_a_span_covers_overlaps_and_shares()
    {
        var night = new SkySpan(Start.AddHours(2), Start.AddHours(6));

        Assert.True(Pass.Covers(night));
        Assert.False(night.Covers(Pass));
        Assert.True(night.Overlaps(Pass));
        Assert.False(Pass.Overlaps(new SkySpan(Pass.To, Pass.To.AddHours(1))));
        Assert.Equal(0.25, Pass.ShareOf(night.From), 9);
        Assert.Equal(0, new SkySpan(Start, Start).ShareOf(Start));
    }
}
