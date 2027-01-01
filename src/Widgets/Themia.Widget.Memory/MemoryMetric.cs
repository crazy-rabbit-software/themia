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
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.Memory;

/// <summary>
/// [S-14630] One kind of the memory facts family: one of the memory's facts as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.MemoryFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class MemoryMetricModule(string key)
    : MetricModule(MemoryKinds.Of(key), MemoryFactsJsonContext.Default, AddFolderId.MemoryFacts, MemoryKinds.Rank(key))
{
    /// <summary>[S-24921] The colours of its graph and its levels, where the metric has any.</summary>
    protected override IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => Kind.Key switch
    {
        "available" => [CommonSlots.Graph, .. CommonSlots.Filling],
        "committed" => CommonSlots.Filling,
        _ => [],
    };

    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new MemoryMetricPart(Kind.Key));
}

/// <summary>[S-14630] What a memory fact card remembers: its style; its fact is its kind's.</summary>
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
        return copy;
    }
}

/// <summary>
/// [S-2408] [S-14630] Memory available, committed, cached, the pools and the page file, one fact a card, from the hub's
/// performance feed. [S-22252] The last hour is held only while the card's box may show them.
/// </summary>
internal sealed partial class MemoryMetricPart(string key) : SystemMetricPart
{
    private static readonly SeriesInterest Used = new(FeedKey.Create(SystemSource.Memory), string.Empty);

    private readonly WatchSlot<PerformanceSnapshot> _figures = new();

    // The feed says what is used; the card what is left.
    private readonly FactSeries _available = new(static point => 1 - point.First);
    private ISystemMetricHost? _host;

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _host = host;
        _figures.Hold(hub, Sources.Performance, _ => Show());
        _available.Hold(hub, Used, key == "available" && host.Reach.Graph, Show);
        Show();
    }

    private void Show()
    {
        // Before the first read the figures are none: "Reading…".
        _host?.Present(MemoryCards.Of(Strings.Current, key, _figures.HasValue ? _figures.Value : default, _available.Span));
    }

    public override void Detach()
    {
        _figures.Release();
        _available.Release();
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
