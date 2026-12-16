using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17860] [S-17861] The gauge base: what fills it, and its one layout and sizing for every widget on it.</summary>
public sealed class GaugeBaseTests
{
    private static readonly GaugeSpec Percent = new(ReadoutRules.Split("100%") with { Lead = true });

    private static readonly GaugeSpec Named = new(ReadoutRules.Split("100%"), Title: true);

    private static readonly GaugeSpec Index = new(new ReadoutText("500", " US AQI"), Title: true);

    [Theory]
    [InlineData(0.31, 0.31)]
    [InlineData(-0.5, 0)]
    [InlineData(1.7, 1)]
    [InlineData(double.NaN, 0)]
    public void S17860_the_arc_is_its_share_of_the_sweep_held_to_0_1(double share, double sweep)
        => Assert.Equal(sweep, new GaugeFill(share, "31", "%").Sweep, 9);

    [Fact]
    public void S17860_without_a_share_the_arc_is_the_empty_track_and_every_other_part_is_optional()
    {
        var fill = new GaugeFill(null, "--");
        Assert.Equal(0, fill.Sweep);
        Assert.Null(fill.Glyph);
        Assert.Null(fill.Title);
        Assert.Null(fill.Role);
        Assert.Empty(fill.Segments);
        Assert.Empty(GaugeSegments.Value(fill.Segments, double.NaN, 0, fill.Role));
    }

    [Fact]
    public void S17861_the_natural_gauge_holds_its_widest_value_and_its_line_as_one_block_centred_inside_its_ring()
    {
        // [S-17841] WR-21: the unit on the value's line at its size, measured so. WR-36 (owner, 2026-12-09: "the text should
        // be more centered though"): the value and its line are one block centred on the ring's centre, its corners 4 inside
        // the ring's inner edge; the line is cut to the chord at the block's foot.
        Assert.True(Percent.Drawn.UnitAtValue);
        foreach (var spec in new[] { Percent, Named, Index })
        {
            var (least, natural) = GaugeLayout.Diameters(spec);
            var inner = (least / 2) - GaugeLayout.Stroke;
            var corner = Math.Sqrt(Math.Pow(GaugeLayout.ValueWidth(spec) / 2, 2) + Math.Pow(GaugeLayout.Stack(spec) / 2, 2));
            Assert.True(corner + GaugeLayout.Room <= inner + 1e-9, $"{spec}: the value crosses the ring");
            Assert.Equal(0, least % 4);
            Assert.True(natural >= GaugeLayout.NaturalFloor);
            Assert.Equal(natural / 2, GaugeLayout.TextTop(spec) + (GaugeLayout.Stack(spec) / 2), 9);
            if (spec.Lines > 0)
            {
                var line = GaugeLayout.LineWidth(spec);
                Assert.InRange(line, 2 * FamilyShape.IconHuge, natural - (2 * GaugeLayout.Stroke));
                var foot = Math.Sqrt(Math.Pow(line / 2, 2) + Math.Pow(GaugeLayout.Stack(spec) / 2, 2));
                Assert.True(foot + GaugeLayout.Room <= (natural / 2) - GaugeLayout.Stroke + 1e-9, $"{spec}: the line crosses the ring");
            }
        }
    }

    [Fact]
    public void S17861_the_arc_sweeps_240_degrees_open_120_at_its_foot_and_the_face_is_its_box()
    {
        // WR-36 (owner, 2026-12-09: "i like the 240 deg one"): from lower left (150) over the top to lower right (390).
        Assert.Equal(150, GaugeLayout.Angle(0));
        Assert.Equal(270, GaugeLayout.Angle(0.5));
        Assert.Equal(390, GaugeLayout.Angle(1));
        Assert.Equal(150, GaugeLayout.Angle(double.NaN));
        Assert.Equal(390, GaugeLayout.Angle(3));

        // One line at most: the name. The face is the ring's box: its top to the arc's ends' feet, half the radius under its centre.
        Assert.Equal(1, Index.Lines);
        Assert.True(GaugeLayout.Natural(Index with { Title = false }) <= GaugeLayout.Natural(Index));
        foreach (var spec in new[] { Percent, Named, Index })
        {
            var face = GaugeLayout.Face(spec);
            var r = (face.Width - GaugeLayout.Stroke) / 2;
            Assert.Equal((GaugeLayout.Stroke / 2) + r + (r / 2) + (GaugeLayout.Stroke / 2), face.Height, 9);
            Assert.True(GaugeLayout.TextTop(spec) + GaugeLayout.Stack(spec) <= face.Height, $"{spec}: the text is taller than the face");
        }

        Assert.Equal(FamilyShape.Track, GaugeLayout.Stroke);
    }

    [Theory]
    [MemberData(nameof(Specs))]
    public void S17861_the_gauge_scales_as_one_in_whole_cells_down_to_its_smallest_text_at_the_floor(GaugeSpec spec)
    {
        // [S-17844] WR-7, WR-14; [S-17840] WR-6; [S-19680] WR-99: the value read at the least, 9 (its glyph 12).
        var sizing = GaugeLayout.Sizing(spec);
        Assert.Empty(sizing.Problems());
        Assert.Equal(StretchRoom.Face, sizing.Room);
        Assert.True(sizing.Min.Width < sizing.Natural.Width && sizing.Max.Width >= sizing.Natural.Width);

        var grid = ItemGrid.Default();
        Assert.All(new[] { sizing.Min, sizing.Natural, sizing.Max }, box => Assert.True(grid.IsWhole(box.Width, 1e-9) && grid.IsWhole(box.Height, 1e-9), $"{box}"));

        var least = GaugeLayout.Least(spec);
        Assert.True(FamilyType.Big28.FontSize * least >= ScaleFloor.Text - 1e-9);
        Assert.True(!spec.Worst.Lead || FamilyType.Big28.FontSize * least >= ScaleFloor.Glyph - 1e-9);
        var face = GaugeLayout.Face(spec, least);
        Assert.InRange(sizing.Min.Width - 24, face.Width, face.Width + 10);
    }

    [Fact]
    public void S17861_a_gauges_parts_are_its_arc_and_value_and_its_caption_line()
    {
        var parts = GaugeLayout.Parts(Index);
        Assert.Equal(FamilyType.Big28.FontSize, parts.Main);
        Assert.Contains(FamilyType.Caption.FontSize, parts.Sizes);
        Assert.DoesNotContain(FamilyType.Caption.FontSize, GaugeLayout.Parts(Percent).Sizes);
    }

    [Fact]
    public void S19680_the_least_scale_is_where_the_value_is_read_with_or_without_a_name_line()
    {
        // WR-99 (owner, 2026-12-16): "also allow the gauge base widgets to be made smaller (like cpu gauge)". The value at 28
        // at 9 DIP sets the least; a glyph before it at 12; the name line does not hold it.
        Assert.Equal(9.0 / 28, GaugeLayout.Least(Named), 9);
        Assert.Equal(9.0 / 28, GaugeLayout.Least(Named with { Title = false }), 9);
        Assert.Equal(12.0 / 28, GaugeLayout.Least(Percent), 9);
        Assert.Equal(12.0 / 28, GaugeLayout.Least(Percent with { Title = true }), 9);
    }

    [Fact]
    public void S19680_a_gauge_with_controls_keeps_its_least_where_its_controls_and_line_are_read()
    {
        // [S-18694] Its controls cannot go: their 16 glyphs at 12, its Caption line at 9.
        Assert.Equal(0.75, GaugeLayout.Least(Named with { Controls = 3 }), 9);
        Assert.Equal(0.75, GaugeLayout.Least(Percent with { Controls = 2 }), 9);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0.76, true)]
    [InlineData(0.75, true)]
    [InlineData(0.74, false)]
    [InlineData(9.0 / 28, false)]
    public void S19680_the_name_line_is_drawn_only_while_it_is_9_DIP_itself(double scale, bool drawn)
    {
        Assert.Equal(drawn, GaugeLayout.Titled(Named, scale));
        Assert.False(GaugeLayout.Titled(Named with { Title = false }, scale));
    }

    [Fact]
    public void S19680_without_its_name_line_the_value_alone_stands_centred_in_the_ring()
    {
        var natural = GaugeLayout.Natural(Named);
        Assert.Equal(GaugeLayout.TextTop(Named), GaugeLayout.TextTop(Named, titled: true), 9);
        Assert.Equal(natural / 2, GaugeLayout.TextTop(Named, titled: false) + (GaugeLayout.Line / 2), 9);
    }

    [Fact]
    public void S19680_the_room_draws_the_face_at_the_scale_its_width_or_height_stops_it()
    {
        var face = GaugeLayout.Face(Named);
        Assert.Equal(1, GaugeLayout.Scale(Named, face.Width, face.Height), 9);
        Assert.Equal(0.5, GaugeLayout.Scale(Named, face.Width / 2, face.Height * 3), 9);
        Assert.Equal(0.25, GaugeLayout.Scale(Named, face.Width * 3, face.Height / 4), 9);
        Assert.Equal(0, GaugeLayout.Scale(Named, -5, face.Height), 9);
    }

    [Theory]
    [InlineData(14, 0.65, true)]
    [InlineData(14, 0.64, false)]
    [InlineData(28, 9.0 / 28, true)]
    public void S19680_a_text_is_drawn_while_it_is_9_DIP_at_the_faces_scale(double size, double scale, bool drawn)
        => Assert.Equal(drawn, GaugeLayout.Draws(size, scale));

    private static readonly GaugeSegment[] Load =
    [
        new(0, 0.7),
        new(0.7, 0.9, ColourRole.Caution),
        new(0.9, 1, ColourRole.Critical),
    ];

    [Theory]
    [InlineData(0.31, ColourRole.TextPrimary)]
    [InlineData(0, ColourRole.TextPrimary)]
    [InlineData(0.8, ColourRole.Caution)]
    [InlineData(0.97, ColourRole.Critical)]
    [InlineData(1, ColourRole.Critical)]
    public void S19681_the_value_takes_its_segments_warning_colour_and_the_plain_text_colour_in_the_normal_range(double share, ColourRole role)
    {
        // WR-100 (owner, 2026-12-16): "also show the value in the gauge color if it is in a special segment like the yellow or red
        // segment. dont show it in primary color when it is in the normal range". Never the accent.
        Assert.Equal(role, GaugeSegments.TextRole(Load, share, null));
        Assert.Equal(role, new GaugeFill(share, "1", "%", Segments: Load).ValueColour);
    }

    [Fact]
    public void S19681_at_a_segments_edge_the_value_is_the_colour_its_arc_ends_in()
    {
        // The arc on a boundary fills the lower segment whole and nothing of the upper ([S-18663]): the text says the same.
        Assert.Equal(ColourRole.TextPrimary, GaugeSegments.TextRole(Load, 0.7, null));
        Assert.Equal(ColourRole.Caution, GaugeSegments.TextRole(Load, 0.9, null));
        Assert.Equal(ColourRole.Caution, GaugeSegments.TextRole(Load, 0.701, null));
        Assert.Equal(ColourRole.Critical, GaugeSegments.TextRole(Load, 0.901, null));

        // A low end that is bad (a drive's free space): critical from the start.
        GaugeSegment[] low = [new(0, 0.1, ColourRole.Critical), new(0.1, 0.3, ColourRole.Caution), new(0.3, 1)];
        Assert.Equal(ColourRole.Critical, GaugeSegments.TextRole(low, 0, null));
        Assert.Equal(ColourRole.Critical, GaugeSegments.TextRole(low, 0.05, null));
        Assert.Equal(ColourRole.TextPrimary, GaugeSegments.TextRole(low, 0.5, null));
    }

    [Fact]
    public void S19681_without_a_reading_the_value_is_disabled_and_a_stated_role_wins()
    {
        Assert.Equal(ColourRole.TextDisabled, GaugeSegments.TextRole(Load, null, null));
        Assert.Equal(ColourRole.TextDisabled, GaugeSegments.TextRole(Load, double.NaN, null));
        Assert.Equal(ColourRole.TextDisabled, new GaugeFill(null, "--", Segments: Load).ValueColour);
        Assert.Equal(ColourRole.TextDisabled, new GaugeFill(0.97, "--", Segments: Load, ValueRole: ColourRole.TextDisabled).ValueColour);
        Assert.Equal(ColourRole.TextSecondary, new GaugeFill(0.5, "0:12", ValueRole: ColourRole.TextSecondary).ValueColour);
    }

    [Fact]
    public void S19681_without_segments_the_value_follows_the_arcs_stated_role_else_is_plain()
    {
        Assert.Equal(ColourRole.TextPrimary, GaugeSegments.TextRole(null, 0.99, null));
        Assert.Equal(ColourRole.TextPrimary, new GaugeFill(0.99, "99", "%").ValueColour);
        Assert.Equal(ColourRole.Caution, GaugeSegments.TextRole(null, 0.5, ColourRole.Caution));
        Assert.Equal(ColourRole.TextPrimary, GaugeSegments.TextRole(null, 0.5, ColourRole.Accent));
        Assert.Equal(ColourRole.TextPrimary, GaugeSegments.TextRole(null, 0.5, ColourRole.TextDisabled));
    }

    [Fact]
    public void S18660_segments_are_optional_in_order_without_overlap_inside_0_1()
    {
        // WR-36 (owner, 2026-12-09): "they are optional though and can also be colored".
        Assert.Empty(new GaugeFill(0.5, "50").Segments);
        Assert.Equal(Load, new GaugeFill(0.5, "50", Segments: Load).Segments);
        Assert.Single(GaugeSegments.Whole(null));
        Assert.Equal(new GaugeSegment(0, 1), GaugeSegments.Whole([])[0]);

        // Touching is fine; out of order, overlapping, empty, reversed or outside 0..1 is the widget's bug.
        Assert.Throws<ArgumentException>(() => new GaugeFill(0.5, "50", Segments: [new(0.5, 1), new(0, 0.5)]));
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

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.31, 0)]
    [InlineData(0.7, 1)]
    [InlineData(0.89, 1)]
    [InlineData(0.9, 2)]
    [InlineData(1, 2)]
    [InlineData(1.5, 2)]
    [InlineData(-1, 0)]
    [InlineData(double.NaN, 0)]
    public void S18661_a_share_is_in_one_segment_on_a_boundary_the_upper_one_1_the_last(double share, int segment)
        => Assert.Equal(segment, GaugeSegments.At(GaugeSegments.Whole(Load), share));

    [Fact]
    public void S18661_the_role_at_the_values_tip_is_its_segments()
    {
        // The segment a value is in, as the item style's pressure reads it: a neutral one, or no segments, the accent; a
        // role the widget states wins (a thing not here).
        Assert.Equal(ColourRole.Accent, GaugeSegments.ArcRole(Load, 0.31, null));
        Assert.Equal(ColourRole.Caution, GaugeSegments.ArcRole(Load, 0.75, null));
        Assert.Equal(ColourRole.Critical, GaugeSegments.ArcRole(Load, 0.97, null));
        Assert.Equal(ColourRole.Critical, GaugeSegments.ArcRole(Load, 0.9, null));
        Assert.Equal(ColourRole.Accent, GaugeSegments.ArcRole(null, 0.97, null));
        Assert.Equal(ColourRole.TextDisabled, GaugeSegments.ArcRole(Load, 0.97, ColourRole.TextDisabled));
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

    public static TheoryData<GaugeSpec> Specs() => new() { Percent, Named, Index };
}
