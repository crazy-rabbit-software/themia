using Themia.Core.Geometry;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24882] The outline of a bar that stands on the screen's edge: a side on the edge (its work area's, so a taskbar's edge too)
/// has no line, and where the bar leaves the edge its corner turns outward onto it, so bar and edge are one shape. A corner
/// between two sides on edges fills the screen's corner; one on none is round as on any bar. Physical sides, clockwise.
/// </summary>
/// <param name="Left">The left side stands on the edge; the others likewise.</param>
public readonly record struct EdgeMelt(bool Left, bool Top, bool Right, bool Bottom)
{
    /// <summary>Closer than this is on the edge.</summary>
    private const double Near = 0.5;

    /// <summary>The sides of <paramref name="bar"/> that stand on the edges of <paramref name="area"/>.</summary>
    public static EdgeMelt Of(DipRect bar, DipRect area) => new(
        Math.Abs(bar.X - area.X) < Near,
        Math.Abs(bar.Y - area.Y) < Near,
        Math.Abs(bar.X + bar.Width - (area.X + area.Width)) < Near,
        Math.Abs(bar.Y + bar.Height - (area.Y + area.Height)) < Near);

    /// <summary>The whole shape, to fill: one closed figure.</summary>
    public OutlineFigure Fill(double width, double height, double radius) => Runs(width, height, radius, 0, whole: true)[0];

    /// <summary>
    /// The line round it, <paramref name="thickness"/> wide and wholly inside the shape: closed for a bar on no edge, else open
    /// where the bar stands on one.
    /// </summary>
    public IReadOnlyList<OutlineFigure> Stroke(double width, double height, double radius, double thickness)
        => Runs(width, height, radius, thickness / 2, whole: !(Left || Top || Right || Bottom));

    /// <summary>
    /// The corners that turn outward alone, each closed and reaching <paramref name="under"/> into the bar, for a bar whose own
    /// ground is a plain box.
    /// </summary>
    public IReadOnlyList<OutlineFigure> Flares(double width, double height, double radius, double under)
    {
        var flares = new List<OutlineFigure>(2);
        for (var k = 0; k < 4; k++)
        {
            var (before, after) = (On(k + 3), On(k));
            if (before == after)
            {
                continue;
            }

            var turn = Turn(k, width, height, radius, 0);
            var edge = before ? Way(k + 3) : Back(k);
            var (cx, cy) = Corner(k, width, height, 0);

            // The far end on the edge, the end on the bar's side, then back under the bar.
            var (outer, inner) = before ? (turn.From, turn.To) : (turn.To, turn.From);
            flares.Add(new OutlineFigure(
                outer.X,
                outer.Y,
                [
                    new OutlineSegment(inner.X, inner.Y, turn.Radius, Outward: before),
                    new OutlineSegment(inner.X - (edge.X * under), inner.Y - (edge.Y * under), 0),
                    new OutlineSegment(cx - (edge.X * under), cy - (edge.Y * under), 0),
                ],
                Closed: true));
        }

        return flares;
    }

    /// <summary>Whether side k (top, right, bottom, left, clockwise) stands on the edge.</summary>
    private bool On(int k) => (k % 4) switch
    {
        0 => Top,
        1 => Right,
        2 => Bottom,
        _ => Left,
    };

    /// <summary>The way side k is walked, clockwise.</summary>
    private static (double X, double Y) Way(int k) => (k % 4) switch
    {
        0 => (1, 0),
        1 => (0, 1),
        2 => (-1, 0),
        _ => (0, -1),
    };

    private static (double X, double Y) Back(int k)
    {
        var (x, y) = Way(k);
        return (-x, -y);
    }

    /// <summary>The corner side k starts at, the line <paramref name="inset"/> inside the shape: a side on the edge runs that much past it.</summary>
    private (double X, double Y) Corner(int k, double width, double height, double inset)
    {
        var (left, top, right, bottom) = (Left ? -inset : inset, Top ? -inset : inset, Right ? -inset : inset, Bottom ? -inset : inset);
        return k switch
        {
            0 => (left, top),
            1 => (width - right, top),
            2 => (width - right, height - bottom),
            _ => (left, height - bottom),
        };
    }

    /// <summary>How the outline turns at corner k: from where to where, on which radius, and whether outward.</summary>
    private ((double X, double Y) From, (double X, double Y) To, double Radius, bool Outward) Turn(int k, double width, double height, double radius, double inset)
    {
        var (x, y) = Corner(k, width, height, inset);
        var (before, after) = (On(k + 3), On(k));
        if (before && after)
        {
            return ((x, y), (x, y), 0, false);
        }

        // Round inward: the arc takes its radius off both sides. Outward: it goes that far past the corner along the edge.
        var outward = before || after;
        var r = outward ? radius + inset : Math.Max(0, radius - inset);
        var (a, b) = (Way(k + 3), Way(k));
        var from = before ? 1 : -1;
        var to = after ? -1 : 1;
        return ((x + (a.X * r * from), y + (a.Y * r * from)), (x + (b.X * r * to), y + (b.Y * r * to)), r, outward);
    }

    private List<OutlineFigure> Runs(double width, double height, double radius, double inset, bool whole)
    {
        // As a card's: no more round than half the bar.
        var r = Math.Max(0, Math.Min(radius, Math.Min(width, height) / 2));
        var figures = new List<OutlineFigure>(2);
        for (var k = 0; k < 4; k++)
        {
            // A line starts at the corner after a side on the edge; a whole outline at the first.
            if (whole ? k > 0 : !(On(k + 3) && !On(k)))
            {
                continue;
            }

            var start = Turn(k, width, height, r, inset);
            var segments = new List<OutlineSegment>(8);
            Add(segments, start.To, start.Radius, start.Outward);
            for (var side = k; ; side++)
            {
                var turn = Turn((side + 1) % 4, width, height, r, inset);
                segments.Add(new OutlineSegment(turn.From.X, turn.From.Y, 0));
                if (whole && side == k + 3)
                {
                    break;
                }

                Add(segments, turn.To, turn.Radius, turn.Outward);
                if (!whole && On(side + 1))
                {
                    break;
                }
            }

            figures.Add(new OutlineFigure(start.From.X, start.From.Y, segments, Closed: whole));
        }

        return figures;
    }

    private static void Add(List<OutlineSegment> segments, (double X, double Y) to, double radius, bool outward)
    {
        if (radius > 0)
        {
            segments.Add(new OutlineSegment(to.X, to.Y, radius, outward));
        }
    }
}
