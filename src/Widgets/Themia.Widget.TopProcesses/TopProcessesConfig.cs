using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-2410] [S-9701] The busiest processes, by processor or by memory, on the item base (owner, 2026-12-11, WR-57: "the top
/// processes dont have our standardized looks yet ... they should also have the different styles as well. possibly not even
/// a density selector"): the item list's one config shape (its style, the parts and their order, the block gap, a table's
/// column titles, the rows) and its own ranking and grouping. No density: the thin row is a style. Every property is stored;
/// copy each in <see cref="Clone"/>.
/// </summary>
public sealed class TopProcessesConfig : WidgetConfig, IReadsSystem, IItemList, IStyled
{
    /// <summary>[S-2412] A new list's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>
    /// [S-18649] Its tiles' widest value (WR-51), for the figure it ranks by: a whole percentage ("100%") by processor, a size
    /// ("1023 MB") by memory.
    /// </summary>
    ReadoutText? ITileValue.TileWidest(Locale locale) => SortBy == ProcessSort.Memory ? TileValues.Size(locale) : TileValues.Percent(locale);

    /// <summary>[S-2411] The ranking.</summary>
    public ProcessSort SortBy { get; set; } = ProcessSort.Cpu;

    /// <summary>[S-2413] Every process of one executable is one item (Chrome's twenty are one Chrome).</summary>
    public bool GroupByName { get; set; } = true;

    /// <summary>[S-2412] How many items a new card stands (its natural height), 1 to 20; more processes scroll inside them.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <inheritdoc />
    public int Gap { get; set; }

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-9701] How its processes are arranged: the item base's styles, the List first.</summary>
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

    /// <summary>An item has one face: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: a process item has its one face; the menu offers no lines.
        }
    }

    /// <summary>[S-2513] The process list.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.Processes);

    public override WidgetConfig Clone() => new TopProcessesConfig
    {
        SortBy = SortBy,
        GroupByName = GroupByName,
        Rows = Rows,
        Gap = Gap,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Style = Style,
        ColumnTitles = ColumnTitles,
    };

    /// <summary>[S-2411] [S-2412] An unknown sort ranks by processor; rows, parts and gap repaired as every item list's; loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = ItemOrder.Repair(this, Kind.Value);

        if (!Enum.IsDefined(SortBy))
        {
            notes.Add($"{Kind}: sort {(int)SortBy} is unknown; ranking by processor");
            SortBy = ProcessSort.Cpu;
        }

        return notes;
    }
}
