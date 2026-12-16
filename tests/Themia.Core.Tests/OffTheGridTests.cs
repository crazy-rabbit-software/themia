using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19620] Nothing stands off the grid (owner, 2026-12-16: "i noticed that sometimes the grid or the widgets slightly
/// move a few pixels and are not aligned with the grid anymore. i dont know why, but it should not happen."). Every rule
/// that writes a stored box runs here on the owner's setup: two 3840 x 2160 displays at 150 % (2560 x 1440 DIPs, a grid of
/// 256 x 144 cells of exactly 10 DIPs), his dock 59 pixels wide (39.33 DIPs) on the right of one and the left of the
/// other, Windows' taskbar 72 pixels (48 DIPs) at the foot. His visible desktop is 2520.67 x 1392 DIPs: neither edge is
/// a grid line (2520 and 1390 are). Every stored box must be whole cells of its view's grid after each operation, and
/// every painter must give a grid line and a card's edge on it the same device pixel.
/// </summary>
public sealed class OffTheGridTests
{
    private const double Scale = 1.5;

    private static readonly DeviceRect Monitor = new(0, 0, 3840, 2160);

    private static ScreenMetrics Screen(DeviceRect work) => GridGeometry.DisplayScreen(Monitor, work, Scale);

    /// <summary>His display with the dock on the right and the taskbar at the foot.</summary>
    private static readonly ScreenMetrics DockRight = Screen(new DeviceRect(0, 0, 3781, 2088));

    /// <summary>His other display: the dock on the left (the layout begins 39.33 DIPs in), the taskbar at the foot.</summary>
    private static readonly ScreenMetrics DockLeft = Screen(new DeviceRect(59, 0, 3781, 2088));

    private static ScreenMetrics Named(string name) => name switch
    {
        nameof(DockRight) => DockRight,
        nameof(DockLeft) => DockLeft,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    // ---- painters: a grid line and a card's edge on it, the same device pixel -------------------------------------

    /// <summary>
    /// Screens the painters are checked on: his two displays, a 1920 x 1080 display at 125 % (1536 x 864 DIPs, a pitch of
    /// 9.974 DIPs, no whole number of pixels) with his dock, and a layout made on 2560 x 1440 shown a pixel row short
    /// (the zoom a hair off 1, [S-840], [S-19304]).
    /// </summary>
    public static TheoryData<string> Painted => ["DockRight", "DockLeft", "125 % dock left", "a row short"];

    private static (ScreenMetrics Screen, double Scale) PaintedOn(string name) => name switch
    {
        "125 % dock left" => (GridGeometry.DisplayScreen(new DeviceRect(0, 0, 1920, 1080), new DeviceRect(59, 0, 1861, 1032), 1.25), 1.25),
        "a row short" => (GridGeometry.ViewScreen(GridGeometry.DisplayScreen(new DeviceRect(0, 0, 3840, 2159), new DeviceRect(59, 0, 3781, 2087), Scale), new SizeDip(2560, 1440)), Scale),
        _ => (Named(name), Scale),
    };

    [Theory]
    [MemberData(nameof(Painted))]
    public void S19620_every_grid_line_the_overlays_draw_covers_the_pixel_edge_a_card_on_it_is_painted_at(string name)
    {
        var (screen, scale) = PaintedOn(name);
        var (cols, rows) = GridGeometry.GridDims(screen);
        var (minorPx, majorPx) = GridGeometry.LineWidthsPx(scale);

        // The layers stand at the layout's corner ([S-19103]): a whole device pixel, as every card's corner.
        Assert.Equal(Math.Round(screen.Origin.X * scale), screen.Origin.X * scale, 6);

        void Check(int i, int lines, double shown, bool across)
        {
            var cell = across ? new FracRect(i / (double)lines, 0, 1.0 / lines, 1.0 / rows) : new FracRect(0, i / (double)lines, 1.0 / cols, 1.0 / lines);
            var painted = GridGeometry.PaintedCell(cell, screen, scale);
            var edgePx = ((across ? painted.X - screen.Origin.X : painted.Y - screen.Origin.Y) * scale);
            Assert.Equal(Math.Round(edgePx), edgePx, 6);

            var width = GridGeometry.IsMajorLine(i) ? majorPx : minorPx;
            var centrePx = GridGeometry.CrispLine(GridFit.LineDip(i, lines, shown), scale, width) * scale;
            Assert.True(
                edgePx >= centrePx - (width / 2.0) - 1e-6 && edgePx <= centrePx + (width / 2.0) + 1e-6,
                $"{(across ? "column" : "row")} line {i}: card edge at pixel {edgePx:0.###}, line {width} px about {centrePx:0.###}");
        }

        for (var c = 0; c < cols; c++)
        {
            Check(c, cols, screen.Shown.Width, across: true);
        }

        for (var r = 0; r < rows; r++)
        {
            Check(r, rows, screen.Shown.Height, across: false);
        }
    }

    [Theory]
    [MemberData(nameof(Painted))]
    public void S19620_the_local_grids_lit_box_stands_on_the_pixels_of_the_card_it_lights(string name)
    {
        // [S-11874] The lit box at the display's scale. Regression: LocalGrid.Lit rounded to whole DIPs only, a card's edge
        // is then put on its device pixel (PaintedCell): at 125 % column 1 was lit at 12.5 px, the card at 13.
        var (screen, scale) = PaintedOn(name);
        var local = screen.Local();
        var (cols, rows) = GridGeometry.GridDims(screen);
        for (var c = 0; c < cols; c++)
        {
            var target = new FracRect(c / (double)cols, 0, 3.0 / cols, 3.0 / rows);
            var lit = LocalGrid.Lit(target, local, scale);
            var painted = GridGeometry.PaintedCell(target, local, scale);
            Assert.True(Math.Abs(lit.X - painted.X) < 1e-6, $"column {c}: lit box at {lit.X:0.###} DIPs ({lit.X * scale:0.###} px), the card at {painted.X:0.###} ({painted.X * scale:0.###} px)");
        }
    }
}
