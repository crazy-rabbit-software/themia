namespace Themia.Core.Astronomy;

/// <summary>A point in a drawing's own space.</summary>
public readonly record struct PlotPoint(double X, double Y);

/// <summary>[S-21270] A stretch of time under one sky: a body's pass from its rise to its set, a night from dusk to dawn.</summary>
public readonly record struct SkySpan(DateTimeOffset From, DateTimeOffset To)
{
    public TimeSpan Length => To - From;

    /// <summary>Where <paramref name="at"/> stands in it: 0 at its start, 1 at its end, unclamped.</summary>
    public double ShareOf(DateTimeOffset at) => To > From ? (at - From) / (To - From) : 0;

    public bool Holds(DateTimeOffset at) => at >= From && at <= To;

    public bool Overlaps(SkySpan other) => From < other.To && other.From < To;

    /// <summary>Whether all of <paramref name="other"/> lies in it.</summary>
    public bool Covers(SkySpan other) => From <= other.From && other.To <= To;
}

/// <summary>
/// [S-21270] A body's pass as a path to draw: its real height over real time, as shares of the pass and of its highest point, so
/// a plot of any size is a multiplication. Both ends stand on the horizon the pass was cut at. Pure.
/// </summary>
public static class SkyTrack
{
    /// <summary>The steps of a whole pass: a smooth line at any width a card has.</summary>
    public const int Steps = 60;

    /// <summary>
    /// How high the path's top stands over the horizon in <paramref name="room"/> on a card <paramref name="width"/> wide: all of it, but never more than
    /// half the width, or a narrow card's day is a spike. What is left over it is sky.
    /// </summary>
    public static double Rise(double width, double room) => Math.Max(0, Math.Min(room, Math.Floor(width / 2)));

    /// <summary>
    /// The path of <paramref name="pass"/> between two shares of it: X the share of its time, Y the height over
    /// <paramref name="horizon"/> as a share of the pass's highest (0 on the horizon, 1 the top).
    /// </summary>
    public static IReadOnlyList<PlotPoint> Points(SkySpan pass, Func<DateTimeOffset, double> altitude, double horizon, double from = 0, double to = 1)
    {
        ArgumentNullException.ThrowIfNull(altitude);
        double High(double share) => altitude(pass.From + (pass.Length * share)) - horizon;

        // The times of an end know the crossing to the second, the height to a fraction of a degree: what it is off at the two ends is
        // taken out along the way, so the line runs into the horizon without a kink.
        var (start, end) = (High(0), High(1));
        double Over(double share) => High(share) - start - ((end - start) * share);
        var top = Enumerable.Range(0, Steps + 1).Max(i => Over((double)i / Steps));
        if (!(top > 0))
        {
            return [];
        }

        var points = new PlotPoint[Steps + 1];
        for (var i = 0; i <= Steps; i++)
        {
            var share = from + ((to - from) * i / Steps);
            points[i] = new PlotPoint(share, Math.Clamp(Over(share) / top, 0, 1));
        }

        return points;
    }
}
