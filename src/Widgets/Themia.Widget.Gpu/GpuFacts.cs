using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Widget.Gpu;

/// <summary>
/// [S-21390] What the GPU card says beside the load, from the snapshot the load comes with: is its memory full, is it hot. Each
/// fact is there only when the driver reports it; the adapter's own name is the title's, never a fact.
/// </summary>
internal static class GpuFacts
{
    /// <summary>
    /// The facts in the order a larger card adds them: its memory, its temperature, the system memory it uses, its fan. An
    /// integrated adapter has no memory of its own: the system memory it uses is its Memory, and is not said twice.
    /// </summary>
    /// <param name="narrow">Whether the rows are too narrow for the whole names: "Shared" for "Shared memory".</param>
    public static IReadOnlyList<FactRow> Of(Locale locale, GpuDetail? detail, bool narrow = false)
    {
        if (detail is null)
        {
            return [];
        }

        var facts = new List<FactRow>(4);
        if (Own(detail) is var (used, total))
        {
            facts.Add(new FactRow(GpuStr.Gpu_Facts_Memory.Text(locale), Value(locale, used, total)) { Share = Share(used, total) });
        }

        if (Temperature(locale, detail) is { } temperature)
        {
            facts.Add(new FactRow(Strings.Get(locale, Str.Details_Gpu_Temperature), FactValue.Figure(temperature)));
        }

        if (detail is { DedicatedTotal: > 0, SharedTotal: > 0, SharedUsed: { } shared })
        {
            facts.Add(new FactRow(narrow ? GpuStr.Gpu_Facts_SharedShort.Text(locale) : Strings.Get(locale, Str.Details_Gpu_Shared), Value(locale, shared, detail.SharedTotal)) { Share = Share(shared, detail.SharedTotal) });
        }

        if (detail.Sensors.FanRpm is { } rpm && double.IsFinite(rpm))
        {
            facts.Add(new FactRow(Strings.Get(locale, Str.Details_Gpu_Fan), FactValue.Figure(Strings.Format(locale, Str.Details_Units_Rpm, ("value", LocaleFormat.Integer(locale, (long)Math.Round(rpm)))))));
        }

        return facts;
    }

    /// <summary>[S-21391] The line under the load, longest wording first: "2.2 of 8 GB memory, 53 °C", "2.2 of 8 GB memory"; what is not read is left out, none at all is empty.</summary>
    public static IReadOnlyList<string> Context(Locale locale, GpuDetail? detail)
    {
        if (detail is null)
        {
            return [];
        }

        var temperature = Temperature(locale, detail);
        if (Own(detail) is not var (used, total))
        {
            return temperature is null ? [] : [temperature];
        }

        var memory = UsedOf(locale, used, total);
        var alone = GpuStr.Gpu_Context_Memory.Format(locale, ("memory", memory));
        return temperature is null ? [alone] : [GpuStr.Gpu_Context_MemoryTemperature.Format(locale, ("memory", memory), ("temperature", temperature)), alone];
    }

    /// <summary>The memory the adapter works in: its own, or the system's where it has none; null when it is not read.</summary>
    private static (ulong Used, ulong Total)? Own(GpuDetail detail) => detail switch
    {
        { DedicatedTotal: > 0, DedicatedUsed: { } used } => (used, detail.DedicatedTotal),
        { DedicatedTotal: 0, SharedTotal: > 0, SharedUsed: { } shared } => (shared, detail.SharedTotal),
        _ => null,
    };

    private static string? Temperature(Locale locale, GpuDetail detail)
        => detail.Sensors.Celsius is { } celsius && double.IsFinite(celsius) ? CpuDetailRules.Celsius(locale, celsius) : null;

    /// <summary>What is used is what is read; what it is of is quiet.</summary>
    private static FactValue Value(Locale locale, ulong used, ulong total)
        => FactValue.Of(UsedOf(locale, used, total), Formatting.BytesOf(locale, used, total).Part);

    private static string UsedOf(Locale locale, ulong used, ulong total)
    {
        var (part, whole) = Formatting.BytesOf(locale, used, total);
        return GpuStr.Gpu_Facts_UsedOf.Format(locale, ("used", part), ("total", whole));
    }

    private static double Share(ulong used, ulong total) => Math.Clamp((double)used / total, 0, 1);
}
