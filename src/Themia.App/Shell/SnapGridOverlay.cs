using Microsoft.UI.Xaml.Controls;
using Themia.Core.Desktop;
using Themia.Core.Geometry;

namespace Themia.App.Shell;

/// <summary>
/// [S-06a]/[S-06c] The edit-mode snap grid: the fine lines, every <see cref="GridGeometry.MajorEvery"/>th line from the centre
/// line heavier and the two centre lines, each one <see cref="GridLines"/> ([S-24302]). Redrawn only when the surface lays
/// out, never per frame.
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

    private readonly GridLines _minor = new(MinorOpacity);
    private readonly GridLines _major = new(MajorOpacity);
    private readonly GridLines _centre = new(CentreOpacity);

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
        _minor.Strength = _major.Strength = grid;
        _centre.Strength = centre;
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
            _centre.Clear();
            return;
        }

        // One set, so where they cross is no darker spot.
        _centre.Draw(
            [GridGeometry.LinePixel(centre.Column, true, metrics, scale)],
            [GridGeometry.LinePixel(centre.Row, false, metrics, scale)],
            GridGeometry.CentreWidthPx(scale),
            metrics.Width,
            metrics.Height,
            scale);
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
        _minor.Draw(At(columns, false), At(rows, false), minorPx, width, height, scale);
        _major.Draw(At(columns, true), At(rows, true), majorPx, width, height, scale);
    }

    private static double[] At(IReadOnlyList<(double At, bool Major)> lines, bool major)
        => [.. lines.Where(line => line.Major == major).Select(line => line.At)];
}
