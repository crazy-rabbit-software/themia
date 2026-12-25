using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Gpu;

/// <summary>
/// [S-21390] What the GPU card says beside the load, from the snapshot the load comes with: is its memory full, is it hot. Each
/// fact is there only when the driver reports it; the adapter's own name is the title's, never a fact.
/// </summary>
internal static class GpuFacts
{
    /// <summary>
    /// [S-21391] The one thing said under the load (WR-181): how hot it runs, as the processor's; where the driver reports none how full its
    /// memory is, "Memory 28%"; with neither <paramref name="average"/>.
    /// </summary>
    public static IReadOnlyList<MeterWording> Context(Locale locale, GpuDetail? detail, MeterWording? average)
    {
        string Full(double share) => GpuStr.Gpu_Context_MemoryShare.Format(locale, ("share", Formatting.Percent(locale, share)));
        return detail is not null && Temperature(locale, detail) is { } temperature ? [temperature]
            : detail is not null && Own(detail) is var (used, total) ? [new MeterWording(Full(Share(used, total)), Full(1))]
            : average is { } load ? [load] : [];
    }

    /// <summary>The memory the adapter works in: its own, or the system's where it has none; null when it is not read.</summary>
    private static (ulong Used, ulong Total)? Own(GpuDetail detail) => detail switch
    {
        { DedicatedTotal: > 0, DedicatedUsed: { } used } => (used, detail.DedicatedTotal),
        { DedicatedTotal: 0, SharedTotal: > 0, SharedUsed: { } shared } => (shared, detail.SharedTotal),
        _ => null,
    };

    /// <summary>Held at three digits: a card laid for "53 °C" would change its form at 100.</summary>
    private static MeterWording? Temperature(Locale locale, GpuDetail detail)
        => detail.Sensors.Celsius is { } celsius && double.IsFinite(celsius)
            ? new MeterWording(CpuDetailRules.Celsius(locale, celsius), FigureTemplate.Of(CpuDetailRules.Celsius(locale, 100)))
            : default(MeterWording?);

    private static double Share(ulong used, ulong total) => Math.Clamp((double)used / total, 0, 1);
}
