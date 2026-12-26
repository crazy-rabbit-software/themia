using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-24202] The field a line is laid in (<paramref name="Width"/> by <paramref name="Height"/>), drawn on the display's pixels: by the part of a pixel that takes
/// (<paramref name="Across"/>, <paramref name="Down"/>) larger or smaller, so the line ends and its area stands on whole ones. Pure.
/// </summary>
public readonly record struct TraceField(double Width, double Height, double Across, double Down)
{
    /// <summary>How far a line runs on past the field's side, where it is cut.</summary>
    private const double Past = 2 * FamilyShape.Stroke;

    /// <summary>Where a point laid in the field is drawn.</summary>
    public ChartPoint At(ChartPoint point) => new(point.X * Across, point.Y * Down);

    /// <summary>
    /// A line as drawn: one that begins or ends at a side of the field runs on past it the way it was going, so the field cuts it upright there. A stroke that ends at the side ends
    /// across its own direction: a steep one stood out over the field on one half and short of it on the other.
    /// </summary>
    public IReadOnlyList<ChartPoint> Reaching(IReadOnlyList<ChartPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        List<ChartPoint> line = [.. points.Select(At)];
        if (line.Count < 2)
        {
            return line;
        }

        if (Math.Abs(points[0].X) < 1e-6)
        {
            line.Insert(0, On(line[1], line[0]));
        }

        if (Math.Abs(points[^1].X - Width) < 1e-6)
        {
            line.Add(On(line[^2], line[^1]));
        }

        return line;
    }

    /// <summary>The point past <paramref name="to"/> on the way there from <paramref name="from"/>.</summary>
    private static ChartPoint On(ChartPoint from, ChartPoint to)
    {
        var (x, y) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Sqrt((x * x) + (y * y));
        return length > 0 ? new(to.X + (x / length * Past), to.Y + (y / length * Past)) : to;
    }
}
