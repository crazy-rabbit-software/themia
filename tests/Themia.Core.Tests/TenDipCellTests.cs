using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19621] A cell is exactly 10 DIP on every screen, counted from the layout's corner; a display whose DIPs are no
/// multiple of it keeps a strip narrower than a cell at its right and its foot. [S-19622] One function turns a grid line
/// into a device pixel, and every painter stands on it. The displays: 1920 × 1080 and 2560 × 1440 at 100, 125, 150 and
/// 175 % (1536 × 864, 1097.14 × 617.14, 1462.86 × 822.86 DIPs and the rest), 1366 × 768 and the owner's 3840 × 2160 at 150 %.
/// </summary>
public sealed class TenDipCellTests
{
    public static TheoryData<double, double, double> Displays()
    {
        var data = new TheoryData<double, double, double>();
        foreach (var (w, h) in new[] { (1920.0, 1080.0), (2560.0, 1440.0), (1366.0, 768.0), (3840.0, 2160.0) })
        {
            foreach (var scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                data.Add(w, h, scale);
            }
        }

        return data;
    }

    private static ScreenMetrics Display(double w, double h, double scale, DeviceRect? work = null)
        => GridGeometry.DisplayScreen(new DeviceRect(0, 0, w, h), work ?? new DeviceRect(0, 0, w, h), scale);

    [Theory]
    [MemberData(nameof(Displays))]
    public void S19621_a_layouts_extent_is_whole_cells_of_ten_dips_and_its_pitch_is_ten(double w, double h, double scale)
    {
        var screen = Display(w, h, scale);
        var (cols, rows) = GridGeometry.GridDims(screen);

        // The display's own size is kept; the layout is the whole cells it holds.
        Assert.Equal(new SizeDip(w / scale, h / scale), screen.Display);
        Assert.Equal(Math.Floor((w / scale / 10) + 1e-9) * 10, screen.Width);
        Assert.Equal(Math.Floor((h / scale / 10) + 1e-9) * 10, screen.Height);
        Assert.Equal((screen.Width / 10, screen.Height / 10), (cols, rows));

        // Every line exactly a multiple of 10 DIPs from the corner: no division of a screen's size.
        Assert.Equal(10, GridGeometry.CellDip);
        for (var c = 0; c <= cols; c++)
        {
            Assert.Equal(10.0 * c, GridGeometry.GridDims(screen).X(c) * screen.Width, 9);
        }

        for (var r = 0; r <= rows; r++)
        {
            Assert.Equal(10.0 * r, GridGeometry.GridDims(screen).Y(r) * screen.Height, 9);
        }
    }

    [Fact]
    public void S19621_1920_by_1080_at_125_percent_is_153_by_86_cells_with_a_strip_of_6_and_4_dips()
    {
        var screen = Display(1920, 1080, 1.25);

        Assert.Equal((1530.0, 860.0), (screen.Width, screen.Height));
        Assert.Equal(new GridSpace(153, 86), GridGeometry.GridDims(screen));
        Assert.Equal((6.0, 4.0), (screen.Display.Width - screen.Width, screen.Display.Height - screen.Height));
    }

    [Fact]
    public void S19621_any_screen_is_whole_cells_however_it_is_made()
    {
        Assert.Equal((1530.0, 860.0), (new ScreenMetrics(1536, 864).Width, new ScreenMetrics(1536, 864).Height));
        Assert.Equal(new SizeDip(1536, 864), new ScreenMetrics(1536, 864).Display);
        Assert.Equal(1360.0, (new ScreenMetrics(1920, 1080) with { Width = 1366 }).Width);

        // Float noise on a line is on it; a size of less than a cell is one cell; no size stays no size.
        Assert.Equal(1440.0, new ScreenMetrics(2560, 1439.9999999999).Height);
        Assert.Equal(10.0, new ScreenMetrics(4, 4).Width);
        Assert.False(new ScreenMetrics(0, 0).IsUsable);
        Assert.False(new ScreenMetrics(double.NaN, 1080).IsUsable);
    }

    [Fact]
    public void S19621_nothing_is_placed_in_the_strip_but_a_widget_hung_over_the_edge_may_reach_into_it()
    {
        var screen = Display(1920, 1080, 1.25);

        // The visible desktop is wider than the layout: the allowed area is the whole layout, the strip past it.
        Assert.Equal(FracRect.Full, screen.Allowed);
        Assert.Equal(FracRect.Full, screen.GridArea);

        // A box brought into the strip (its edges 3 DIPs past the layout's) lands flush with the layout's edge, no line past it.
        var brought = GridGeometry.Settle(new FracRect((1533 - 200) / 1530.0, (863 - 100) / 860.0, 200 / 1530.0, 100 / 860.0), screen);
        Assert.Equal((1530.0, 860.0), (brought.Right * screen.Width, brought.Bottom * screen.Height));

        // A drag past the edge hangs over it, the visible minimum kept, into the strip and past it.
        var hung = GridGeometry.Settle(new FracRect(0.99, 0.4, 0.2, 0.1), screen);
        Assert.True(hung.Right > 1, $"{hung} did not hang over the edge");
        Assert.Equal(GridGeometry.VisibleMinimum(screen).X, 1 - hung.X, 9);
    }

    [Theory]
    [MemberData(nameof(Displays))]
    public void S19621_S20601_the_shared_least_is_exactly_two_cells_on_every_display(double w, double h, double scale)
    {
        var screen = Display(w, h, scale);
        var grid = GridGeometry.GridDims(screen);

        Assert.Equal((grid.X(2), grid.Y(2)), GridGeometry.MinFraction(screen));
        Assert.Equal(20, GridGeometry.MinFraction(screen).MinW * screen.Width, 9);

        var floored = GridGeometry.Snap(new FracRect(0.3, 0.3, 0.0001, 0.0001), screen);
        Assert.Equal((grid.X(2), grid.Y(2)), (floored.W, floored.H));
    }

    [Fact]
    public void S24500_an_edge_dragged_by_a_taskbar_off_the_lines_lands_on_the_nearest_one()
    {
        // The owner's 2560 x 1440 panel at 150 % (1700 x 960 DIPs in cells) with the taskbar on the right: its edge at
        // 1658.67 DIPs, the last line before it at 1650, the next one at 1660.
        var screen = Display(2560, 1440, 1.5, new DeviceRect(0, 0, 2488, 1440));
        Assert.Equal(1650, screen.GridArea.Right * screen.Width, 9);

        foreach (var (past, line) in new[] { (-5.0, 1650.0), (0.0, 1660.0), (5.0, 1660.0), (8.0, 1670.0) })
        {
            var right = (1658.67 + past) / screen.Width;
            var moved = GridGeometry.Settle(new FracRect(right - 0.1, 0.4, 0.1, 0.1), screen);
            Assert.Equal(line, moved.Right * screen.Width, 6);

            var resized = GridGeometry.Settle(new FracRect(0.5, 0.4, right - 0.5, 0.1), screen, ResizeHandle.Right);
            Assert.Equal(line, resized.Right * screen.Width, 6);
        }
    }

    private static void Same(DipRect a, DipRect b)
    {
        Assert.Equal(a.X, b.X, 9);
        Assert.Equal(a.Y, b.Y, 9);
        Assert.Equal(a.Width, b.Width, 9);
        Assert.Equal(a.Height, b.Height, 9);
    }

    public static TheoryData<double, double, double> Scales() => new()
    {
        { 1920, 1080, 1.0 },
        { 1920, 1080, 1.25 },
        { 1920, 1080, 1.5 },
        { 1920, 1080, 1.75 },
        { 2560, 1440, 1.25 },
        { 2560, 1440, 1.75 },
    };

    [Theory]
    [MemberData(nameof(Scales))]
    public void S19622_every_painter_puts_a_line_and_a_card_on_it_on_one_device_pixel(double w, double h, double scale)
    {
        // A dock at the left, so the layout begins inside the display ([S-19100]).
        var screen = Display(w, h, scale, new DeviceRect(59, 0, w - 59, h - 48));
        var grid = GridGeometry.GridDims(screen);
        var (minorPx, majorPx) = GridGeometry.LineWidthsPx(scale);
        FracRect Cells(int c, int r, int cw, int rh) => new(grid.X(c), grid.Y(r), grid.X(cw), grid.Y(rh));

        foreach (var cell in new[] { Cells(0, 0, 1, 1), Cells(7, 3, 13, 9), Cells(41, 17, 5, 22), Cells(grid.Cols - 3, grid.Rows - 2, 3, 2) })
        {
            var (c0, r0) = (grid.Col(cell.X), grid.Row(cell.Y));
            var (c1, r1) = (grid.Col(cell.Right), grid.Row(cell.Bottom));

            // A card's box: each edge the line's pixel, moved to the layout's corner.
            var card = GridGeometry.PaintedCell(cell, screen, scale);
            Assert.Equal(screen.Origin.X + GridGeometry.LinePixel(c0, true, screen, scale), card.X, 9);
            Assert.Equal(screen.Origin.Y + GridGeometry.LinePixel(r0, false, screen, scale), card.Y, 9);
            Assert.Equal(screen.Origin.X + GridGeometry.LinePixel(c1, true, screen, scale), card.X + card.Width, 9);
            Assert.Equal(screen.Origin.Y + GridGeometry.LinePixel(r1, false, screen, scale), card.Y + card.Height, 9);
            foreach (var edge in new[] { card.X, card.Y, card.X + card.Width, card.Y + card.Height })
            {
                Assert.Equal(Math.Round(edge * scale), edge * scale, 6);
            }

            // The local grid's lit box (drawn on a layer at the layout's corner) is the card's box there.
            var lit = LocalGrid.Lit(cell, screen, scale);
            Same(card with { X = card.X - screen.Origin.X, Y = card.Y - screen.Origin.Y }, lit);

            // The gallery's layer: the display's own layout from its corner, the same pixels.
            var gallery = GridGeometry.PaintedCell(cell, screen.Local(), scale);
            Same(lit, gallery);

            // The snap grid and the local grid draw a line covering the pixel the card's edge starts at.
            foreach (var (line, across, edge) in new[] { (c0, true, lit.X), (r0, false, lit.Y), (c1, true, lit.X + lit.Width), (r1, false, lit.Y + lit.Height) })
            {
                var width = GridGeometry.IsMajorLine(line) ? majorPx : minorPx;
                var centre = GridGeometry.CrispLine(GridGeometry.LinePixel(line, across, screen, scale), scale, width) * scale;
                var px = edge * scale;
                Assert.True(px >= centre - (width / 2.0) - 1e-6 && px <= centre + (width / 2.0) + 1e-6, $"line {line}: edge at pixel {px}, line about {centre}");
            }
        }

        // The selection's frame round several cards: their outer edges, the lines' pixels.
        var cards = new[] { Cells(11, 7, 9, 5), Cells(20, 7, 6, 5), Cells(11, 12, 15, 3) }.Select(c => GridGeometry.PaintedCell(c, screen, scale)).ToList();
        var frame = CardJoins.Frame(cards)!.Value;
        Assert.Equal(screen.Origin.X + GridGeometry.LinePixel(11, true, screen, scale), frame.X, 9);
        Assert.Equal(screen.Origin.X + GridGeometry.LinePixel(26, true, screen, scale), frame.X + frame.Width, 9);
        Assert.Equal(screen.Origin.Y + GridGeometry.LinePixel(7, false, screen, scale), frame.Y, 9);
        Assert.Equal(screen.Origin.Y + GridGeometry.LinePixel(15, false, screen, scale), frame.Y + frame.Height, 9);
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void S19622_a_line_is_ten_dips_on_its_device_pixel(double w, double h, double scale)
    {
        var screen = Display(w, h, scale);
        var (cols, _) = GridGeometry.GridDims(screen);
        for (var c = 0; c <= cols; c++)
        {
            Assert.Equal(Math.Floor((10 * c * scale) + 0.5) / scale, GridGeometry.LinePixel(c, true, screen, scale), 9);
        }
    }

    /// <summary>[S-23423] The displays above with no taskbar, one at the foot and one at the left (48 DIPs), on odd and even counts of cells.</summary>
    [Theory]
    [MemberData(nameof(Displays))]
    public void S23423_the_centre_line_is_the_grid_line_nearest_the_middle_of_the_visible_desktop(double w, double h, double scale)
    {
        foreach (var work in Works(w, h, scale))
        {
            var screen = Display(w, h, scale, work);
            var grid = GridGeometry.GridDims(screen);
            var area = screen.GridArea;
            foreach (var across in new[] { true, false })
            {
                var cells = (int)Math.Round((across ? area.W : area.H) * grid.Lines(across));
                var first = (int)Math.Round((across ? area.X : area.Y) * grid.Lines(across));
                var centre = GridGeometry.CentreLine(across, screen);
                var line = (across ? screen.Origin.X : screen.Origin.Y) + GridGeometry.LinePixel(centre, across, screen, scale);

                // Equal cells on both sides, or one more before it where their number is odd; never more than half a cell off.
                Assert.Equal(cells % 2, (centre - first) - (first + cells - centre));
                var visible = across ? work.X + (work.Width / 2) : work.Y + (work.Height / 2);
                Assert.InRange((visible / scale) - line, -(GridGeometry.CellDip / 2) - (1 / scale), (GridGeometry.CellDip / 2) + (1 / scale));

                // Every widget of an even number of cells can have its middle on it.
                for (var size = 2; size <= cells - 1; size += 2)
                {
                    var at = centre - (size / 2);
                    var box = across ? new CellBox(at, 0, size, 2) : new CellBox(0, at, 2, size);
                    var card = GridGeometry.PaintedCell(grid.Frac(box), screen, scale);
                    var middle = across ? card.X + (card.Width / 2) : card.Y + (card.Height / 2);
                    Assert.InRange((middle - line) * scale, -1, 1);
                }
            }
        }
    }

    /// <summary>[S-23750] Counted from the display's corner, the major lines ran a cell or two beside the centre line.</summary>
    [Theory]
    [MemberData(nameof(Displays))]
    public void S23750_a_centre_line_is_a_major_line_and_the_major_lines_stand_the_same_on_both_sides_of_it(double w, double h, double scale)
    {
        foreach (var work in Works(w, h, scale))
        {
            var screen = Display(w, h, scale, work);
            foreach (var across in new[] { true, false })
            {
                var centre = GridGeometry.CentreLine(across, screen);
                Assert.True(GridGeometry.IsMajorLine(centre, centre));
                for (var step = 1; step <= centre; step++)
                {
                    Assert.Equal(step % GridGeometry.MajorEvery == 0, GridGeometry.IsMajorLine(centre - step, centre));
                    Assert.Equal(GridGeometry.IsMajorLine(centre - step, centre), GridGeometry.IsMajorLine(centre + step, centre));
                }
            }
        }
    }

    /// <summary>A display with no taskbar, with one at the foot and with one at the left (48 DIPs).</summary>
    private static DeviceRect[] Works(double w, double h, double scale)
        => [new(0, 0, w, h), new(0, 0, w, h - (48 * scale)), new(48 * scale, 0, w - (48 * scale), h)];

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(3.0)]
    public void S23424_a_centre_line_is_wider_than_the_grids_own(double scale)
        => Assert.True(GridGeometry.CentreWidthPx(scale) > GridGeometry.LineWidthsPx(scale).Major);
}
