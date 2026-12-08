using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Memory;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1130] Physical memory in use, coloured by how full it is; its styles [S-6315].</summary>
internal sealed class MemoryMeter : MeterPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => MemoryModule.Opens;

    public override WidgetId Kind => new WidgetId("memory");

    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override MeterLook Look(WidgetConfig config) => Look((config as MemoryConfig)?.Style ?? MemoryStyle.Number);

    /// <summary>[S-6315] The drawing a style is.</summary>
    internal static MeterLook Look(MemoryStyle style) => style switch
    {
        MemoryStyle.Bar => MeterLook.Rows,
        MemoryStyle.Gauge => MeterLook.Gauge,
        MemoryStyle.GraphBehind => MeterLook.GraphBehind,
        MemoryStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    private IFeedWatch<MemorySnapshot?>? _memory;

    /// <summary>[S-17190] Memory in use is a share of the memory there is: the bar under its glyph.</summary>
    public override bool Shares => true;

    /// <summary>[S-17190] What is in use of what there is ("16.6 GB of 32 GB"), from the snapshot the reading comes from.</summary>
    public override string Detail(MeterReading reading)
        => _memory is { HasValue: true, Value: { } snapshot } && snapshot.Total > 0
            ? MemoryStr.Styles_Memory_UsedOf.Format(("used", Formatting.Bytes(MemoryFigures.Used(snapshot))), ("total", Formatting.Bytes(snapshot.Total)))
            : string.Empty;

    public override void Watch(ISystemFeeds hub, IMeterHost host)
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

    /// <summary>[S-6316] One bar, used against free, from the snapshot the reading itself comes from.</summary>
    public override MeterItemsWatch? WatchItems(ISystemFeeds hub, Action<IReadOnlyList<MeterItem>> onItems)
        => MeterItemsWatch.Of(hub, Sources.Memory, snapshot => snapshot is { } s ? Items(s) : [], onItems);

    private static IReadOnlyList<MeterItem> Items(MemorySnapshot snapshot)
    {
        // The reading's own figures ([S-1130]), so the bar and the number agree to the byte.
        if (MemoryFigures.UsedFraction(snapshot) is not { } fraction)
        {
            return [];
        }

        var used = MemoryFigures.Used(snapshot);

        return
        [
            new MeterItem(
                fraction,
                MeterPressures.For(PressureScale.Usage, fraction),
                MemoryStr.Styles_Memory_Used.Format(("size", Formatting.Bytes(used))),
                MemoryStr.Styles_Memory_Free.Format(("size", Formatting.Bytes(snapshot.Total - used)))),
        ];
    }
}
