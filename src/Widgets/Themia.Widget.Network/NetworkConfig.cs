using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Themia.Widget.Network;

namespace Themia.Core.Model;

/// <summary>
/// [S-1193] [S-1194] What the three network readings share (Network, both directions; Download; Upload): the title bar and the time span
/// ([S-20965]) and [S-14960] the adapter, Automatic (every counted adapter together) or one. Which of them a kind says is its id.
/// </summary>
public abstract class NetworkReadingConfig : MeterConfig, IReadsSystem, IHoldsAdapter
{
    /// <summary>[S-14960] The adapter's id; null for Automatic (every counted adapter together).</summary>
    public string? Adapter { get; set; }

    /// <summary>[S-14960] Its name as last seen, for when it is not connected.</summary>
    public string? AdapterName { get; set; }

    /// <summary>[S-24835] The connection's facts but the public address: that asks a service on the internet, which only a widget added for it does ([S-2417]).</summary>
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } = MeterMetric.Of(NetworkKinds.All, NetworkDetailRules.PublicAddressKey);

    /// <summary>[S-24890] The two directions as metrics.</summary>
    protected static MeterMetric Down { get; } = new("down", Str.Details_Network_Download.Local());

    /// <inheritdoc cref="Down"/>
    protected static MeterMetric Up { get; } = new("up", Str.Details_Network_Upload.Local());

    /// <summary>[S-24835] Whether the addresses are read.</summary>
    internal bool Addressed => Said.Any(static m => m.Key == "localAddress");

    /// <summary>[S-2513] The throughput's series, the history's too; [S-14963] the chosen adapter's own.</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var traffic = SystemInterests.Chart(SystemSource.Network, NetworkAdapterRules.Normalise(Adapter) ?? string.Empty);
        return Addressed ? traffic with { Feeds = [FeedKey.Create(SystemSource.LocalAddresses), .. traffic.Feeds] } : traffic;
    }

    /// <summary>A new config of the same kind, for <see cref="Clone"/>.</summary>
    protected abstract NetworkReadingConfig Blank();

    public override WidgetConfig Clone()
    {
        var copy = With(Blank());
        (copy.Adapter, copy.AdapterName) = (Adapter, AdapterName);
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. NetworkAdapterRules.Repair(this, Kind.Value)];
}

/// <summary>[S-1193] Throughput across the active adapters (or the chosen one): download and upload, each for itself.</summary>
public sealed class NetworkConfig : NetworkReadingConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Down, Up];

    protected override NetworkReadingConfig Blank() => new NetworkConfig();
}

/// <summary>[S-1194] The download alone.</summary>
public sealed class NetworkDownloadConfig : NetworkReadingConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Down];

    protected override NetworkReadingConfig Blank() => new NetworkDownloadConfig();
}

/// <summary>[S-1194] The upload alone.</summary>
public sealed class NetworkUploadConfig : NetworkReadingConfig
{
    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [Up];

    protected override NetworkReadingConfig Blank() => new NetworkUploadConfig();
}
