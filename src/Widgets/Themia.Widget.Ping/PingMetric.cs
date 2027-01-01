using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Ping;

/// <summary>
/// [S-14650] One kind of the ping facts family: one statistic of a host's latest pings as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.PingFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class PingMetricModule(string key)
    : MetricModule(PingKinds.Of(key), PingFactsJsonContext.Default, AddFolderId.PingFacts, PingKinds.Rank(key))
{
    /// <summary>[S-2427] The windows offered, in probes; one not among them shows as the default.</summary>
    internal static readonly int[] Windows = [10, 30, 60, 120, 300];

    /// <summary>[S-2426] [S-2427] The host ([S-109]), then how many of the latest pings the statistics cover, [S-20392] a slider whose steps are the windows.</summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var ping = (PingMetricConfig)config;
        menu.Lines.Add(PingHostLine.Line(menu, ping.Host, value => ping.Host = value));
        var current = Windows.Contains(ping.EffectiveWindow) ? ping.EffectiveWindow : 60;
        menu.Lines.Add(menu.Steps(Glyphs.Hours, PingStr.Details_Settings_Ping_Window_Label.Text(),
            [.. Windows.Select(w => (w, PingStr.Details_Settings_Ping_Window_Probes.Format(("count", LocaleFormat.Integer(w)))))],
            current, value => ping.Window = value));
    }

    /// <summary>[S-24921] The colours of its graph and its levels, where the metric has any.</summary>
    protected override IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => Kind.Key is "loss" or "answered" ? CommonSlots.Limits(Str.Widget_Colours_SomeLost, Str.Widget_Colours_ManyLost) : [CommonSlots.Graph];

    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new PingMetricPart(Kind.Key));
}

/// <summary>[S-2426] [S-14650] What a ping statistic card remembers: its host and its window; its statistic is its kind's.</summary>
public abstract class PingMetricConfig(string key) : MetricConfig, IReadsSystem, IPingHost
{
    public const int MinWindow = 5;

    public const int MaxWindow = SeriesHistory.MaxPingWindow;

    /// <summary>The statistic its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => PingKinds.Of(Key);

    /// <summary>Host or address to probe. Empty falls back to <see cref="HostAddress.DefaultPingHost"/>.</summary>
    public string Host { get; set; } = HostAddress.DefaultPingHost;

    /// <summary>[S-2427] How many of the latest probes the statistic covers.</summary>
    public int Window { get; set; } = 60;

    [JsonIgnore]
    public string EffectiveHost => string.IsNullOrWhiteSpace(Host) ? HostAddress.DefaultPingHost : Host.Trim();

    [JsonIgnore]
    public int EffectiveWindow => Math.Clamp(Window, MinWindow, MaxWindow);

    /// <summary>[S-2513] The statistics' window is the prober's history: a series like the meter's.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Chart(FeedKey.Create(SystemSource.Ping, EffectiveHost));

    public override WidgetConfig Clone()
    {
        var copy = (PingMetricConfig)PingKinds.Of(Key).Create();
        copy.Host = Host;
        copy.Window = Window;
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(base.Repair());
        Host ??= HostAddress.DefaultPingHost;
        if (EffectiveWindow != Window)
        {
            notes.Add($"{Kind}: window {Window} is outside {MinWindow}..{MaxWindow}; using {EffectiveWindow}");
            Window = EffectiveWindow;
        }

        return notes;
    }
}

/// <summary>
/// [S-2426]..[S-2429] [S-14650] One statistic over the latest probes of one host. [S-2508] The probes are the hub's
/// prober for the host, the one a ping meter on that host charts; the window is the prober's history, so the figure
/// survives a view switch.
/// </summary>
internal sealed partial class PingMetricPart(string key) : SystemMetricPart
{
    private PingMetricConfig? _config;
    private ISeriesWatch? _watch;
    private SeriesInterest? _series;
    private ISystemMetricHost? _host;

    /// <inheritdoc />
    public override Action? Refresh => () => _watch?.Refresh();

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _host = host;
        _config = config as PingMetricConfig;
        if (_config is not { } own)
        {
            return;
        }

        // A different host is a different prober, with its own window; a different window is the same probes counted again.
        var series = SystemInterests.For(own, SystemDrive.Root).Series[0];
        if (_watch is null || series != _series)
        {
            _watch?.Dispose();
            _series = series;
            _watch = hub.WatchSeries(series, _ => Show());
        }

        Show();
    }

    /// <summary>[S-22340] The statistic over the newest probes the window holds.</summary>
    private void Show()
    {
        if (_host is not { } host || _watch is not { } watch || _config is not { } config)
        {
            return;
        }

        var points = watch.History(config.EffectiveWindow);
        host.Present(PingCards.Of(Strings.Current, key, new PingRead(config.EffectiveHost, config.EffectiveWindow, points, watch.Added)));
    }

    public override void Detach()
    {
        _watch?.Dispose();
        _watch = null;
        _series = null;
        _host = null;
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PingAverageConfig))]
[JsonSerializable(typeof(PingMinimumConfig))]
[JsonSerializable(typeof(PingMaximumConfig))]
[JsonSerializable(typeof(PingJitterConfig))]
[JsonSerializable(typeof(PingLossConfig))]
[JsonSerializable(typeof(PingAnsweredConfig))]
internal sealed partial class PingFactsJsonContext : JsonSerializerContext;

/// <summary>[S-22966] A kind of the family with a graph over time, and so with a type of it.</summary>
public abstract class PingGraphConfig(string key) : PingMetricConfig(key), IGraphLook
{
    /// <inheritdoc />
    public ChartType Chart { get; set; } = ChartType.Bars;

    public override WidgetConfig Clone()
    {
        var copy = (PingGraphConfig)base.Clone();
        copy.Chart = Chart;
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.Value)];
}
