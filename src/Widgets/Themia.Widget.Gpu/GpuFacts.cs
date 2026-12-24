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
    /// The facts in the order a larger card adds them: its memory, its temperature, the system memory it uses, its fan. An
    /// integrated adapter has no memory of its own: the system memory it uses is its Memory, and is not said twice. The row that
    /// says the memory leaves the line the temperature, the one that says the temperature leaves it the average over <paramref name="span"/>.
    /// </summary>
    public static IReadOnlyList<MeterRow> Rows(Locale locale, GpuDetail? detail, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        if (detail is null)
        {
            return [];
        }

        var most = Formatting.Percent(locale, 1);
        var average = span.HasReadings ? Formatting.Percent(locale, span.Average) : null;
        IReadOnlyList<MeterWording> during = average is null ? [] : MeterWords.During(locale, span, MeterWords.Average(locale, average, most));
        var heat = Temperature(locale, detail);
        var rows = new List<MeterRow>(4);
        if (Own(detail) is var (used, total))
        {
            rows.Add(MeterRow.Of(GpuStr.Gpu_Facts_Memory.Text(locale), UsedOf(locale, used, total), share: Share(used, total)) with { Held = Widest(locale, total), Line = heat is { } still ? Still(still) : during });
        }

        if (heat is { } temperature)
        {
            rows.Add(MeterRow.Of(Strings.Get(locale, Str.Details_Gpu_Temperature), temperature.Text) with { Held = temperature.Held, Line = during });
        }

        if (detail is { DedicatedTotal: > 0, SharedTotal: > 0, SharedUsed: { } shared })
        {
            rows.Add(MeterRow.Of(Strings.Get(locale, Str.Details_Gpu_Shared), UsedOf(locale, shared, detail.SharedTotal), GpuStr.Gpu_Facts_SharedShort.Text(locale), Share(shared, detail.SharedTotal)) with { Held = Widest(locale, detail.SharedTotal) });
        }

        if (detail.Sensors.FanRpm is { } rpm && double.IsFinite(rpm))
        {
            rows.Add(MeterRow.Of(Strings.Get(locale, Str.Details_Gpu_Fan), Rpm(locale, rpm)) with { Held = Rpm(locale, 8888) });
        }

        return rows;

        IReadOnlyList<MeterWording> Still(MeterWording temperature)
        {
            string With(string heat, string load) => GpuStr.Gpu_Context_Heat.Format(locale, ("temperature", heat), ("average", load));
            return average is null ? [temperature] : [new MeterWording(With(temperature.Text, average), With(temperature.Held, most)), temperature];
        }
    }

    /// <summary>
    /// [S-21391] The line under the load, longest wording first: "2.2 of 8 GB memory, 53 °C", "2.2 of 8 GB memory", each a part of the
    /// one before it, so a wider card only adds; never the amount alone, which under a load says not of what. A card too narrow for its word
    /// says how full the memory is, "Memory 28%", as a last resort ([S-20952]). With no memory read
    /// <paramref name="average"/> takes its place.
    /// </summary>
    public static IReadOnlyList<MeterWording> Context(Locale locale, GpuDetail? detail, MeterWording? average)
    {
        var lines = new List<MeterWording>(3);
        if (detail is not null && Own(detail) is var (used, total))
        {
            MeterWording memory = new(UsedOf(locale, used, total), Widest(locale, total));
            string Said(string text) => GpuStr.Gpu_Context_Memory.Format(locale, ("memory", text));
            string Full(double share) => GpuStr.Gpu_Context_MemoryShare.Format(locale, ("share", Formatting.Percent(locale, share)));
            lines.AddRange([new MeterWording(Said(memory.Text), Said(memory.Held)), new MeterWording(Full(Share(used, total)), Full(1)) { LastResort = true }]);
        }
        else if (average is { } load)
        {
            lines.Add(load);
        }

        return detail is not null && lines.Count > 0 && Temperature(locale, detail) is { } temperature
            ? [MeterWords.And(locale, lines[0], temperature), .. lines]
            : lines;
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

    private static string Rpm(Locale locale, double rpm)
        => Strings.Format(locale, Str.Details_Units_Rpm, ("value", LocaleFormat.Integer(locale, (long)Math.Round(rpm))));

    private static string UsedOf(Locale locale, ulong used, ulong total)
    {
        var (part, whole) = Formatting.BytesOf(locale, used, total);
        return Strings.Format(locale, Str.Readings_Of, ("used", part), ("total", whole));
    }

    /// <summary>The widest a part of <paramref name="total"/> is written, whatever it is now: the whole of it, or a part under one of its unit ("0.88 of 16 GB").</summary>
    private static string Widest(Locale locale, ulong total)
        => FigureTemplate.Of(new[] { 1, 0.5, 0.25, 0.05, 0.005, 0.0005 }.Select(share => UsedOf(locale, (ulong)(total * share), total)).MaxBy(said => said.Length)!);

    private static double Share(ulong used, ulong total) => Math.Clamp((double)used / total, 0, 1);
}
