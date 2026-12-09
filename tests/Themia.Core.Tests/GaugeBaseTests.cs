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
    public void S17861_the_natural_gauge_holds_its_widest_value_with_the_unit_at_the_values_size()
    {
        // [S-17841] WR-21: the unit on the value's line at its size, measured so; 24 either side of the bowl, 8 over its foot.
        Assert.True(Percent.Drawn.UnitAtValue);
        foreach (var spec in new[] { Percent, Index })
        {
            var (least, natural) = GaugeLayout.Diameters(spec);
            Assert.True(least - 48 >= GaugeLayout.ValueWidth(spec), $"{spec}: the value is cut");
            Assert.True((least / 2) - 8 >= FamilyType.Big28.LineHeight);
            Assert.Equal(0, least % 4);
            Assert.True(natural >= GaugeLayout.NaturalFloor);
        }
    }

    [Fact]
    public void S17861_a_line_under_the_arc_adds_its_caption_line_to_the_face()
    {
        var bare = GaugeLayout.Face(Index with { Detail = false });
        var one = GaugeLayout.Face(Index);
        var two = GaugeLayout.Face(Index with { Title = true });
        Assert.Equal(FamilyType.Caption.LineHeight, one.Height - bare.Height, 9);
        Assert.Equal(2 * FamilyType.Caption.LineHeight, two.Height - bare.Height, 9);
        Assert.Equal(ChartRules.GaugeHeight(bare.Width), bare.Height, 9);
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

    public static TheoryData<GaugeSpec> Specs() => new() { Percent, Index, Index with { Title = true } };
}
