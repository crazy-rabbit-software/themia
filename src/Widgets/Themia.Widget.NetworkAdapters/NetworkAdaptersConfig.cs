using System.Text.Json.Serialization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-17472] [S-17473] What one adapter list remembers: the device list's one config shape ([S-16636]: the adapters hidden and
/// the user's order by their ids, the parts and their order) on every list's layout ([S-19925]). Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class NetworkAdaptersConfig : WidgetConfig, IReadsSystem, IItemListLayout, IHeaded, IItemChoice, IGraphLook
{
    /// <summary>[S-22966] How each adapter's graph is drawn: bars, an area or a line.</summary>
    public ChartType Chart { get; set; } = ChartType.Bars;

    bool IGraphLook.DrawsGraph => Charts;

    /// <summary>[S-18649] Its tiles' widest value (WR-51): a download rate, "1023 MB/s".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Rate(locale);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-17473] The adapters hidden by their ids (Windows' GUIDs): the checklist's off ones.</summary>
    public List<string> Hidden { get; set; } = [];

    /// <summary>[S-17473] The user's order by ids: these first, every other after them, busiest first.</summary>
    public List<string> Order { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-19929] How many adapters a new card stands; its size alone decides how many are seen (WR-124).</summary>
    int IKitRows.Rows => ItemLayout.DefaultRows;

    /// <summary>
    /// [S-22713] Each adapter's graph beside its name or side by side with the others' (WR-193), and what there was before: a List and a Table, as two
    /// rates and an address do not fit an icon's cell ([S-22173]).
    /// </summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => KindsOffered;

    private static readonly IReadOnlyList<StyleOption> KindsOffered = ItemStyles.Of(ItemStyle.ChartRows, ItemStyle.ChartColumns, ItemStyle.List, ItemStyle.Table);

    /// <summary>[S-22174] Whether each adapter has its graph.</summary>
    internal bool Charts => ((IItemListLayout)this).Kind is ItemStyle.ChartRows or ItemStyle.ChartColumns;

    /// <summary>[S-19926] [S-22713] The kind of list; the graph beside the name on a new one. How compact a List is is <see cref="Density"/>, never a style of its own.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.ChartRows;

    /// <summary>[S-19903] [S-22170] A List's density (WR-114): Dense on a new list, the rate and the address with the link and the upload.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-19902] A Grid's and a Horizontal list's item style (WR-117): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-22482] The name under the icon or beside it: an icon alone says nothing here.</summary>
    IReadOnlyList<DesktopIconLayout> IListIcons.IconLayouts => IconLayoutsOffered;

    private static readonly IReadOnlyList<DesktopIconLayout> IconLayoutsOffered = [DesktopIconLayout.Below, DesktopIconLayout.Beside];

    /// <summary>[S-19901] Their item size (WR-116, WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-2513] The addresses and the throughput, the network reading's own feed.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.LocalAddresses, SystemSource.Network);

    /// <summary>[S-17473] [S-19928] Its layout (density, item style and size, parts) repaired, ids empty or twice dropped; loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(ListLayouts.Repair(this, Kind.Value, ItemDensity.Dense));
        Hidden = ItemOrder.Repaired(Hidden, Kind.Value, "hidden", notes);
        Order = ItemOrder.Repaired(Order, Kind.Value, "order", notes);
        notes.AddRange(ChartLooks.Repair(this, Kind.Value));
        return notes;
    }

    public override WidgetConfig Clone() => new NetworkAdaptersConfig
    {
        Head = Head.Clone(),
        Chart = Chart,
        Hidden = [.. Hidden],
        Order = [.. Order],
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
        ColumnTitles = ColumnTitles,
    };
}
