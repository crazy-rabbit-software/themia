using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Gpu;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-430] One graphics adapter's load, the reading alone: the number at 28, or in a gauge ([S-6320]); the adapter's watch is the SDK's <see cref="GpuPart"/>.</summary>
internal sealed class GpuMeter : GpuPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    public override WidgetId Kind => new WidgetId("gpu");

    public override MeterLook Look(WidgetConfig config) => Look((config as GpuConfig)?.Style ?? GpuStyle.Number);

    /// <summary>[S-6320] The drawing a style is.</summary>
    internal static MeterLook Look(GpuStyle style) => style switch
    {
        GpuStyle.Gauge => MeterLook.Gauge,
        GpuStyle.GaugeGraphBehind => MeterLook.GaugeGraphBehind,
        GpuStyle.GraphBehind => MeterLook.GraphBehind,
        GpuStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    /// <summary>[S-17190] The load is a share of the adapter: the bar under its glyph.</summary>
    public override bool Shares => true;

    /// <summary>[S-17190] [S-18903] Its memory in use of its total and its temperature where the driver reports one ("2.4 GB of 8 GB · 54 °C"), never its name (WR-77).</summary>
    public override string Detail(MeterReading reading) => GpuTexts.Values(Strings.Current, AdapterDetail);
}

/// <summary>[S-18903] The GPU item's texts (WR-77): the adapter in the title's brackets where there are several, its values under it.</summary>
internal static class GpuTexts
{
    /// <summary>The adapter at <paramref name="index"/> by its short name ("RTX 4070") where the PC has more than one; null for one or none.</summary>
    public static string? Thing(IReadOnlyList<GpuAdapter> adapters, int index)
    {
        ArgumentNullException.ThrowIfNull(adapters);
        return adapters.Count > 1 && index >= 0 && index < adapters.Count ? GpuRules.ShortName(adapters[index].Name) : null;
    }

    /// <summary>
    /// "2.4 GB of 8 GB · 54 °C": the video memory in use of what the adapter has (an integrated one's shared memory, it has no
    /// dedicated), then its temperature; each left off where it is not read; empty without a read.
    /// </summary>
    public static string Values(Locale locale, GpuDetail? detail)
    {
        if (detail is null)
        {
            return string.Empty;
        }

        var memory = detail switch
        {
            { DedicatedTotal: > 0, DedicatedUsed: { } used } => MemoryOf(locale, used, detail.DedicatedTotal),
            { DedicatedTotal: 0, SharedTotal: > 0, SharedUsed: { } shared } => MemoryOf(locale, shared, detail.SharedTotal),
            _ => null,
        };

        return ReadingTexts.Values(memory, detail.Sensors.Celsius is { } celsius ? CpuDetailRules.Celsius(locale, celsius) : null);
    }

    private static string MemoryOf(Locale locale, ulong used, ulong total)
        => GpuStr.Styles_Gpu_MemoryOf.Format(locale, ("used", Formatting.Bytes(locale, used)), ("total", Formatting.Bytes(locale, total)));
}
