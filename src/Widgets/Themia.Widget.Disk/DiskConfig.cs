using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Disk;

namespace Themia.Core.Model;

/// <summary>[S-6271] The disk reading's drawings: the rate alone, or reads and writes as two bars.</summary>
[JsonConverter(typeof(StyleJsonConverter<DiskStyle>))]
public enum DiskStyle
{
    /// <summary>[S-1820] Reads and writes together, the rate alone at 28.</summary>
    Number = 0,

    /// <summary>[S-6271] The rate over reads and writes apart, each its rate and a bar against the last minute's top.</summary>
    Bars = 1,

    /// <summary>[S-17603] The item with the reading's history faint behind it, edge to edge.</summary>
    GraphBehind = 2,

    /// <summary>[S-17603] The item with the reading's history under it, to the card's foot.</summary>
    GraphBelow = 3,
}

/// <summary>[S-1165] The reads' and the writes' drawings: the item alone, or with its history behind it or under it.</summary>
[JsonConverter(typeof(StyleJsonConverter<DiskRateStyle>))]
public enum DiskRateStyle
{
    /// <summary>[S-1165] The item alone, its rate at the end.</summary>
    Number = 0,

    /// <summary>[S-17603] The item with its history faint behind it, edge to edge.</summary>
    GraphBehind = 1,

    /// <summary>[S-17603] The item with its history under it, to the card's foot.</summary>
    GraphBelow = 2,
}

/// <summary>
/// [S-1822] [S-1165] What the disk's three widgets share (the reads and writes together, the reads, the writes): the drive they
/// are about, one drive or every drive together, its series of the hub and the graph's type.
/// </summary>
public abstract class DiskRateConfig : GraphedReadingConfig, IReadsSystem, IDiskScope
{
    /// <summary>[S-1822] One drive (<see cref="Drive"/>) or every drive together.</summary>
    public DiskScope Scope { get; set; } = DiskScope.OneDrive;

    /// <summary>[S-1160] The drive to report on, as a root (<c>C:\</c>). Empty means the system drive.</summary>
    public string Drive { get; set; } = string.Empty;

    /// <summary>[S-2513] The disk activity of its series (<see cref="DiskScopes.Instance"/>).</summary>
    public SystemInterests SystemWants(string systemRoot) => DiskScopes.Wants(this, systemRoot);

    /// <summary>[S-1160] [S-1822] Keep the drive as a root; one that is not a drive letter, or an unknown scope, is repaired loudly.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. DiskScopes.Repair(this, Kind.ToString())];

    /// <summary>The shared settings onto <paramref name="copy"/>, for a kind's <c>Clone</c>.</summary>
    protected T CopyInto<T>(T copy)
        where T : DiskRateConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        copy.Scope = Scope;
        copy.Drive = Drive;
        copy.Chart = Chart;
        return copy;
    }
}

/// <summary>[S-1820] Disk throughput (reads and writes) of one drive or every drive: the reading alone. Its history is the Disk history atom's.</summary>
public sealed class DiskConfig : DiskRateConfig, IStyled
{
    private static readonly StyleOption[] DiskStyles =
    [
        StyleOption.Of(DiskStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(DiskStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(DiskStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
        StyleOption.Of(DiskStyle.Bars, DiskStr.Styles_Io_Bars.Local(), 0xE8E4),
    ];

    /// <summary>[S-6271] The reading's drawing.</summary>
    public DiskStyle Style { get; set; } = DiskStyle.Number;

    IReadOnlyList<StyleOption> IStyled.Styles => DiskStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DiskStyle)value;
    }

    /// <inheritdoc />
    protected override bool GraphStyle => Style is DiskStyle.GraphBehind or DiskStyle.GraphBelow;

    public override WidgetConfig Clone() => CopyInto(new DiskConfig { Style = Style });
}

/// <summary>[S-1165] The reads or the writes alone: one item, in the readings' three styles (no Bars: one rate is one item).</summary>
public abstract class DiskSideConfig : DiskRateConfig, IStyled
{
    private static readonly StyleOption[] SideStyles =
    [
        StyleOption.Of(DiskRateStyle.Number, Str.Styles_Reading_Value.Local(), 0xE8EF),
        StyleOption.Of(DiskRateStyle.GraphBehind, Str.Styles_Reading_GraphBehind.Local(), 0xE9D2),
        StyleOption.Of(DiskRateStyle.GraphBelow, Str.Styles_Reading_GraphBelow.Local(), 0xE9D9),
    ];

    /// <summary>[S-1165] The item's drawing.</summary>
    public DiskRateStyle Style { get; set; } = DiskRateStyle.Number;

    IReadOnlyList<StyleOption> IStyled.Styles => SideStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DiskRateStyle)value;
    }

    /// <inheritdoc />
    protected override bool GraphStyle => Style is DiskRateStyle.GraphBehind or DiskRateStyle.GraphBelow;
}

/// <summary>[S-1165] The drive's reads per second alone (the <c>diskRead</c> widget).</summary>
public sealed class DiskReadConfig : DiskSideConfig
{
    public override WidgetConfig Clone() => CopyInto(new DiskReadConfig { Style = Style });
}

/// <summary>[S-1165] The drive's writes per second alone (the <c>diskWrite</c> widget).</summary>
public sealed class DiskWriteConfig : DiskSideConfig
{
    public override WidgetConfig Clone() => CopyInto(new DiskWriteConfig { Style = Style });
}
