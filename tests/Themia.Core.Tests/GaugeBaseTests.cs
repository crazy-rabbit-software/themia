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
        Assert.Equal(ColourRole.Accent, fill.Role);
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
        // [S-17844] WR-7, WR-14; [S-17840] WR-6; [S-17842] WR-18: every part at every size, the smallest text 9 at the least.
        var sizing = GaugeLayout.Sizing(spec);
        Assert.Empty(sizing.Problems());
        Assert.Equal(StretchRoom.Face, sizing.Room);
        Assert.True(sizing.Min.Width < sizing.Natural.Width && sizing.Max.Width >= sizing.Natural.Width);

        var grid = ItemGrid.Default();
        Assert.All(new[] { sizing.Min, sizing.Natural, sizing.Max }, box => Assert.True(grid.IsWhole(box.Width, 1e-9) && grid.IsWhole(box.Height, 1e-9), $"{box}"));

        var smallest = spec.Lines > 0 ? FamilyType.Caption.FontSize : FamilyType.Big28.FontSize;
        var least = GaugeLayout.Least(spec);
        Assert.True(smallest * least >= ScaleFloor.Text - 1e-9 || (spec.Worst.Lead && FamilyType.Big28.FontSize * least >= ScaleFloor.Glyph - 1e-9));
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

    public static TheoryData<GaugeSpec> Specs() => new() { Percent, Named, Index };
}
