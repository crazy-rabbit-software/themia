using System.Globalization;
using System.Text.RegularExpressions;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24200]..[S-24204] Bars as they are drawn: every fill inside its track's own shape, on whole pixels.</summary>
public sealed partial class BarPieceTests
{
    public static TheoryData<double, double, double> Bars => new() { { 255, 39, 1 }, { 255, 39, 1.5 }, { 120, 24, 1.25 }, { 77, 13, 1.5 }, { 60, 5, 1.5 }, { 20, 60, 2 }, { 121, 4, 1.25 } };

    [Theory]
    [MemberData(nameof(Bars))]
    public void S24200_a_fill_is_inside_its_tracks_shape_and_begins_on_its_edge_at_every_length(double width, double height, double scale)
    {
        foreach (var upright in new[] { false, true })
        {
            var box = upright ? new GraphBox(0, 0, height, width) : new GraphBox(0, 0, width, height);
            var track = Points(new BarPiece(box, ColourRole.Track) { Radius = 12, Upright = upright }.Outline(scale));
            for (var share = 0.001; share <= 1; share += 0.007)
            {
                var fill = Points(BarPiece.Filled(box, 12, 0, BarPiece.Reach(width, share), ColourRole.Accent, 1, upright).Outline(scale));
                Assert.NotEmpty(fill);
                Assert.All(fill, p => Assert.True(Inside(track, p), $"{share}: {p} is outside the track"));
                Assert.Equal(upright ? track.Max(p => p.Y) : 0, upright ? fill.Max(p => p.Y) : fill.Min(p => p.X), 3);
            }

            Assert.Equal(track.Distinct().Order(), Points(BarPiece.Filled(box, 12, 0, width, ColourRole.Accent, 1, upright).Outline(scale)).Distinct().Order());
        }
    }

    [Fact]
    public void S24200_a_section_cut_straight_inside_a_round_corner_follows_the_corner()
    {
        var bar = new TimeBar([new(1, 0.05), new(1, 1)]);
        foreach (var piece in TimeBars.Pieces(bar, 100, 40))
        {
            var track = Points(new BarPiece(piece.Track!.Value, ColourRole.Track) { Radius = piece.Radius }.Outline(1.5));
            Assert.All(Points(piece.Outline(1.5)), p => Assert.True(Inside(track, p), $"{piece.Box}: {p}"));
        }
    }

    [Fact]
    public void S24200_two_parts_of_one_fill_have_one_shape()
    {
        // The end of the whole is round over both, however short the second is.
        var arch = new MeterArch(new(0, 0, 200, 40), 0.2, ColourRole.Accent, 40, 12, []) { Straight = true, Then = 0.02 };
        var pieces = MeterArches.Pieces(arch, 2);
        Assert.Equal([ColourRole.Track, ColourRole.Accent, ColourRole.AccentSecond], pieces.Select(p => p.Role));
        Assert.Equal((40, 44), (pieces[2].Box.X, pieces[2].Box.X + pieces[2].Box.Width));
        Assert.Equal([44.0, 44.0], pieces.Skip(1).Select(p => p.Tip!.Value));
        Assert.True(Points(pieces[1].Outline(1)).Where(p => p.Y == 0).Max(p => p.X) < 40);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(double.NaN, 0)]
    [InlineData(-1, 0)]
    [InlineData(0.0001, 2)]
    [InlineData(0.5, 100)]
    [InlineData(7, 200)]
    public void S24201_nothing_is_nothing_and_anything_can_be_seen(double share, double reach)
    {
        Assert.Equal(reach, BarPiece.Reach(200, share));
        Assert.Equal(reach > 0 ? 2 : 1, TimeBars.Pieces(TimeBar.Of(share), 200, 40).Count);
        Assert.Equal(reach > 0 ? 1 : 0, MeterArches.Value(MeterLayout.Band(new(0, 0, 200, 80)) with { Share = share }, 2).Count);
        Assert.Equal(reach > 0 ? 2 : 1, ChartRules.Drawn(new(0, 0, 200, 4), 2, share, 0, ColourRole.Accent, 1, false, (ColourRole.Track, 1)).Count);
    }

    [Fact]
    public void S24201_a_range_is_a_dot_at_least_inside_its_track()
    {
        foreach (var at in new[] { 0.001, 0.5, 1 })
        {
            var dot = ChartRules.Drawn(new(0, 0, 80, 4), 2, at, at, ColourRole.Accent, 1, false, (ColourRole.Track, 1))[1].Box;
            Assert.Equal(4, dot.Width, 6);
            Assert.True(dot.X >= 0 && dot.X + dot.Width <= 80);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void S24202_columns_end_on_one_row_of_pixels_whatever_their_height(double scale)
    {
        const double Foot = 61;
        for (var tall = 1; tall < Foot; tall++)
        {
            var box = CardPixels.Edges(new(tall * 3, Foot - tall, 2, tall), scale);
            Assert.Equal(CardPixels.Edge(Foot, scale), box.Y + box.Height, 6);
            Assert.All(new[] { box.X, box.Y, box.X + box.Width }, edge => Assert.Equal(Math.Round(edge * scale), edge * scale, 6));
        }
    }

    [Fact]
    public void S24202_a_line_runs_past_the_sides_it_ends_on_and_no_other_end()
    {
        var field = new TraceField(100, 40, 1.01, 1);
        var whole = field.Reaching([new(0, 10), new(50, 30), new(100, 5)]);
        Assert.Equal(5, whole.Count);
        Assert.True(whole[0].X < -1 && whole[^1].X > 102);
        Assert.Equal(new ChartPoint(101, 5), whole[^2]);
        Assert.Equal(2, field.Reaching([new(20, 10), new(50, 30)]).Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    public void S24203_a_band_is_one_outline_with_its_sides_and_its_cut_ends_on_whole_pixels(double scale)
    {
        var arch = MeterArches.OnPixels(MeterLayout.Band(new(0, 0, 255, 85)), scale);
        Assert.All(new[] { arch.Stroke, arch.Box.Width, arch.Box.Height }, v => Assert.Equal(Math.Round(v * scale), v * scale, 6));
        foreach (var (from, to) in new[] { (0.02, 0.05), (0.4, 0.61), (0.93, 0.97) })
        {
            // Where it is cut both its corners are on one line of pixels: on a leg by their height, on the top by their place across.
            var cut = Points(MeterArches.Outline(arch, new(from, to, null, false, false), scale));
            var top = from is 0.4;
            Assert.Equal(4, cut.Count);
            Assert.All(cut, p => Assert.Equal(Math.Round((top ? p.X : p.Y) * scale), (top ? p.X : p.Y) * scale, 2));
            Assert.Equal(2, cut.Select(p => top ? p.X : p.Y).Distinct().Count());
        }
    }

    [Fact]
    public void S24204_a_gauges_round_end_stops_at_its_regions_end()
    {
        var band = MeterLayout.Band(new(0, 0, 255, 85)) with { Regions = [new(0, 0.6), new(0.6, 0.85, ColourRole.Caution), new(0.85, 1, ColourRole.Critical)] };
        var (length, track) = (MeterArches.Length(band), MeterArches.Track(band, 2));
        for (var share = 0.01; share <= 1; share += 0.003)
        {
            var value = MeterArches.Value(band with { Share = share }, 2);
            var (last, own) = (value[^1], track[value.Count - 1]);
            if (value.Count < 3 && last.RoundEnd && last.To - last.From > band.Stroke / length)
            {
                Assert.True(last.To + (band.Stroke / 2 / length) <= own.To + 1e-9, $"{share}: {last} in {own}");
            }

            Assert.True(last.To <= share + 1e-9);
        }
    }

    internal static List<(double X, double Y)> Points(string outline)
        => [.. Number().Matches(outline).Select(m => (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)))];

    /// <summary>Whether a point is inside a convex outline, its edge with it.</summary>
    private static bool Inside(List<(double X, double Y)> outline, (double X, double Y) point)
        => outline.Zip(outline.Skip(1).Append(outline[0])).All(e => ((e.Second.X - e.First.X) * (point.Y - e.First.Y)) - ((e.Second.Y - e.First.Y) * (point.X - e.First.X)) >= -0.01);

    [GeneratedRegex("[ML](-?[0-9.]+),(-?[0-9.]+)")]
    private static partial Regex Number();
}
