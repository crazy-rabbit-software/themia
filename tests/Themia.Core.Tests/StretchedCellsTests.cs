using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19324]..[S-19329] The SDK's layout rules on a display whose cells are longer one way (owner, 2026-12-13: "try to make
/// it so that the widgets actually fill the space and not just have an empty space on the bottom or anywhere else."): every
/// length is as many cells as where the view was made, counted on the axis it runs along, each cell stretched.
/// </summary>
public sealed class StretchedCellsTests
{
    private static readonly ItemGrid Plain = new(10);
    private static readonly ItemGrid Taller = new(10) { StretchDown = 1.2 };
    private static readonly ItemGrid Wider = new(10) { StretchAcross = 1.34 };

    [Fact]
    public void S19324_a_span_of_cells_is_as_long_as_the_axis_stands()
    {
        Assert.Equal(30, Plain.Span(3), 9);
        Assert.Equal(36, Taller.Down.Span(3), 9);
        Assert.Equal(30, Taller.Across.Span(3), 9);
        Assert.Equal(30, Taller.Span(3), 9);
        Assert.Equal(1.2, Taller.Down.Stretch, 9);
        Assert.Equal(0, Taller.Down.Span(-2));
    }

    [Fact]
    public void S19324_a_block_gap_is_cells_of_its_axis()
    {
        Assert.Equal(20, ItemLayout.GapOf(2, Plain), 9);
        Assert.Equal(24, ItemLayout.GapOf(2, Taller.Down), 9);
        Assert.Equal(20, ItemLayout.GapOf(2, Taller.Across), 9);
    }

    [Fact]
    public void S19324_a_grid_of_items_with_a_gap_lays_the_same_cells_stretched()
    {
        var shape = ItemShape.Device;
        var plain = ItemLayout.Lay(ItemStyle.Grid, 6, 400, 300, 1, shape, ItemCells.Base, Plain);
        var wider = ItemLayout.Lay(ItemStyle.Grid, 6, 400 * 1.34, 300, 1, shape, ItemCells.Base, Wider);
        var taller = ItemLayout.Lay(ItemStyle.Grid, 6, 400, 300 * 1.2, 1, shape, ItemCells.Base, Taller);

        Assert.Equal(plain.Columns, wider.Columns);
        Assert.Equal(plain.Boxes.Count, wider.Boxes.Count);
        Assert.Equal(plain.Boxes.Count, taller.Boxes.Count);
        for (var i = 0; i < plain.Boxes.Count; i++)
        {
            Assert.Equal(plain.Boxes[i].X * 1.34, wider.Boxes[i].X, tolerance: 1.0);
            Assert.Equal(plain.Boxes[i].Y * 1.2, taller.Boxes[i].Y, tolerance: 1.0);
            Assert.Equal(plain.Boxes[i].Height * 1.2, taller.Boxes[i].Height, tolerance: 1.0);
        }
    }

    [Fact]
    public void S19324_an_item_base_is_its_cells_on_each_axis()
    {
        var (w, h) = ItemBases.Size(ItemBase.Row, ItemShape.Device, Plain);
        var (tw, th) = ItemBases.Size(ItemBase.Row, ItemShape.Device, new ItemGrid(10) { StretchAcross = 1.1, StretchDown = 1.2 });

        Assert.Equal(w * 1.1, tw, 9);
        Assert.Equal(h * 1.2, th, 9);
    }

    [Fact]
    public void S19325_a_grid_of_cells_counts_its_width_across_and_its_height_down()
    {
        var plain = ItemSize.Cells(400, 300, 80, 60, Plain);
        var stretched = ItemSize.Cells(400 * 1.34, 300 * 1.2, 80, 60, new ItemGrid(10) { StretchAcross = 1.34, StretchDown = 1.2 });

        Assert.Equal(plain.Columns, stretched.Columns);
        Assert.Equal(plain.Lines, stretched.Lines);
        Assert.Equal(80 * 1.34, stretched.Across.Pitch, 9);
        Assert.Equal(60 * 1.2, stretched.Down.Pitch, 9);
    }

    [Fact]
    public void S19325_a_wrapped_grid_keeps_its_whole_columns_on_wider_cells()
    {
        var plain = ItemSize.Wrapped(250, 200, 80, 60, Plain);
        var wider = ItemSize.Wrapped(250 * 1.34, 200, 80, 60, Wider);

        Assert.Equal(plain.Columns, wider.Columns);
        Assert.Equal(80 * 1.34, wider.Across.Pitch, 9);
    }

    [Fact]
    public void S19327_a_metric_counts_the_cards_cells_down_as_where_it_was_made()
    {
        var plain = MetricRules.Look(90, MetricTrend.Line, ChartDetail.Simple, Plain);
        var taller = MetricRules.Look(90 * 1.2, MetricTrend.Line, ChartDetail.Simple, Taller);

        Assert.Equal(plain.Face, taller.Face);
        Assert.Equal(plain.Reading * 1.2, taller.Reading, 9);
        Assert.Equal(plain.Graph * 1.2, taller.Graph, 9);
    }

    [Fact]
    public void S19328_a_tool_lines_band_and_the_part_under_it_end_on_the_stretched_lines()
    {
        var band = LineRules.Band(Plain);
        var tall = LineRules.Band(Taller);
        Assert.Equal(FamilySpace.Inset + band, (FamilySpace.Inset + tall) / 1.2, 9);

        var top = FamilySpace.Inset + band;
        var under = LineRules.Under(Plain, top, 28);
        var stretchedTop = FamilySpace.Inset + tall;
        var stretchedUnder = LineRules.Under(Taller, stretchedTop, 28);
        Assert.Equal((top + under) * 1.2, stretchedTop + stretchedUnder, 9);
        Assert.Equal(LineRules.EdgeRow(Plain) * 1.2, LineRules.EdgeRow(Taller), 9);
    }

    [Fact]
    public void S19329_a_fences_title_bar_and_boxes_stand_on_stretched_cells()
    {
        var (title, box) = FenceGrid.OnGrid(new SizeDip(74, 86), Plain);
        var (tallTitle, tallBox) = FenceGrid.OnGrid(new SizeDip(74, 86), new ItemGrid(10) { StretchAcross = 1.34, StretchDown = 1.2 });

        Assert.Equal(title * 1.2, tallTitle, 9);
        Assert.Equal(box.Width * 1.34, tallBox.Width, 9);
        Assert.Equal(box.Height * 1.2, tallBox.Height, 9);
    }

    [Fact]
    public void S19329_a_body_a_fraction_of_a_pixel_short_of_its_stretched_boxes_still_holds_them()
    {
        // Three boxes of 107.2 across: the card put on whole device pixels at 150 % (321.33) still shows three.
        var body = new FenceGrid.Layout(0, 0, 321.33, 200, 107.2, 100, 0);
        Assert.Equal(3, body.Columns);
        Assert.Equal(2, body.Rows);
    }

    [Fact]
    public void S19334_an_items_content_stands_in_its_unstretched_length_centred_in_its_stretched_cells()
    {
        // A tile of 100 on cells 1.2 taller is 120: its parts laid in the 100 it had, 10 over and 10 under them.
        var (over, length) = Taller.Down.Kept(TileLayout.Size(Taller).Height);
        Assert.Equal(100, length, 9);
        Assert.Equal(10, over, 9);

        // A row of 60 is 72: laid in 60, 6 over it.
        Assert.Equal((6.0, 60.0), Rounded(Taller.Down.Kept(ItemSize.Optimal(60, Taller.Down))));

        // A single tile scaled to its card (236.67 on cells 1.2 taller): laid in the card it had (197.22), centred.
        var (o, l) = Taller.Down.Kept(236.67);
        Assert.Equal(236.67 / 1.2, l, 9);
        Assert.Equal((236.67 - l) / 2, o, 9);

        // On square cells, and across a grid stretched down, nothing moves: the whole length from its start.
        Assert.Equal((0.0, 100.0), Plain.Down.Kept(100));
        Assert.Equal((0.0, 147.0), Taller.Across.Kept(147));
        Assert.Equal((0.0, 0.0), Taller.Down.Kept(double.NaN));
        Assert.Equal((0.0, 0.0), Taller.Down.Kept(-5));
    }

    [Fact]
    public void S19338_a_metric_without_a_graph_lays_its_face_in_the_height_it_had_centred_in_its_stretched_card()
    {
        // The stretch check of 2026-12-13: an unavailable metric's readout at 480 x 72 on cells 1.2 taller stood on the card's
        // top with 12 under it, and showed a reason line it had no room for where the view was made.
        var plain = MetricRules.Look(60, MetricTrend.Arrow, ChartDetail.Simple, Plain);
        var taller = MetricRules.Look(72, MetricTrend.Arrow, ChartDetail.Simple, Taller);
        Assert.Equal(MetricFace.Readout, taller.Face);
        Assert.Equal(plain.Reading, taller.Reading, 9);
        Assert.Equal(0, plain.Over);
        Assert.Equal(6, taller.Over, 9);

        // One row (a sparkline beside it too): the same.
        var row = MetricRules.Look(36, MetricTrend.Line, ChartDetail.Simple, Taller);
        Assert.True(row.Spark);
        Assert.Equal(30, row.Reading, 9);
        Assert.Equal(3, row.Over, 9);

        // A graph is a length: it takes the room, its reading's share counted in cells (S19327), nothing kept.
        Assert.Equal(0, MetricRules.Look(90 * 1.2, MetricTrend.Line, ChartDetail.Simple, Taller).Over);
    }

    private static (double, double) Rounded((double A, double B) pair) => (Math.Round(pair.A, 9), Math.Round(pair.B, 9));
}
