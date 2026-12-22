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
/// a density selector"): the item list's one config shape (the parts and their order) on every list's layout
/// ([S-19925]; WR-122, whose Density stands under a List and nowhere else) and its own ranking and grouping. It holds every
/// process, a new card five ([S-19929]). Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class TopProcessesConfig : WidgetConfig, IReadsSystem, IItemListLayout, IHeaded
{
    /// <summary>
    /// [S-18649] Its tiles' widest value (WR-51), for the figure it ranks by: a whole percentage ("100%") by processor, a size
    /// ("1023 MB") by memory.
    /// </summary>
    ReadoutText? ITileValue.TileWidest(Locale locale) => SortBy == ProcessSort.Memory ? TileValues.Size(locale) : TileValues.Percent(locale);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-2411] The ranking.</summary>
    public ProcessSort SortBy { get; set; } = ProcessSort.Cpu;

    /// <summary>[S-2413] Every process of one executable is one item (Chrome's twenty are one Chrome).</summary>
    public bool GroupByName { get; set; } = true;

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>
    /// [S-19926] The kind of list (owner, 2026-12-22, WR-117, WR-122): all four, List first. How compact a List is is
    /// <see cref="Density"/>, never a style of its own.
    /// </summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>[S-19903] A List's density (WR-114): Regular on a new list, the device item it always drew.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    /// <summary>[S-19902] A Grid's and a Horizontal list's item style (WR-117): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19901] Their item size (WR-116, WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-19941] A process's icon cell says the figure it ranks by under the name.</summary>
    bool IListIcons.ShowsValue => true;

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-2513] The process list.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.Processes);

    public override WidgetConfig Clone() => new TopProcessesConfig
    {
        Head = Head.Clone(),
        SortBy = SortBy,
        GroupByName = GroupByName,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
        ColumnTitles = ColumnTitles,
    };

    /// <summary>[S-2411] An unknown sort ranks by processor; its layout repaired as every list's ([S-19928]); loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(ListLayouts.Repair(this, Kind.Value, ItemDensity.Regular));

        if (!Enum.IsDefined(SortBy))
        {
            notes.Add($"{Kind}: sort {(int)SortBy} is unknown; ranking by processor");
            SortBy = ProcessSort.Cpu;
        }

        return notes;
    }
}
