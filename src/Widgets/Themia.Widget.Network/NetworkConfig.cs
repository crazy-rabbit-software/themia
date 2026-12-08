using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-17603] The network reading's drawings: download over upload as two items, with their histories or without ([S-6000]).</summary>
[JsonConverter(typeof(StyleJsonConverter<NetworkStyle>))]
public enum NetworkStyle
{
    /// <summary>[S-17190] The two items alone.</summary>
    Number = 0,

    /// <summary>[S-17603] Each item with its own history faint behind it.</summary>
    GraphBehind = 1,

    /// <summary>[S-17603] The two items with their histories under them, one plot.</summary>
    GraphBelow = 2,
}

/// <summary>
/// [S-1190] Throughput across the active adapters: the reading alone, download over upload; [S-14960] or one adapter's,
/// its Adapter. Its history is the Network history atom's, its adapters the Network adapters atom's.
/// </summary>
public sealed class NetworkConfig : GraphedReadingConfig, IStyled, IReadsSystem, IHoldsAdapter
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

    public override WidgetConfig Clone() => new NetworkConfig { Adapter = Adapter, AdapterName = AdapterName, Style = Style, Chart = Chart };

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. NetworkAdapterRules.Repair(this, Kind.Value)];
}
