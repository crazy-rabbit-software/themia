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
