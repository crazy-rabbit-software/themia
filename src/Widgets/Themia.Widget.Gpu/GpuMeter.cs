using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Gpu;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-430] One graphics adapter's load and its facts; the adapter's watch is the SDK's <see cref="GpuPart"/>.</summary>
internal sealed class GpuMeter : GpuPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    public override WidgetId Kind => new WidgetId("gpu");

    public override MeterLook Look(WidgetConfig config) => MeterLook.Item;
    /// <summary>[S-17190] The load is a share of the adapter: the bar under its glyph.</summary>
    public override bool Shares => true;

    /// <summary>[S-17190] [S-18903] Its memory in use of its total and its temperature where the driver reports one ("2.4 GB of 8 GB · 54 °C"), never its name (WR-77).</summary>
    public override string Detail(MeterReading reading) => GpuFacts.Context(Strings.Current, AdapterDetail) is [var line, ..] ? line : string.Empty;
}

/// <summary>[S-18903] The GPU card's title: the adapter in brackets where there are several.</summary>
internal static class GpuTexts
{
    /// <summary>The adapter at <paramref name="index"/> by its short name ("RTX 4070") where the PC has more than one; null for one or none.</summary>
    public static string? Thing(IReadOnlyList<GpuAdapter> adapters, int index)
    {
        ArgumentNullException.ThrowIfNull(adapters);
        return adapters.Count > 1 && index >= 0 && index < adapters.Count ? GpuRules.ShortName(adapters[index].Name) : null;
    }
}
