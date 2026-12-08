using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-17603] [S-1194] A network reading's drawings (the total's, the download's, the upload's): its item, with its history or without ([S-6000]).</summary>
[JsonConverter(typeof(StyleJsonConverter<NetworkStyle>))]
public enum NetworkStyle
{
    /// <summary>[S-1193] The item alone.</summary>
    Number = 0,

    /// <summary>[S-17603] The item with its history faint behind it.</summary>
    GraphBehind = 1,

    /// <summary>[S-17603] The item with its history under it.</summary>
    GraphBelow = 2,
}

/// <summary>
/// [S-1193] [S-1194] What the three network readings share (Network, the total; Download; Upload): the style, the graph's type
/// and [S-14960] the adapter, Automatic (every counted adapter together) or one. Their history is the Network history atom's,
/// one series of download and upload, their adapters the Network adapters atom's.
/// </summary>
public abstract class NetworkReadingConfig : GraphedReadingConfig, IStyled, IReadsSystem, IHoldsAdapter
{
    private static readonly StyleOption[] NetworkStyles =
    [
        StyleOption.Of(NetworkStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(NetworkStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(NetworkStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
    ];

    /// <summary>[S-17603] The reading's drawing.</summary>
    public NetworkStyle Style { get; set; } = NetworkStyle.Number;

    IReadOnlyList<StyleOption> IStyled.Styles => NetworkStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (NetworkStyle)value;
    }

    /// <summary>[S-14960] The adapter's id; null for Automatic (every counted adapter together).</summary>
    public string? Adapter { get; set; }

    /// <summary>[S-14960] Its name as last seen, for when it is not connected.</summary>
    public string? AdapterName { get; set; }

    /// <summary>[S-2513] The throughput's series, the history's too; [S-14963] the chosen adapter's own.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Chart(SystemSource.Network, NetworkAdapterRules.Normalise(Adapter) ?? string.Empty);

    /// <inheritdoc />
    protected override bool GraphStyle => Style is NetworkStyle.GraphBehind or NetworkStyle.GraphBelow;

    /// <summary>A new config of the same kind, for <see cref="Clone"/>.</summary>
    protected abstract NetworkReadingConfig Blank();

    public override WidgetConfig Clone()
    {
        var copy = Blank();
        (copy.Adapter, copy.AdapterName, copy.Style, copy.Chart) = (Adapter, AdapterName, Style, Chart);
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. NetworkAdapterRules.Repair(this, Kind.Value)];
}

/// <summary>[S-1193] Throughput across the active adapters (or the chosen one): download and upload together, one item.</summary>
public sealed class NetworkConfig : NetworkReadingConfig
{
    protected override NetworkReadingConfig Blank() => new NetworkConfig();
}

/// <summary>[S-1194] The download alone, one item.</summary>
public sealed class NetworkDownloadConfig : NetworkReadingConfig
{
    protected override NetworkReadingConfig Blank() => new NetworkDownloadConfig();
}

/// <summary>[S-1194] The upload alone, one item.</summary>
public sealed class NetworkUploadConfig : NetworkReadingConfig
{
    protected override NetworkReadingConfig Blank() => new NetworkUploadConfig();
}
