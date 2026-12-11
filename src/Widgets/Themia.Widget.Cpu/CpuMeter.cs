using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Cpu;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1140] Processor load across all cores, the reading alone: the number at 28, or in a gauge ([S-6311]).</summary>
internal sealed class CpuMeter : MeterSource
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => CpuModule.Opens;

    public override WidgetId Kind => new WidgetId("cpu");

    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    /// <summary>[S-18662] The load's gauge: neutral to 70 %, Caution to 90 %, Critical to the end, as its pressure.</summary>
    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    public override MeterLook Look(WidgetConfig config) => Look((config as CpuConfig)?.Style ?? CpuStyle.Number);

    /// <summary>[S-6311] The drawing a style is.</summary>
    internal static MeterLook Look(CpuStyle style) => style switch
    {
        CpuStyle.Gauge => MeterLook.Gauge,
        CpuStyle.GaugeGraphBehind => MeterLook.GaugeGraphBehind,
        CpuStyle.GraphBehind => MeterLook.GraphBehind,
        CpuStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    private IFeedWatch<CpuFigures>? _figures;

    /// <summary>[S-17190] The load is a share of the processor: the bar at its side.</summary>
    public override bool Shares => true;

    /// <summary>[S-17190] The processor's speed now and its temperature where Windows reports one ("3.42 GHz · 54 °C").</summary>
    public override string Detail(MeterReading reading)
        => _figures is { HasValue: true, Value: { } figures } ? Detail(Strings.Current, figures) : string.Empty;

    /// <summary>[S-17190] The detail of <paramref name="figures"/>: its speed, its temperature, each left off where it is not read.</summary>
    internal static string Detail(Locale locale, CpuFigures figures)
    {
        ArgumentNullException.ThrowIfNull(figures);
        return ReadingTexts.Values(
            figures.Mhz is { } mhz && mhz > 0 ? CpuDetailRules.Gigahertz(locale, mhz) : null,
            figures.Temperature is { } t ? CpuDetailRules.Celsius(locale, t.Celsius) : null);
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _figures?.Dispose();
        _figures = hub.Watch(Sources.Processor, _ => { });
    }

    public override void Unwatch()
    {
        _figures?.Dispose();
        _figures = null;
    }
}
