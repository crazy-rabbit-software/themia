using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>
/// [S-11544] [S-12832] The month tiles the card (owner, 2026-11-19: "the calendar does not match the fucking design rules
/// i told you"; "and the items dont reach from edge to edge"): columns edge to edge in whole cells, weeks of whole cells
/// from under the weekday line, the left-over cells at the foot, and a cell filled by its content.
/// </summary>
public sealed class MonthLayoutTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    [Theory]
    [InlineData(340, 340)]
    [InlineData(520, 400)]
    [InlineData(420, 600)]
    [InlineData(900, 300)]
    [InlineData(333, 247)]
    public void S11544_S14500_the_days_tile_the_card_edge_to_edge_and_top_to_foot(double width, double height)
    {
        var top = 36.0;
        var month = MonthLayouts.Plan(width, height, top, Grid, anchorRow: 2, mostItems: 2);

        // Across: from the left edge to the right, the width shared evenly, alike to a pixel.
        Assert.Equal(width, month.Columns.Sum(), 6);
        Assert.True(month.Columns.Max() - month.Columns.Min() <= 1 + 1e-6);

        // Down: the weekday line ends on a grid line, the weeks alike and at least their optimal, sharing the rest to the
        // card's foot: nothing left over.
        Assert.Equal(0, (top + month.HeaderHeight) % Grid.Pitch, 6);
        Assert.True(month.RowHeight >= Grid.Whole(MonthLayouts.LeastDotRow) - 1e-6);
        Assert.Equal(height, top + month.HeaderHeight + (month.Rows * month.RowHeight), 6);
    }

    [Fact]
    public void S11544_a_short_card_shows_the_weeks_it_holds_the_anchors_among_them()
    {
        var month = MonthLayouts.Plan(300, 120, 36, Grid, anchorRow: 4, mostItems: 0);

        Assert.InRange(month.Rows, 1, 5);
        Assert.InRange(4, month.FirstRow, month.FirstRow + month.Rows - 1);
        Assert.True(month.RowHeight >= MonthLayouts.LeastRow);
    }

    [Fact]
    public void S17681_each_style_keeps_its_face_at_every_size()
    {
        // [S-17681] (WR-18: "a widget should not change its layout with its size") Events lists lines in every cell from its
        // least to a wall-sized card; Dots keeps its dots however wide its columns are.
        foreach (var (width, height) in new[] { (392.0, 300.0), (910.0, 540.0), (1820.0, 1080.0), (7 * 56.0, 60 + (6 * 40.0)) })
        {
            var events = MonthLayouts.Plan(width, height, 36, Grid, anchorRow: 0, mostItems: 3, events: true);
            Assert.Equal(MonthFace.Chips, events.Face);
            Assert.True(events.ChipLanes >= 1);

            var dots = MonthLayouts.Plan(width, height, 36, Grid, anchorRow: 0, mostItems: 3);
            Assert.Equal((MonthFace.Dots, 0), (dots.Face, dots.ChipLanes));
        }

        // Nothing on: the number alone, at the size it has with dots (the dots' room kept).
        var bare = MonthLayouts.Plan(420, 600, 36, Grid, anchorRow: 0, mostItems: 0);
        Assert.Equal(MonthFace.Number, bare.Face);
        Assert.Equal(MonthLayouts.Plan(420, 600, 36, Grid, anchorRow: 0, mostItems: 3).NumberLine, bare.NumberLine);
        Assert.True(bare.NumberLine <= MonthLayouts.NumberFits(bare.LeastColumn) + 1e-6);
    }

    /// <summary>
    /// [S-17680] (WR-20, owner 2026-12-08: "calendar dots intersect the text, this should not be") A day's number and its dots
    /// are two boxes apart, the gap between them, inside the cell's padding, at the month's least, natural and max and every
    /// size between.
    /// </summary>
    [Fact]
    public void S17680_a_days_dots_never_touch_its_number()
    {
        var sizing = CalendarSizing.Sizing(new CalendarWidgetConfig());
        var sizes = new List<(double W, double H)> { (sizing.Min.Width, sizing.Min.Height), (sizing.Natural.Width, sizing.Natural.Height), (sizing.Max.Width, sizing.Max.Height), (600, 480), (1200, 900) };
        for (var n = 0; n <= 40; n++)
        {
            sizes.Add((sizing.Min.Width + (n * 10), sizing.Min.Height + (n * 7)));
        }

        var top = HeadLayout.Height(Grid);
        foreach (var (width, height) in sizes)
        {
            var month = MonthLayouts.Plan(width, height, top, Grid, anchorRow: 2, mostItems: 3);
            var cell = MonthLayouts.DotCellOf(month.RowHeight, month.NumberLine);
            Assert.True(cell.Apart, $"{width} x {height}: number {cell.NumberTop}..{cell.NumberBottom}, dots from {cell.DotTop}");
            Assert.True(cell.NumberTop >= FamilySpace.S1 - 1e-6);
            Assert.True(cell.DotTop + cell.DotHeight <= month.RowHeight - FamilySpace.S1 + 1e-6, $"{width} x {height}: dots past the cell's padding");
        }
    }

    [Fact]
    public void S15782_the_number_grows_with_its_cell_until_its_two_figures_fill_the_column()
    {
        // 520 × 600 with dots and nothing on: columns of 74, weeks of about 95; the number's line was half the column (37).
        var bare = MonthLayouts.Plan(520, 600, 12, Grid, anchorRow: 0, mostItems: 0);
        Assert.Equal(MonthFace.Number, bare.Face);
        Assert.True(bare.NumberLine > bare.LeastColumn / 2);
        Assert.Equal(MonthLayouts.MostNumberLine, bare.NumberLine);

        // Two figures at that line fit across the column inside the cell's 4 each side.
        var size = MonthLayouts.NumberFits(80) * FamilyType.Caption.FontSize / FamilyType.Caption.LineHeight;
        Assert.Equal(80 - (2 * FamilySpace.S1), 2 * MonthLayouts.FigureAdvance * size, 6);
    }

    [Fact]
    public void S14101_S14500_at_every_cell_the_weeks_fill_the_card_from_under_the_weekday_line_to_its_foot()
    {
        foreach (var events in new[] { false, true })
        {
            var sizing = CalendarSizing.Sizing(new CalendarWidgetConfig { Style = events ? MonthStyle.Events : MonthStyle.Month });
            for (var n = 0; n <= 25; n++)
            {
                var (width, height) = (Math.Ceiling(sizing.Min.Width / 10) * 10 + (n * 10), Math.Ceiling(sizing.Min.Height / 10) * 10 + (n * 10));
                var top = HeadLayout.Height(Grid);
                var month = MonthLayouts.Plan(width, height, top, Grid, anchorRow: 2, mostItems: 2, events);

                Assert.Equal(CalendarSizing.MonthWeeks, month.Rows);
                Assert.Equal(height, top + month.HeaderHeight + (month.Rows * month.RowHeight), 6);
                Assert.True(month.Columns.Max() - month.Columns.Min() <= 1 + 1e-6);
                Assert.Equal(width, month.Columns.Sum(), 6);
            }
        }
    }

    [Fact]
    public void S15794_a_larger_card_never_draws_smaller_numbers()
    {
        // A dots month 300 wide from its least up (its dots stand in the cell's foot padding), and a month with titles with
        // chips from 700 × 510 up (the number takes what its least chip line leaves): the day's number never shrinks as the
        // card grows within a face.
        foreach (var (chips, widths, heights) in new[]
        {
            (false, new[] { 300.0 }, Enumerable.Range(0, 30).Select(i => 210.0 + (i * 10)).ToArray()),
            (true, Enumerable.Range(0, 11).Select(i => 700.0 + (i * 20)).ToArray(), new[] { 510.0 * 392 / 700 }),
        })
        {
            var last = 0.0;
            foreach (var width in widths)
            {
                foreach (var height in heights)
                {
                    var scale = chips ? width / 392 : 1;
                    var month = MonthLayouts.Plan(width, height * scale, 12, Grid, anchorRow: 2, mostItems: 3, chips);
                    Assert.True(month.NumberLine >= last - 1e-6, $"{width} x {height * scale}: {month.NumberLine} after {last}");
                    last = month.NumberLine;
                }
            }
        }
    }

    [Fact]
    public void S15798_the_months_least_holds_a_readable_number_in_every_cell()
    {
        var sizing = CalendarSizing.Sizing(new CalendarWidgetConfig());
        Assert.Equal((160.0, 230.0), (sizing.Min.Width, sizing.Min.Height));

        // At its least every week's number is a Caption line, its two figures across the column, under the head.
        var least = MonthLayouts.Plan(sizing.Min.Width, sizing.Min.Height, HeadLayout.Height(Grid), Grid, anchorRow: 2, mostItems: 2);
        Assert.Equal(FamilyType.Caption.LineHeight, least.NumberLine);
        Assert.True(MonthLayouts.NumberFits(least.LeastColumn) >= FamilyType.Caption.LineHeight);
    }

    /// <summary>[S-16449] A day's dots stand whole in its cell's padding: as many a line as fit, the "more" one among them.</summary>
    [Theory]
    [InlineData(160.0 / 7, 2)]
    [InlineData(32, 3)]
    [InlineData(100, 4)]
    [InlineData(10, 1)]
    public void S16449_a_days_dots_stand_whole_in_its_cell(double column, int slots)
    {
        Assert.Equal(slots, MonthLayouts.DotSlots(column));
        Assert.True(slots == 1 || (slots * CalendarFit.Dot) + ((slots - 1) * FamilySpace.S1) <= column - (2 * FamilySpace.S1) + LayoutMath.Tolerance);
    }
}
