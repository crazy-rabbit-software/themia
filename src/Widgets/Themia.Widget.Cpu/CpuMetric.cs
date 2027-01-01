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
using Themia.Sdk.Devices;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.Cpu;

/// <summary>
/// [S-14610] One kind of the CPU facts family: one of the processor's facts as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.CpuFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class CpuMetricModule(string key)
    : MetricModule(CpuKinds.Of(key), CpuFactsJsonContext.Default, AddFolderId.CpuFacts, CpuKinds.Rank(key))
{
    /// <summary>[S-24921] The colours of its graph and its levels, where the metric has any.</summary>
    protected override IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => Kind.Key == "temperature" ? CommonSlots.Heat : [];

    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new CpuMetricPart(Kind.Key));
}

/// <summary>[S-14610] What a CPU fact card remembers: its style; its fact is its kind's. It reads the hub's counts and processor feeds.</summary>
public abstract class CpuMetricConfig(string key) : MetricConfig, IReadsSystem
{
    /// <summary>The fact its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => CpuKinds.Of(Key);

    /// <summary>[S-2513] The counts and the processor's figures, in the hub's read order ([S-2501]).</summary>
    public SystemInterests SystemWants(string systemRoot)
        => SystemInterests.Read(SystemSource.Performance, SystemSource.Processor);

    public override WidgetConfig Clone()
    {
        var copy = (CpuMetricConfig)CpuKinds.Of(Key).Create();
        return copy;
    }
}

/// <summary>
/// [S-2405] [S-14610] The processor's figures for one fact: the counts are the memory's feed; the hub reads it before the
/// processor on a tick ([S-2501]), so the processor's read is one tick's figures and a new reading. [S-21971] The load's hour and the
/// programs are asked for only while the card's box may show them.
/// </summary>
internal sealed partial class CpuMetricPart(string key) : SystemMetricPart
{
    private readonly WatchSlot<PerformanceSnapshot> _counts = new();
    private readonly WatchSlot<CpuFigures> _processor = new();
    private readonly FactPrograms _programs = new(ProcessSort.Cpu);
    private ISystemFeeds? _hub;
    private ISystemMetricHost? _host;

    /// <summary>[S-24068] The temperature as a desktop icon.</summary>
    public override DeskThing? Icon => key == "temperature" ? DeskThings.Of(Strings.Current, DeskReading.CpuTemperature) : null;

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _hub = hub;
        _host = host;
        _counts.Hold(hub, Sources.Performance, static _ => { });
        _programs.Hold(hub, key == "processes" && host.Reach.Context, Show);
        _processor.Hold(hub, Sources.Processor, _ => Show());
        Show();
    }

    private void Show()
    {
        if (_hub is not { } hub || _host is not { } host || !_processor.HasValue)
        {
            return;
        }

        var counts = _counts.HasValue ? _counts.Value.Figures : null;
        var figures = _processor.Value with
        {
            Processes = counts?.Processes,
            Threads = counts?.Threads,
            Handles = counts?.Handles,
        };

        host.Present(CpuCards.Of(key, new CpuRead(figures, hub.Now, _programs.Read())));
    }

    public override void Detach()
    {
        _processor.Release();
        _counts.Release();
        _programs.Release();
        _hub = null;
        _host = null;
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CpuSpeedConfig))]
[JsonSerializable(typeof(CpuBaseSpeedConfig))]
[JsonSerializable(typeof(CpuCoreCountConfig))]
[JsonSerializable(typeof(CpuLogicalConfig))]
[JsonSerializable(typeof(CpuProcessesConfig))]
[JsonSerializable(typeof(CpuThreadsConfig))]
[JsonSerializable(typeof(CpuHandlesConfig))]
[JsonSerializable(typeof(CpuUptimeConfig))]
[JsonSerializable(typeof(CpuTemperatureConfig))]
internal sealed partial class CpuFactsJsonContext : JsonSerializerContext;
