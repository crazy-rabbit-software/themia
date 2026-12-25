using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.SystemData;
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
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.NetworkFacts;

/// <summary>
/// [S-14640] One kind of the network facts family: one of the connection's facts as a single metric
/// (<see cref="MetricModule"/>), at home in its family (<see cref="AddFolderId.NetworkFacts"/>). SPEC.md beside this file.
/// </summary>
public abstract class NetworkMetricModule(string key)
    : MetricModule(NetworkKinds.Of(key), NetworkFactsJsonContext.Default, AddFolderId.NetworkFacts, NetworkKinds.Rank(key))
{
    /// <summary>
    /// [S-14962] A fact of one adapter: its Adapter line, the network kinds' shared one. [S-2417] The public address asks a
    /// third party (the machine's address on the internet, whatever adapter it leaves by): whom, and how often, is said on
    /// its page.
    /// </summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is NetworkAdapterMetricConfig held)
        {
            menu.Lines.Add(AdapterMenuLines.Adapter(menu, held, AdapterList.Now()));
        }

        if (config is NetworkMetricConfig { ShowsPublicAddress: true })
        {
            menu.Lines.Add(WidgetMenuLines.Note(NetworkFactsStr.Details_Settings_Network_Public_Desc.Format(("minutes", (long)NetworkDetailRules.PublicAddressLifetime.TotalMinutes))));
        }
    }

    public override FrameworkElement CreateView(IWidgetHost host)
        => new SystemMetricView(host, Kind, new NetworkMetricPart(Kind.Key));
}

/// <summary>[S-14640] What a network fact card remembers: its fact is its kind's (the public address's holds no adapter).</summary>
public abstract class NetworkMetricConfig(string key) : MetricConfig, IReadsSystem
{
    /// <summary>The fact its kind shows.</summary>
    [JsonIgnore]
    public string Key { get; } = key;

    /// <inheritdoc />
    protected override MetricKind Metric => NetworkKinds.Of(Key);

    /// <summary>
    /// [S-2417] Whether it asks a public service for this connection's public address: only the public address's own card
    /// does, a widget the user adds for it (it is a request to somebody else's server).
    /// </summary>
    [JsonIgnore]
    public bool ShowsPublicAddress => Key == NetworkDetailRules.PublicAddressKey;

    /// <summary>[S-2513] The addresses and the throughput; [S-2417] the public lookup only for the public address's card; [S-22321] the hour of what is counted.</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var reads = SystemInterests.Read(ShowsPublicAddress
            ? [SystemSource.LocalAddresses, SystemSource.PublicAddress, SystemSource.Network]
            : [SystemSource.LocalAddresses, SystemSource.Network]);
        return NetworkMetricPart.Counts(Key) ? reads with { Series = [NetworkMetricPart.Hour(this as IHoldsAdapter)] } : reads;
    }

    public override WidgetConfig Clone()
    {
        var copy = (NetworkMetricConfig)NetworkKinds.Of(Key).Create();
        return copy;
    }
}

/// <summary>
/// [S-14960] A network fact of one adapter (the six but the public address): its Adapter, Automatic or one of Windows' adapters
/// by its id; one that is not there is kept, its fact "--" with the reason ([S-14964]).
/// </summary>
public abstract class NetworkAdapterMetricConfig(string key) : NetworkMetricConfig(key), IHoldsAdapter
{
    /// <summary>[S-14960] The adapter's id; null for Automatic.</summary>
    public string? Adapter { get; set; }

    /// <summary>[S-14960] Its name as last seen, for when it is not connected.</summary>
    public string? AdapterName { get; set; }

    public override WidgetConfig Clone()
    {
        var copy = (NetworkAdapterMetricConfig)base.Clone();
        copy.Adapter = Adapter;
        copy.AdapterName = AdapterName;
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. NetworkAdapterRules.Repair(this, Kind.Value)];
}

/// <summary>
/// [S-2415]..[S-2419] [S-14640] One of the connection's facts from the network meter's own hub feed (one read for a meter
/// and every card); the addresses are read before the throughput on a tick ([S-2501]), so the throughput's read is a
/// new reading of one tick.
/// </summary>
internal sealed partial class NetworkMetricPart(string key) : SystemMetricPart
{
    private readonly WatchSlot<ThroughputSample?> _throughput = new();
    private readonly WatchSlot<IReadOnlyDictionary<string, string>> _addresses = new();
    private readonly WatchSlot<PublicAddressReading> _public = new();
    private ISystemFeeds? _hub;
    private ISystemMetricHost? _host;
    private IHoldsAdapter? _adapter;
    private FactSeries? _hour;

    /// <summary>Whether <paramref name="key"/> is an amount moved, whose last hour the card says.</summary>
    public static bool Counts(string key) => key is "received" or "sent";

    /// <summary>[S-14963] The throughput's series of the chosen adapter, or of every counted one together.</summary>
    public static SeriesInterest Hour(IHoldsAdapter? held) => new(FeedKey.Create(SystemSource.Network), NetworkAdapterRules.Normalise(held?.Adapter) ?? string.Empty);

    public override void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host)
    {
        _hub = hub;
        _host = host;
        var own = config as NetworkMetricConfig;
        _adapter = config as IHoldsAdapter;
        _addresses.Hold(hub, Sources.LocalAddresses, static _ => { });

        // [S-2417] The public lookup runs only for the public address's card.
        if (own is { ShowsPublicAddress: true })
        {
            _public.Hold(hub, Sources.PublicAddress, _ => Show());
        }
        else
        {
            _public.Release();
        }

        // [S-21971] The hour of an amount moved, while the box has room to say it; the throughput's read of the same tick shows it.
        _hour ??= key == "sent" ? new FactSeries(static p => p.Second) : new FactSeries();
        _hour.Hold(hub, Hour(_adapter), Counts(key) && (host.Reach.Context || host.Reach.Graph), static () => { });
        _throughput.Hold(hub, Sources.Network, _ => Show());
        Show();
    }

    private void Show()
    {
        if (_host is not { } host || _hub is not { } hub || !_throughput.HasValue)
        {
            return;
        }

        var addresses = _addresses.HasValue ? _addresses.Value : new Dictionary<string, string>();
        var publicAddress = _public.Current is null
            ? new PublicAddressReading(PublicAddressState.Off)
            : _public.HasValue ? _public.Value : new PublicAddressReading(PublicAddressState.Checking);

        host.Present(NetworkCards.Of(Strings.Current, key, new NetworkRead(_throughput.Value, addresses, publicAddress, _adapter?.Adapter, _adapter?.AdapterName) { Span = _hour?.Span, Running = hub.Now - hub.Started }));
    }

    public override void Detach()
    {
        _throughput.Release();
        _public.Release();
        _addresses.Release();
        _hour?.Release();
        _hub = null;
        _host = null;
        _adapter = null;
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(NetworkLocalAddressConfig))]
[JsonSerializable(typeof(NetworkReceivedConfig))]
[JsonSerializable(typeof(NetworkSentConfig))]
[JsonSerializable(typeof(NetworkLinkSpeedConfig))]
[JsonSerializable(typeof(NetworkPublicAddressConfig))]
internal sealed partial class NetworkFactsJsonContext : JsonSerializerContext;

/// <summary>[S-22966] A kind of the family with a graph over time, and so with a type of it.</summary>
public abstract class NetworkAdapterGraphConfig(string key) : NetworkAdapterMetricConfig(key), IGraphLook
{
    /// <inheritdoc />
    public ChartType Chart { get; set; } = ChartType.Bars;

    public override WidgetConfig Clone()
    {
        var copy = (NetworkAdapterGraphConfig)base.Clone();
        copy.Chart = Chart;
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.Value)];
}
