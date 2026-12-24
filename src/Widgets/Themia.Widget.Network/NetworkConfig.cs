using Themia.Core.SystemData;
using Themia.Core.Widgets;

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

    /// <summary>[S-2513] The throughput's series, the history's too; [S-14963] the chosen adapter's own.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Chart(SystemSource.Network, NetworkAdapterRules.Normalise(Adapter) ?? string.Empty);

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
    protected override NetworkReadingConfig Blank() => new NetworkConfig();
}

/// <summary>[S-1194] The download alone.</summary>
public sealed class NetworkDownloadConfig : NetworkReadingConfig
{
    protected override NetworkReadingConfig Blank() => new NetworkDownloadConfig();
}

/// <summary>[S-1194] The upload alone.</summary>
public sealed class NetworkUploadConfig : NetworkReadingConfig
{
    protected override NetworkReadingConfig Blank() => new NetworkUploadConfig();
}
