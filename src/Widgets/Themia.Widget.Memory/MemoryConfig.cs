using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Memory;

namespace Themia.Core.Model;

/// <summary>[S-6315] The memory reading's drawings: the same share in use, three ways ([S-6000]).</summary>
[JsonConverter(typeof(StyleJsonConverter<MemoryStyle>))]
public enum MemoryStyle
{
    /// <summary>[S-1130] The share alone, at 28.</summary>
    Number = 0,

    /// <summary>[S-6316] The reading over one bar, used against free.</summary>
    Bar = 1,

    /// <summary>[S-6314] The reading inside a half-circle gauge.</summary>
    Gauge = 2,

    /// <summary>[S-17603] The item with the reading's history faint behind it, edge to edge.</summary>
    GraphBehind = 3,

    /// <summary>[S-17603] The item with the reading's history under it, to the card's foot.</summary>
    GraphBelow = 4,
}

/// <summary>[S-1130] Physical memory in use: the reading alone. Its history is the Memory history atom's.</summary>
public sealed class MemoryConfig : GraphedReadingConfig, IStyled, IReadsSystem
{
    /// <summary>[S-6315] The reading's drawing.</summary>
    public MemoryStyle Style { get; set; } = MemoryStyle.Number;

    private static readonly StyleOption[] MemoryStyles =
    [
        StyleOption.Of(MemoryStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(MemoryStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(MemoryStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
        StyleOption.Of(MemoryStyle.Bar, MemoryStr.Styles_Memory_Bar.Local(), 0xE7A5),
        StyleOption.Of(MemoryStyle.Gauge, MemoryStr.Styles_Memory_Gauge.Local(), 0xEC4A),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => MemoryStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MemoryStyle)value;
    }

    /// <summary>[S-2513] Memory in use and its history.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Chart(SystemSource.Memory);

    /// <inheritdoc />
    protected override bool GraphStyle => Style is MemoryStyle.GraphBehind or MemoryStyle.GraphBelow;

    public override WidgetConfig Clone() => new MemoryConfig { Style = Style, Chart = Chart };
}
