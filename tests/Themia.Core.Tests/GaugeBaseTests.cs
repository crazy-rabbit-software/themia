using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17861] [S-18660] The gauge's arc: its one geometry, its segments and the value drawn over them.</summary>
public sealed class GaugeBaseTests
{
    [Fact]
    public void S17861_the_arc_sweeps_240_degrees_open_120_at_its_foot()
    {
        // WR-36 (owner, 2026-12-09: "i like the 240 deg one"): from lower left (150) over the top to lower right (390).
        Assert.Equal(150, GaugeLayout.Angle(0));
        Assert.Equal(270, GaugeLayout.Angle(0.5));
        Assert.Equal(390, GaugeLayout.Angle(1));
        Assert.Equal(150, GaugeLayout.Angle(double.NaN));
        Assert.Equal(390, GaugeLayout.Angle(3));

        Assert.Equal(FamilyShape.Track, GaugeLayout.Stroke);
    }

    private static readonly GaugeSegment[] Load =
    [
        new(0, 0.7),
        new(0.7, 0.9, ColourRole.Caution),
        new(0.9, 1, ColourRole.Critical),
    ];

    [Fact]
    public void S19681_only_caution_and_critical_are_warnings_never_the_accent()
        => Assert.Equal(new HashSet<ColourRole> { ColourRole.Caution, ColourRole.Critical }, Enum.GetValues<ColourRole>().Where(GaugeSegments.Warns).ToHashSet());

    [Fact]
    public void S18660_segments_are_optional_in_order_without_overlap_inside_0_1()
    {
        // WR-36 (owner, 2026-12-09): "they are optional though and can also be colored".
        Assert.Empty(GaugeSegments.Checked(null));
        Assert.Equal(Load, GaugeSegments.Checked(Load));
        Assert.Single(GaugeSegments.Whole(null));
        Assert.Equal(new GaugeSegment(0, 1), GaugeSegments.Whole([])[0]);

        // Touching is fine; out of order, overlapping, empty, reversed or outside 0..1 is the widget's bug.
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(0.5, 1), new(0, 0.5)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(0, 0.6), new(0.5, 1)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(0.3, 0.3)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(0.5, 0.2)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(-0.1, 0.2)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(0.5, 1.2)]));
        Assert.Throws<ArgumentException>(() => GaugeSegments.Checked([new(double.NaN, 0.2)]));

        // A stretch the segments leave open is the neutral track: the track is always the whole arc.
        var whole = GaugeSegments.Whole([new(0.2, 0.4, ColourRole.Caution), new(0.6, 0.8, ColourRole.Critical)]);
        Assert.Equal(
            [new(0, 0.2), new(0.2, 0.4, ColourRole.Caution), new(0.4, 0.6), new(0.6, 0.8, ColourRole.Critical), new(0.8, 1)],
            whole);
    }

    [Fact]
    public void S18663_the_value_is_drawn_in_its_segments_each_stretch_its_own_colour()
    {
        // WR-43 (owner, 2026-12-10): "the gauge should always show the segments, when the value is over the segment value as
        // well"; "the gauge should only show inside of the segment with the given color, not all of the segements in the max
        // segment color". At 97 %: the accent to 70 %, Caution to 90 %, Critical to the value, the track's gaps kept.
        const double gap = 2;
        var track = GaugeSegments.Track(Load, gap);
        var value = GaugeSegments.Value(Load, 0.97, gap);
        Assert.Equal(new ColourRole?[] { ColourRole.Accent, ColourRole.Caution, ColourRole.Critical }, value.Select(s => s.Role));
        Assert.Equal(track[0], value[0] with { Role = null });
        Assert.Equal(track[1], value[1] with { Role = ColourRole.Caution });
        Assert.Equal(track[2].From, value[2].From);
        Assert.Equal(GaugeLayout.Angle(0.97), value[2].To);
        Assert.True(value[0].RoundStart);
        Assert.False(value[0].RoundEnd);
        Assert.False(value[2].RoundStart);
        Assert.True(value[2].RoundEnd);

        // Inside the first segment: one stretch, the accent, round at the value.
        var low = Assert.Single(GaugeSegments.Value(Load, 0.31, gap));
        Assert.Equal((GaugeLayout.Start, GaugeLayout.Angle(0.31), (ColourRole?)ColourRole.Accent, true, true), (low.From, low.To, low.Role, low.RoundStart, low.RoundEnd));

        // On a boundary the value fills the lower segment whole and nothing of the upper one; in a gap likewise.
        Assert.Equal(track[0], Assert.Single(GaugeSegments.Value(Load, 0.7, gap)) with { Role = null });
        Assert.Single(GaugeSegments.Value(Load, 0.7 + (gap / 4 / GaugeLayout.Sweep), gap));

        // Without segments: one stretch in the accent. A stated role (a thing not here) colours every stretch.
        Assert.Equal(ColourRole.Accent, Assert.Single(GaugeSegments.Value(null, 0.97, 0)).Role);
        Assert.All(GaugeSegments.Value(Load, 0.97, gap, ColourRole.TextDisabled), s => Assert.Equal(ColourRole.TextDisabled, s.Role));

        // No reading, or none of the sweep: no value arc.
        Assert.Empty(GaugeSegments.Value(Load, double.NaN, gap));
        Assert.Empty(GaugeSegments.Value(Load, 0, gap));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(0.75 * 1.5)]
    [InlineData(0.1)]
    public void S18661_the_gap_between_segments_is_whole_device_pixels_never_under_one(double pixels)
    {
        const double r = 66;
        var degrees = GaugeSegments.GapDegrees(r, pixels);
        var dip = 2 * r * Math.Sin(degrees * Math.PI / 360);
        var drawn = dip * pixels;
        Assert.Equal(Math.Round(drawn), drawn, 6);
        Assert.True(drawn >= 1 - 1e-9);
        Assert.Equal(Math.Max(1, Math.Round(GaugeLayout.Gap * pixels, MidpointRounding.AwayFromZero)), drawn, 6);
        Assert.Equal(0, GaugeSegments.GapDegrees(0, pixels));
    }

    [Fact]
    public void S18661_the_track_is_drawn_in_its_segments_a_gap_between_two_round_at_the_arcs_ends()
    {
        // No segments: one stretch, the whole 240, round at both ends.
        Assert.Equal([new GaugeSpan(150, 390, null, true, true)], GaugeSegments.Track(null, 2));

        var spans = GaugeSegments.Track(Load, 2);
        Assert.Equal(3, spans.Count);
        Assert.Equal(new GaugeSpan(150, GaugeLayout.Angle(0.7) - 1, null, true, false), spans[0]);
        Assert.Equal(new GaugeSpan(GaugeLayout.Angle(0.7) + 1, GaugeLayout.Angle(0.9) - 1, ColourRole.Caution, false, false), spans[1]);
        Assert.Equal(new GaugeSpan(GaugeLayout.Angle(0.9) + 1, 390, ColourRole.Critical, false, true), spans[2]);

        // A segment too short for its gaps is not drawn.
        Assert.Equal(2, GaugeSegments.Track([new(0, 0.5), new(0.5, 0.501), new(0.501, 1)], 2).Count);
    }
}
