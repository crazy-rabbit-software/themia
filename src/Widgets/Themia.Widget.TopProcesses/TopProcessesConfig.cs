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
/// process that does something, a new card seven ([S-19929]). Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class TopProcessesConfig : WidgetConfig, IReadsSystem, IItemListLayout, IHeaded
{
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
    /// [S-19926] The kind of list (owner, 2026-12-22, WR-117, WR-122): all four. How compact a List is is
    /// <see cref="Density"/>, never a style of its own. [S-24472] A new one is a table (owner, 2026-12-26: "the top processes as a default should be shown as table").
    /// </summary>
    public ItemStyle Style { get; set; } = ItemStyle.Table;

    /// <summary>All four, a new one's first ([S-6001]).</summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => KindsOffered;

    private static readonly IReadOnlyList<StyleOption> KindsOffered = ItemStyles.Of(ItemStyle.Table, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid);

    /// <summary>[S-19903] [S-22180] A List's density (WR-114): Dense on a new list, the figure over the other one and how many processes it is.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-22180] Compact and Dense: a program has no third thing to say. A stored Regular draws Dense.</summary>
    IReadOnlyList<ItemDensity> IListDensity.Densities => DensitiesOffered;

    private static readonly IReadOnlyList<ItemDensity> DensitiesOffered = [ItemDensity.Compact, ItemDensity.Dense];

    /// <summary>[S-19929] How many processes a new card stands: seven in a Table and a List, five else; its size alone decides how many are seen (WR-124).</summary>
    int IKitRows.Rows => ((IListLayout)this).ListKind is ItemStyle.Table or ItemStyle.List ? 7 : 5;

    /// <summary>[S-19902] A Grid's and a Horizontal list's item style (WR-117): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-22482] The name under the icon or beside it: an icon alone says nothing here.</summary>
    IReadOnlyList<DesktopIconLayout> IListIcons.IconLayouts => IconLayoutsOffered;

    private static readonly IReadOnlyList<DesktopIconLayout> IconLayoutsOffered = [DesktopIconLayout.Below, DesktopIconLayout.Beside];

    /// <summary>[S-19901] Their item size (WR-116, WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-19941] A process's icon cell says the figure it ranks by under the name.</summary>
    bool IListIcons.ShowsValue => true;

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-2513] [S-22183] The process list, and the whole its phrase says: the processor's load, or by memory the PC's memory.</summary>
    public SystemInterests SystemWants(string systemRoot) => SystemInterests.Read(SystemSource.Processes, SortBy == ProcessSort.Memory ? SystemSource.Memory : SystemSource.Cpu);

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
        var notes = new List<string>(ListLayouts.Repair(this, Kind.Value, ItemDensity.Dense));

        if (!Enum.IsDefined(SortBy))
        {
            notes.Add($"{Kind}: sort {(int)SortBy} is unknown; ranking by processor");
            SortBy = ProcessSort.Cpu;
        }

        return notes;
    }
}
