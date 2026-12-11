using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Memory;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1130] Physical memory in use, coloured by how full it is; its styles [S-6315].</summary>
internal sealed class MemoryMeter : MeterSource
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => MemoryModule.Opens;

    public override WidgetId Kind => new WidgetId("memory");

    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    /// <summary>[S-18662] Memory in use on its gauge: neutral to 70 %, Caution to 90 %, Critical to the end, as its pressure.</summary>
    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    public override MeterLook Look(WidgetConfig config) => Look((config as MemoryConfig)?.Style ?? MemoryStyle.Number);

    /// <summary>[S-6315] The drawing a style is.</summary>
    internal static MeterLook Look(MemoryStyle style) => style switch
    {

        MemoryStyle.Gauge => MeterLook.Gauge,
        MemoryStyle.GaugeGraphBehind => MeterLook.GaugeGraphBehind,
        MemoryStyle.GraphBehind => MeterLook.GraphBehind,
        MemoryStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    private IFeedWatch<MemorySnapshot?>? _memory;

    /// <summary>[S-17190] Memory in use is a share of the memory there is: the bar under its glyph.</summary>
    public override bool Shares => true;

    /// <summary>[S-17190] [S-18904] What is in use of what there is and what is free ("16.6 GB of 32 GB · 15.4 GB free"), from the snapshot the reading comes from.</summary>
    public override string Detail(MeterReading reading)
        => _memory is { HasValue: true, Value: { } snapshot } ? Values(Strings.Current, snapshot) : string.Empty;

    /// <summary>[S-18904] The memory item's values (WR-77): in use of the total, then what is available; empty without a total.</summary>
    internal static string Values(Locale locale, MemorySnapshot snapshot)
        => snapshot.Total > 0
            ? ReadingTexts.Values(
                MemoryStr.Styles_Memory_UsedOf.Format(locale, ("used", Formatting.Bytes(locale, MemoryFigures.Used(snapshot))), ("total", Formatting.Bytes(locale, snapshot.Total))),
                MemoryStr.Styles_Memory_Free.Format(locale, ("size", Formatting.Bytes(locale, snapshot.Available))))
            : string.Empty;

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _memory?.Dispose();
        _memory = hub.Watch(Sources.Memory, _ => { });
    }

    public override void Unwatch()
    {
        _memory?.Dispose();
        _memory = null;
    }
}
