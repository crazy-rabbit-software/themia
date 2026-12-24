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
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Facts;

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
/// performance feed. [S-22252] The last hour and the programs are held only while the card's box may show them.
/// </summary>
internal sealed partial class MemoryMetricPart(string key) : SystemMetricPart
{
    private static readonly SeriesInterest Used = new(FeedKey.Create(SystemSource.Memory), string.Empty);

    private readonly WatchSlot<PerformanceSnapshot> _figures = new();

    // The feed says what is used; the card what is left.
    private readonly FactSeries _available = new(static point => 1 - point.First);
    private readonly FactPrograms _programs = new(ProcessSort.Memory);
    private ISystemMetricHost? _host;

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _host = host;
        _figures.Hold(hub, Sources.Performance, _ => Show());
        _available.Hold(hub, Used, key == "available" && host.Reach.Graph, Show);
        _programs.Hold(hub, key is "available" or "committed" && host.Reach.Causes, Show);
        Show();
    }

    private void Show()
    {
        // Before the first read the figures are none: "Reading…".
        _host?.Present(MemoryCards.Of(Strings.Current, key, _figures.HasValue ? _figures.Value : default, _available.Span, Users(_programs.Read())));
    }

    private static FactCauses? Users(IReadOnlyList<FactProgram> programs)
        => FactPrograms.Causes(MemoryFactsStr.MemoryFacts_UsingMost.Text(), programs, sample => Formatting.Bytes(sample.Memory)) is not { } causes ? null
            : causes with { Rows = [.. causes.Rows.Select(row => row with { Held = Formatting.Bytes(MemoryCards.Pooled) })] };

    public override void Detach()
    {
        _figures.Release();
        _available.Release();
        _programs.Release();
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
