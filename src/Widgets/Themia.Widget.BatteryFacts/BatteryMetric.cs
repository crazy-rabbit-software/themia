using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Widgets;
using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.BatteryFacts;

/// <summary>
/// [S-14660] One kind of the battery facts family: one of what the battery itself reports as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.BatteryFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class BatteryMetricModule(string key)
    : MetricModule(BatteryKinds.Of(key), BatteryFactsJsonContext.Default, AddFolderId.BatteryFacts, BatteryKinds.Rank(key))
{
    /// <summary>[S-24921] The colours of its graph and its levels, where the metric has any.</summary>
    protected override IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => Kind.Key switch
    {
        "status" or "time" => [CommonSlots.Graph, CommonSlots.Low],
        "health" => [CommonSlots.Graph, .. CommonSlots.Limits(Str.Facts_Level_Worn, Str.Facts_Level_Poor)],
        "temperature" => CommonSlots.Heat,
        _ => [],
    };

    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new BatteryMetricPart(Kind.Key));
}

/// <summary>[S-14660] What a battery fact card remembers: its style; its fact is its kind's.</summary>
public abstract class BatteryMetricConfig(string key) : MetricConfig, IReadsSystem
{
    /// <summary>The fact its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => BatteryKinds.Of(Key);

    /// <summary>[S-2513] The charge and what the battery itself reports; [S-22283] the charge's hour for the kinds that draw it.</summary>
    public SystemInterests SystemWants(string systemRoot) => BatteryKinds.Charted(Key)
        ? new([FeedKey.Create(SystemSource.Battery), FeedKey.Create(SystemSource.BatteryPack)], SystemInterests.Chart(SystemSource.Battery).Series)
        : SystemInterests.Read(SystemSource.Battery, SystemSource.BatteryPack);

    public override WidgetConfig Clone()
    {
        var copy = (BatteryMetricConfig)BatteryKinds.Of(Key).Create();
        return copy;
    }
}

/// <summary>[S-21970] A battery's health: a share of a fixed whole, so it has the gauge beside the card.</summary>
public abstract class BatteryShareConfig(string key) : BatteryMetricConfig(key), IMetricStyle
{
    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public MeterStyle Style { get; set; }

    public override WidgetConfig Clone()
    {
        var copy = (BatteryShareConfig)base.Clone();
        copy.Style = Style;
        return copy;
    }
}

/// <summary>
/// [S-2423]..[S-2425] [S-14660] One of the battery's facts: its charge and status (the battery meter's own hub feed) and
/// what the battery reports through the battery class driver, said by <see cref="BatteryFactRules"/>; a machine without a battery shows its
/// "--" and why ([S-1942]). The device is asked only while Windows says there is a battery, the charge's hour only while the card has room for
/// its graph ([S-21971]).
/// </summary>
internal sealed partial class BatteryMetricPart(string key) : SystemMetricPart
{
    private readonly WatchSlot<BatteryPower?> _power = new();
    private readonly WatchSlot<BatteryPack?> _pack = new();
    private readonly FactSeries _hour = new();
    private ISystemFeeds? _hub;
    private ISystemMetricHost? _host;

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _hub = hub;
        _host = host;
        _power.Hold(hub, Sources.Battery, _ => Show());
        _hour.Hold(hub, SystemInterests.Chart(SystemSource.Battery).Series[0], BatteryKinds.Charted(key) && host.Reach.Graph, Show);
        Show();
    }

    private void Show()
    {
        if (_host is not { } host || _hub is not { } hub)
        {
            return;
        }

        if (_power is { HasValue: true, Value.HasBattery: true })
        {
            // Read in the same pass when the battery first shows up ([S-2506]); presents again then.
            _pack.Hold(hub, Sources.BatteryPack, _ => Show());
        }
        else if (_power.HasValue)
        {
            _pack.Release();
        }

        host.Present(BatteryFactRules.Of(Strings.Current, BatteryKinds.Of(key), new BatteryRead(hub.Now, TimeZoneInfo.Local)
        {
            Said = _power.HasValue,
            Power = _power.Value,
            PackSaid = _pack.HasValue,
            Pack = _pack.Value,
            Hour = _hour.Span,
        }));
    }

    public override void Detach()
    {
        _hour.Release();
        _pack.Release();
        _power.Release();
        _hub = null;
        _host = null;
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(BatteryStatusConfig))]
[JsonSerializable(typeof(BatteryTimeConfig))]
[JsonSerializable(typeof(BatteryHealthConfig))]
[JsonSerializable(typeof(BatteryFullCapacityConfig))]
[JsonSerializable(typeof(BatteryDesignCapacityConfig))]
[JsonSerializable(typeof(BatteryCyclesConfig))]
[JsonSerializable(typeof(BatteryRateConfig))]
[JsonSerializable(typeof(BatteryVoltageConfig))]
[JsonSerializable(typeof(BatteryTemperatureConfig))]
[JsonSerializable(typeof(BatteryChemistryConfig))]
[JsonSerializable(typeof(BatteryManufacturerConfig))]
internal sealed partial class BatteryFactsJsonContext : JsonSerializerContext;

/// <summary>[S-22966] A kind of the family with a graph over time, and so with a type of it.</summary>
public abstract class BatteryGraphConfig(string key) : BatteryMetricConfig(key), IGraphLook
{
    /// <inheritdoc />
    public ChartType Chart { get; set; } = ChartType.Bars;

    public override WidgetConfig Clone()
    {
        var copy = (BatteryGraphConfig)base.Clone();
        copy.Chart = Chart;
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.Value)];
}
