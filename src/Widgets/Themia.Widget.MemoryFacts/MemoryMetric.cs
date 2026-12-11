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
using Themia.Sdk.WinUI;

namespace Themia.Widget.MemoryFacts;

/// <summary>
/// [S-14630] One kind of the memory facts family: one of the memory's facts as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.MemoryFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class MemoryMetricModule(string key)
    : MetricModule(MemoryKinds.Of(key), MemoryFactsJsonContext.Default, AddFolderId.MemoryFacts, MemoryKinds.Rank(key))
{
    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new MemoryMetricPart(Kind.Key));
}

/// <summary>[S-14630] What a memory fact card remembers: its trend; its fact is its kind's.</summary>
public abstract class MemoryMetricConfig(string key) : MetricConfig, IReadsSystem
{
    /// <summary>The fact its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => MemoryKinds.Of(Key);

    /// <summary>[S-2513] The memory figures and the page files.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.Performance);

    public override WidgetConfig Clone()
    {
        var copy = (MemoryMetricConfig)MemoryKinds.Of(Key).Create();
        CopyTo(copy);
        return copy;
    }
}

/// <summary>
/// [S-2408] [S-14630] Memory available, committed, cached, the pools and the page file, one fact a card, from the hub's
/// performance feed.
/// </summary>
internal sealed class MemoryMetricPart(string key) : SystemMetricPart
{
    private readonly WatchSlot<PerformanceSnapshot> _figures = new();
    private ISystemMetricHost? _host;

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _host = host;
        _figures.Hold(hub, Sources.Performance, _ =>
        {
            NextReading();
            Show();
        });
        Show();
    }

    private void Show()
    {
        if (_host is not { } host || !_figures.HasValue)
        {
            return;
        }

        host.Present(MetricRules.Pick(MemoryDetailRules.Sheet(Strings.Current, _figures.Value.Figures, _figures.Value.Pagefile), key) with { Reading = LastReading });
    }

    public override void Detach()
    {
        _figures.Release();
        _host = null;
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MemoryAvailableConfig))]
[JsonSerializable(typeof(MemoryCommittedConfig))]
[JsonSerializable(typeof(MemoryCachedConfig))]
[JsonSerializable(typeof(MemoryPagedPoolConfig))]
[JsonSerializable(typeof(MemoryNonPagedPoolConfig))]
[JsonSerializable(typeof(MemoryPageFileConfig))]
internal sealed partial class MemoryFactsJsonContext : JsonSerializerContext;
