using Themia.Core.SystemData;
using Themia.Core.Widgets;
using System.Text.Json.Serialization;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>[S-17423] What a drive list shows: the PC's own drives, the USB sticks plugged in, the mapped network drives.</summary>
[JsonConverter(typeof(StyleJsonConverter<DrivesShows>))]
public enum DrivesShows
{
    /// <summary>[S-16650] The PC's own disks and discs.</summary>
    Local = 0,

    /// <summary>[S-16650] The USB sticks, cards and external disks plugged in.</summary>
    UsbSticks = 1,

    /// <summary>[S-16650] The mapped network drives.</summary>
    NetworkDrives = 2,
}

/// <summary>
/// [S-16650]..[S-16654] [S-17423] A drive list, whatever it shows (<see cref="Shows"/>): the device list's one config shape
/// ([S-16636]: the drives hidden, the user's order) on every list's layout ([S-19925]). Every property is stored; copy each in
/// <see cref="Clone"/>.
/// </summary>
public sealed class DrivesConfig : WidgetConfig, IReadsSystem, IItemListLayout, IHeaded, IItemChoice
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a drive's used share, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-17423] What it lists (its preset): the PC's drives, the USB sticks, the network drives.</summary>
    public DrivesShows Shows { get; set; } = DrivesShows.Local;

    /// <inheritdoc />
    public List<string> Hidden { get; set; } = [];

    /// <inheritdoc />
    public List<string> Order { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-19929] How many drives a new card stands; its size alone decides how many are seen (WR-124).</summary>
    int IKitRows.Rows => ItemLayout.DefaultRows;

    /// <summary>[S-22710] The list types the owner chose, a new widget's first (WR-193), then the ones it had before.</summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => KindsOffered;

    private static readonly IReadOnlyList<StyleOption> KindsOffered = ItemStyles.Of(ItemStyle.Cells, ItemStyle.Lines, ItemStyle.Standing, ItemStyle.Columns, ItemStyle.Table, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid);

    /// <summary>[S-22161] What the drives read and write now (not of network drives, which Windows does not count).</summary>
    public SystemInterests SystemWants(string systemRoot) => Shows == DrivesShows.NetworkDrives ? SystemInterests.None : SystemInterests.Read(SystemSource.DiskActivity);

    /// <summary>[S-19926] [S-22710] The kind of list; cells with a bar on a new one. How compact a List is is <see cref="Density"/>, never a style of its own.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.Cells;

    /// <summary>[S-19903] A List's density (WR-114): Regular on a new list, the device item it always drew.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    /// <summary>[S-19902] A Grid's and a Horizontal list's item style (WR-117): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-22482] The name under the icon or beside it: an icon alone says nothing here.</summary>
    IReadOnlyList<DesktopIconLayout> IListIcons.IconLayouts => IconLayoutsOffered;

    private static readonly IReadOnlyList<DesktopIconLayout> IconLayoutsOffered = [DesktopIconLayout.Below, DesktopIconLayout.Beside];

    /// <summary>[S-19901] Their item size (WR-116, WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-19941] A drive's icon cell says its used share under the name.</summary>
    bool IListIcons.ShowsValue => true;

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <summary>Roots that are no drive or are there twice, a layout this build does not know ([S-19928]): repaired to the nearest, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Enum.IsDefined(Shows))
        {
            notes.Add($"{Kind}: an unknown kind of drive listed; listing the PC's drives");
            Shows = DrivesShows.Local;
        }

        Hidden = Roots(Hidden, "hidden", notes);
        Order = Roots(Order, "order", notes);
        notes.AddRange(ListLayouts.Repair(this, Kind.Value, ItemDensity.Regular));
        return notes;
    }

    /// <summary>The drive roots of <paramref name="roots"/>, once each; anything else dropped with a note.</summary>
    private List<string> Roots(List<string> roots, string what, List<string> notes)
    {
        var kept = new List<string>(roots.Count);
        foreach (var root in roots)
        {
            if (Themia.Core.Widgets.DiskRules.Root(root) is { } held && !kept.Contains(held, StringComparer.OrdinalIgnoreCase))
            {
                kept.Add(held);
            }
            else
            {
                notes.Add($"{Kind}: {what} '{root}' is not a drive or is there twice; dropped");
            }
        }

        return kept;
    }

    public override WidgetConfig Clone() => new DrivesConfig
    {
        Head = Head.Clone(),
        Shows = Shows,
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
