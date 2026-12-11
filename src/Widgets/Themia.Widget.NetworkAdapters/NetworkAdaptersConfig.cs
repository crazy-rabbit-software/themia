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
/// the user's order by their ids, the parts and their order, the block gap, the rows, the arrangement, a table's column
/// titles). Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class NetworkAdaptersConfig : WidgetConfig, IReadsSystem, IItemList, IItemChoice, IStyled
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a download rate, "1023 MB/s".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Rate(locale);

    /// <summary>[S-17473] The adapters hidden by their ids (Windows' GUIDs): the checklist's off ones.</summary>
    public List<string> Hidden { get; set; } = [];

    /// <summary>[S-17473] The user's order by ids: these first, every other after them, busiest first.</summary>
    public List<string> Order { get; set; } = [];

    /// <inheritdoc />
    public int Gap { get; set; }

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-16940] How its adapters are arranged: the item base's styles, the device list first.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    [JsonIgnore]
    ItemStyle IItemList.Arrangement => Style;

    IReadOnlyList<StyleOption> IStyled.Styles => ItemStyles.All;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-17473] How many adapters a new card stands (its natural height), 1 to 20; a new list three, as the drive lists.</summary>
    public int Rows { get; set; } = ItemLayout.DefaultRows;

    /// <summary>An item has one face: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an adapter item has its one face; the menu offers no lines.
        }
    }

    /// <summary>[S-2513] The addresses and the throughput, the network reading's own feed.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.LocalAddresses, SystemSource.Network);

    /// <summary>[S-17473] Rows out of range held to them, parts and gap repaired, ids empty or twice dropped; loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = ItemOrder.Repair(this, Kind.Value);
        Hidden = ItemOrder.Repaired(Hidden, Kind.Value, "hidden", notes);
        Order = ItemOrder.Repaired(Order, Kind.Value, "order", notes);
        return notes;
    }

    public override WidgetConfig Clone() => new NetworkAdaptersConfig
    {
        Hidden = [.. Hidden],
        Order = [.. Order],
        Gap = Gap,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Style = Style,
        ColumnTitles = ColumnTitles,
        Rows = Rows,
    };
}
