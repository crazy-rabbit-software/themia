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

    private static readonly GaugeSpec Index = new(new ReadoutText("500", " US AQI"), Detail: true);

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
        Assert.Null(fill.Detail);
        Assert.Equal(ColourRole.Accent, fill.Role);
    }

    [Fact]
    public void S17861_the_natural_gauge_holds_its_widest_value_and_its_lines_inside_its_ring()
    {
        // [S-17841] WR-21: the unit on the value's line at its size, measured so. WR-33 (owner, 2026-12-09: "the arc should
        // actually go over the name as well"): the value and its lines stand on the ring's foot, the value's top corners 4
        // inside its inner edge; the lines' chord holds them.
        Assert.True(Percent.Drawn.UnitAtValue);
        foreach (var spec in new[] { Percent, Named, Index, Index with { Title = true } })
        {
            var (least, natural) = GaugeLayout.Diameters(spec);
            var inner = (least / 2) - GaugeLayout.Stroke;
            var corner = Math.Sqrt(Math.Pow(GaugeLayout.ValueWidth(spec) / 2, 2) + Math.Pow(GaugeLayout.Stack(spec) - (GaugeLayout.Stroke / 2), 2));
            Assert.True(corner + GaugeLayout.Room <= inner + 1e-9, $"{spec}: the value crosses the ring");
            Assert.Equal(0, least % 4);
            Assert.True(natural >= GaugeLayout.NaturalFloor);
            if (spec.Lines > 0)
            {
                Assert.InRange(GaugeLayout.LineWidth(spec), 2 * FamilyShape.IconHuge, natural - (2 * GaugeLayout.Stroke));
            }
        }
    }

    [Fact]
    public void S17861_the_lines_stand_in_the_bowl_the_ring_grows_for_them_and_the_face_is_the_rings_box()
    {
        var bare = Index with { Detail = false };
        var one = Index;
        var two = Index with { Title = true };
        Assert.True(GaugeLayout.Natural(bare) < GaugeLayout.Natural(one) && GaugeLayout.Natural(one) < GaugeLayout.Natural(two));
        foreach (var spec in new[] { bare, one, two })
        {
            var face = GaugeLayout.Face(spec);
            Assert.Equal((face.Width / 2) + (GaugeLayout.Stroke / 2), face.Height, 9);
            Assert.True(face.Height >= GaugeLayout.Stack(spec) + GaugeLayout.Room, $"{spec}: the text is taller than the bowl");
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
    public void S17861_a_gauges_parts_are_its_arc_and_value_and_a_caption_line_each()
    {
        var parts = GaugeLayout.Parts(Index);
        Assert.Equal(FamilyType.Big28.FontSize, parts.Main);
        Assert.Contains(FamilyType.Caption.FontSize, parts.Sizes);
        Assert.DoesNotContain(FamilyType.Caption.FontSize, GaugeLayout.Parts(Percent).Sizes);
    }

    public static TheoryData<GaugeSpec> Specs() => new() { Percent, Named, Index, Index with { Title = true } };
}
