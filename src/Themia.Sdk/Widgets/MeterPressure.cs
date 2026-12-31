using Themia.Sdk.Bases.Gauge;

namespace Themia.Core.Widgets;

/// <summary>[S-1123] What a meter's colour says about its reading.</summary>
public enum MeterPressure
{
    /// <summary>Nothing to note: the accent colour.</summary>
    Normal = 0,

    /// <summary>Getting full or getting low: the caution colour.</summary>
    Elevated = 1,

    /// <summary>Nearly full, or nearly empty: the critical colour.</summary>
    Critical = 2,

    /// <summary>Comfortably charged: the success colour. Only a charge meter says this.</summary>
    Healthy = 3,
}

/// <summary>Which way round a meter's thresholds run.</summary>
public enum PressureScale
{
    /// <summary>Always the accent colour (throughput, latency: no "too much" a meter can know).</summary>
    None = 0,

    /// <summary>A load: caution from 70%, critical from 90% (processor, memory).</summary>
    Usage = 1,

    /// <summary>A charge running down: healthy above 50%, caution to 21%, critical at 20% and under.</summary>
    Charge = 3,
}

/// <summary>
/// [S-1123] The original's usage colours: cyan under 70%, amber 70–89%, red from 90% (battery green above 50%, amber 21–50%, red at 20% and under, accent while charging).
/// <para>
/// The colour goes on the chart, the bar and secondary bars — never on the reading itself, which
/// stays the primary text colour so it is legible whatever the load (S-432).
/// </para>
/// </summary>
public static class MeterPressures
{
    /// <summary>[S-1123] [S-18662] The whole percent a load turns Caution at.</summary>
    public const int UsageCaution = 70;

    /// <summary>[S-1123] [S-18662] The whole percent a load turns Critical at.</summary>
    public const int UsageCritical = 90;

    /// <summary>[S-1123] [S-24831] The whole percent a charge is still Critical, and still Caution, at.</summary>
    public const int ChargeCritical = 20, ChargeCaution = 50;

    /// <summary>
    /// [S-1123] A reading's share as it reads and is coloured: in whole percent, as the original compared (0.895 reads
    /// "90%" and is coloured as it reads); not finite stays so.
    /// </summary>
    public static double AsRead(double fraction)
        => double.IsFinite(fraction) ? Math.Round(Math.Clamp(fraction, 0, 1) * 100, MidpointRounding.AwayFromZero) / 100 : fraction;

    /// <summary>
    /// [S-18662] The gauge's segments of a scale, from the same thresholds as <see cref="For"/> (one rule, so the item
    /// style's colour and the gauge's segments agree; owner, 2026-12-09, WR-37: "or for cpu you should have a critical
    /// section like the last 5% or so. same for other metrics"): a load neutral to 70 %, Caution to 90 %, Critical to
    /// the end, each in the role its pressure paints (<see cref="MeterPlan.Role"/>); [S-24831] a charge
    /// Critical up to 20 %, Caution up to 50 %, neutral above; a scale without thresholds none.
    /// </summary>
    public static IReadOnlyList<GaugeSegment> Sections(PressureScale scale) => scale switch
    {
        PressureScale.Usage =>
        [
            new GaugeSegment(0, UsageCaution / 100.0),
            new GaugeSegment(UsageCaution / 100.0, UsageCritical / 100.0, MeterPlan.Role(MeterPressure.Elevated, absent: false)),
            new GaugeSegment(UsageCritical / 100.0, 1, MeterPlan.Role(MeterPressure.Critical, absent: false)),
        ],
        PressureScale.Charge =>
        [
            new GaugeSegment(0, ChargeCritical / 100.0, MeterPlan.Role(MeterPressure.Critical, absent: false)),
            new GaugeSegment(ChargeCritical / 100.0, ChargeCaution / 100.0, MeterPlan.Role(MeterPressure.Elevated, absent: false)),
            new GaugeSegment(ChargeCaution / 100.0, 1),
        ],
        _ => [],
    };

    /// <summary>The pressure of <paramref name="fraction"/> (0..1) on <paramref name="scale"/>; normal when unknown.</summary>
    public static MeterPressure For(PressureScale scale, double? fraction, bool charging = false)
    {
        if (fraction is not { } f || !double.IsFinite(f))
        {
            return MeterPressure.Normal;
        }

        // In whole percent, as the original compared: 0.895 reads "90%" and is coloured as it reads.
        var percent = Math.Round(Math.Clamp(f, 0, 1) * 100, MidpointRounding.AwayFromZero);

        return scale switch
        {
            PressureScale.Usage => percent >= UsageCritical ? MeterPressure.Critical : percent >= UsageCaution ? MeterPressure.Elevated : MeterPressure.Normal,

            // Charging is good news whatever the level, so it is the accent, not a warning.
            PressureScale.Charge when charging => MeterPressure.Normal,
            PressureScale.Charge => percent <= ChargeCritical ? MeterPressure.Critical : percent <= ChargeCaution ? MeterPressure.Elevated : MeterPressure.Healthy,
            _ => MeterPressure.Normal,
        };
    }
}
