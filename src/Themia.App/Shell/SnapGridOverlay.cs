using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.App.Shell;

/// <summary>
/// [S-06a]/[S-06c] The edit-mode snap grid: two <see cref="Path"/>s, the fine lines and every
/// <see cref="GridGeometry.MajorEvery"/>th line from the centre line heavier, each one geometry group rather than a few
/// thousand elements. Redrawn only when the surface lays out, never per frame.
/// </summary>
internal sealed partial class SnapGridOverlay : Grid
{
    /// <summary>
    /// [S-06b] Very faint: the mesh is fine (~10px cells), and at a heavier alpha this many lines
    /// reads as a grey wash over the desktop rather than as a grid. At rest it only says that there is one (owner, 2026-12-25:
    /// "the grid in edit mode when not dragging should be less visible / more transparent"); a move draws the local grid.
    /// </summary>
    private const double MinorOpacity = 0.09;

    /// <summary>[S-06c] One in five lines, so it can carry a stronger alpha without the wash.</summary>
    private const double MajorOpacity = 0.15;

    /// <summary>[S-23424] Two lines alone, to line widgets up by: they must be found at a glance.</summary>
    private const double CentreOpacity = 0.55;

    private readonly Path _minor = Lines(MinorOpacity);
    private readonly Path _major = Lines(MajorOpacity);
    private readonly Path _centre = Lines(CentreOpacity);

    public SnapGridOverlay()
    {
        IsHitTestVisible = false;
        Children.Add(_minor);
        Children.Add(_major);
        Children.Add(_centre);
    }

    /// <summary>[S-23580] How strongly the grid's own lines and the two centre lines are drawn, each 0 to 1 of its strength.</summary>
    public void SetStrength(double grid, double centre)
    {
        _minor.Opacity = MinorOpacity * grid;
        _major.Opacity = MajorOpacity * grid;
        _centre.Opacity = CentreOpacity * centre;
    }

    /// <summary>
    /// Draw the grid of <paramref name="metrics"/> (DIPs) at <paramref name="scale"/> physical pixels
    /// per DIP. Lines sit where the snap rounds to (every <see cref="GridGeometry.CellDip"/> from the layout's corner) on
    /// the device pixel a card's edge there is painted on ([S-19622], <see cref="GridGeometry.LinePixel"/>), so a card's
    /// edge and its line are one pixel at any DPI. [S-23423] <paramref name="centred"/>: the screen whose visible desktop the
    /// two centre lines go through the middle of (the desktop's grid, the same layout); null draws none (a picture's grid).
    /// [S-23750] Either way the major lines are counted out from the centre line, so a centre line is one of them.
    /// </summary>
    public void Draw(ScreenMetrics metrics, double scale, ScreenMetrics? centred = null)
    {
        // The arrangement's grid drawn over the display: its lines on the display's own DIPs.
        var (cols, rows) = GridGeometry.GridDims(metrics);
        var (width, height) = (metrics.Width, metrics.Height);
        var (column, row) = (GridGeometry.CentreLine(true, centred ?? metrics), GridGeometry.CentreLine(false, centred ?? metrics));
        Draw(
            [.. Enumerable.Range(1, Math.Max(0, cols - 1)).Select(c => (GridGeometry.LinePixel(c, true, metrics, scale), GridGeometry.IsMajorLine(c, column)))],
            [.. Enumerable.Range(1, Math.Max(0, rows - 1)).Select(r => (GridGeometry.LinePixel(r, false, metrics, scale), GridGeometry.IsMajorLine(r, row)))],
            width,
            height,
            scale);
        DrawCentre(metrics, scale, centred is { IsUsable: true } ? (column, row) : null);
    }

    /// <summary>[S-23423] [S-23424] The two centre lines, over the major lines they stand on; none with null.</summary>
    private void DrawCentre(ScreenMetrics metrics, double scale, (int Column, int Row)? lines)
    {
        if (lines is not { } centre)
        {
            _centre.Data = null;
            return;
        }

        var width = GridGeometry.CentreWidthPx(scale);
        var x = GridGeometry.CrispLine(GridGeometry.LinePixel(centre.Column, true, metrics, scale), scale, width);
        var y = GridGeometry.CrispLine(GridGeometry.LinePixel(centre.Row, false, metrics, scale), scale, width);

        // One shape, so where they cross is no darker spot.
        var half = width / (scale > 0 && double.IsFinite(scale) ? scale : 1) / 2;
        _centre.StrokeThickness = 0;
        _centre.Fill = _centre.Stroke;
        _centre.Data = new GeometryGroup
        {
            FillRule = FillRule.Nonzero,
            Children =
            {
                new RectangleGeometry { Rect = new Rect(x - half, 0, 2 * half, metrics.Height) },
                new RectangleGeometry { Rect = new Rect(0, y - half, metrics.Width, 2 * half) },
            },
        };
    }

    /// <summary>
    /// [S-13712] The same grid over an area <paramref name="width"/> by <paramref name="height"/> DIPs at the desktop's pitch
    /// (<paramref name="pitch"/>, a grid cell on the display the area stands for), counted from the area's corner
    /// (<see cref="UnplacedItems.GridLines"/>): a drawing of a display at another size.
    /// </summary>
    public void Draw(double width, double height, (double X, double Y) pitch, double scale)
        => Draw(UnplacedItems.GridLines(width, pitch.X), UnplacedItems.GridLines(height, pitch.Y), width, height, scale);

    /// <summary>
    /// The one drawing of both: a line across the area at each of <paramref name="columns"/> (x) and <paramref name="rows"/> (y),
    /// the major ones heavier, each on whole physical pixels at <paramref name="scale"/> so it stays crisp at any DPI.
    /// </summary>
    private void Draw(IReadOnlyList<(double At, bool Major)> columns, IReadOnlyList<(double At, bool Major)> rows, double width, double height, double scale)
    {
        var (minorPx, majorPx) = GridGeometry.LineWidthsPx(scale);
        var s = scale > 0 && double.IsFinite(scale) ? scale : 1;

        var minor = new GeometryGroup();
        var major = new GeometryGroup();

        foreach (var (at, isMajor) in columns)
        {
            var x = GridGeometry.CrispLine(at, s, isMajor ? majorPx : minorPx);
            (isMajor ? major : minor).Children.Add(new LineGeometry { StartPoint = new Point(x, 0), EndPoint = new Point(x, height) });
        }

        foreach (var (at, isMajor) in rows)
        {
            var y = GridGeometry.CrispLine(at, s, isMajor ? majorPx : minorPx);
            (isMajor ? major : minor).Children.Add(new LineGeometry { StartPoint = new Point(0, y), EndPoint = new Point(width, y) });
        }

        _minor.StrokeThickness = minorPx / s;
        _major.StrokeThickness = majorPx / s;
        _minor.Data = minor;
        _major.Data = major;
    }

    /// <summary>
    /// Tertiary text, not a control stroke: the stroke brushes are low-alpha overlays meant for an
    /// opaque window, and over a transparent surface they disappear entirely.
    /// </summary>
    private static Path Lines(double opacity) => new()
    {
        Stroke = DesignApplier.Brush("TextFillColorTertiaryBrush", Colors.Gray),
        Opacity = opacity,
        IsHitTestVisible = false,
    };
}
