using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Cpu;

namespace Themia.Core.Model;

/// <summary>[S-6311] The processor reading's drawings: the number, or the number in a gauge ([S-6000]).</summary>
[JsonConverter(typeof(StyleJsonConverter<CpuStyle>))]
public enum CpuStyle
{
    /// <summary>[S-1140] The load alone, at 28.</summary>
    Number = 0,

    /// <summary>[S-6314] The load inside a half-circle gauge.</summary>
    Gauge = 1,

    /// <summary>[S-17603] The item with the reading's history faint behind it, edge to edge.</summary>
    GraphBehind = 2,

    /// <summary>[S-17603] The item with the reading's history under it, to the card's foot.</summary>
    GraphBelow = 3,

    /// <summary>[S-18910] The gauge with the reading's history faint behind it, edge to edge (WR-76).</summary>
    GaugeGraphBehind = 4,
}

/// <summary>[S-1140] Processor load: the reading alone. Its history is the CPU history atom's, its cores the CPU cores atom's.</summary>
public sealed class CpuConfig : GraphedReadingConfig, IStyled, IReadsSystem
{
    /// <summary>[S-6311] The reading's drawing.</summary>
    public CpuStyle Style { get; set; } = CpuStyle.Number;

    private static readonly StyleOption[] CpuStyles =
    [
        StyleOption.Of(CpuStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(CpuStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(CpuStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
        StyleOption.Of(CpuStyle.Gauge, CpuStr.Styles_Cpu_Gauge.Local(), 0xEC4A),
        StyleOption.Of(CpuStyle.GaugeGraphBehind, Str.Styles_Reading_GaugeGraphBehind.Local(), 0xEC49),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => CpuStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (CpuStyle)value;
    }

    /// <summary>[S-2513] The load, the one series the CPU history and the CPU cores read too.</summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        // [S-17190] The item's detail line (speed and temperature) is the processor's figures: read only where it is drawn.
        var load = SystemInterests.Chart(SystemSource.Cpu);
        return Style is not (CpuStyle.Gauge or CpuStyle.GaugeGraphBehind) ? load with { Feeds = [.. load.Feeds, FeedKey.Create(SystemSource.Processor)] } : load;
    }

    /// <inheritdoc />
    protected override bool GraphStyle => Style is CpuStyle.GraphBehind or CpuStyle.GraphBelow or CpuStyle.GaugeGraphBehind;

    public override WidgetConfig Clone() => new CpuConfig { Style = Style, Chart = Chart };
}
