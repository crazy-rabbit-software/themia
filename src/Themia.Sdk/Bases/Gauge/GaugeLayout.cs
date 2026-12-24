using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>
/// [S-17861] The arc's geometry, one rule for every gauge drawn: 240 degrees of the track's stroke ([S-6302]), open 120 at its
/// foot (owner, 2026-12-09, WR-36: "i like the 240 deg one"), its segments' gap and tone ([S-18661]). What stands in and round
/// it is the card's that draws it. Pure.
/// </summary>
public static class GaugeLayout
{
    /// <summary>The ring's stroke at scale 1: the family's track (a meter's bar, 4).</summary>
    public const double Stroke = FamilyShape.Track;

    /// <summary>Where the arc starts, in degrees clockwise from three o'clock: lower left, 60 under nine o'clock.</summary>
    public const double Start = 150;

    /// <summary>How far the arc sweeps: 240 degrees, open 120 at its foot.</summary>
    public const double Sweep = 240;

    /// <summary>[S-18661] The gap between two segments of the track at scale 1, rounded to whole device pixels where drawn: the family's stroke, 2.</summary>
    public const double Gap = FamilyShape.Stroke;

    /// <summary>
    /// [S-18661] How strong a coloured segment's colour stands on the track (an opacity on its role's brush): the scale reads
    /// without shouting, the value arc in the full colour is the loud part.
    /// </summary>
    public const double SegmentTone = 0.4;

    /// <summary>The angle of <paramref name="share"/> (0..1, held there; not finite is 0) on the ring, clockwise from three o'clock.</summary>
    public static double Angle(double share) => Start + ((double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0) * Sweep);
}
