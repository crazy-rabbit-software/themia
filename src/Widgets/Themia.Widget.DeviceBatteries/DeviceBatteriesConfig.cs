using Themia.Core.Widgets;
using System.Text.Json.Serialization;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Core.Model;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

namespace Themia.Widget.DeviceBatteries;

/// <summary>
/// [S-10000] [S-10004] What one Device batteries widget remembers: where a battery counts as low, and
/// whether a device on its charger is listed. Every property is stored; copy each in <see cref="Clone"/>.
/// </summary>
public sealed class DeviceBatteriesConfig : WidgetConfig, IItemListLayout, IHeaded, IItemChoice
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a battery, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-19929] How many devices a new card stands; its size alone decides how many are seen (WR-124).</summary>
    int IKitRows.Rows => ItemLayout.DefaultRows;

    /// <summary>[S-22711] The list types the owner chose, a new widget's first (WR-193), then the ones it had before.</summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => KindsOffered;

    private static readonly IReadOnlyList<StyleOption> KindsOffered = ItemStyles.Of(ItemStyle.Columns, ItemStyle.Standing, ItemStyle.Cells, ItemStyle.Table, ItemStyle.Lines, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid);

    /// <summary>[S-19926] [S-22711] The kind of list; a column each on a new one. How compact a List is is <see cref="Density"/>, never a style of its own.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.Columns;

    /// <summary>[S-19903] A List's density (WR-114): Regular on a new list, the device item it always drew.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    /// <summary>[S-19902] A Grid's and a Horizontal list's item style (WR-117): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-22125] The name below the icon or beside it: a glyph alone does not say which device it is.</summary>
    IReadOnlyList<DesktopIconLayout> IListIcons.IconLayouts => BatteryItems.IconLayouts;

    /// <summary>[S-19901] Their item size (WR-116, WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-19941] A device's icon cell says its battery under the name.</summary>
    bool IListIcons.ShowsValue => true;

    /// <summary>[S-16952] A table's column titles over its rows.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-16672] The parts its items leave out.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <summary>[S-17621] The devices hidden by their ids (a Bluetooth device's endpoint id, as the Bluetooth list's): the checklist's off ones.</summary>
    public List<string> Hidden { get; set; } = [];

    /// <summary>[S-17621] The user's order by device ids: these first, every other after them, lowest battery first.</summary>
    public List<string> Order { get; set; } = [];

    /// <summary>[S-10003] The thresholds offered: the tray's 20 % in the middle.</summary>
    public static readonly IReadOnlyList<int> Thresholds = [10, 15, 20, 25, 30];

    /// <summary>[S-10003] The default threshold: 20 %, where Windows calls a battery low.</summary>
    public const int DefaultThreshold = 20;

    /// <summary>[S-10003] At or below this percentage a battery is low (its number in the Critical role).</summary>
    public int LowThreshold { get; set; } = DefaultThreshold;

    /// <summary>[S-10004] List a device that is charging (on by default: it still has a level).</summary>
    public bool ShowCharging { get; set; } = true;

    /// <summary>[S-10003] The threshold in use: a hand-edited value off the offered steps is the default.</summary>
    [JsonIgnore]
    public int EffectiveThreshold => Thresholds.Contains(LowThreshold) ? LowThreshold : DefaultThreshold;

    /// <summary>[S-10003] A threshold off the offered steps is put back to the default, its layout ([S-19928]) and its choice repaired, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Thresholds.Contains(LowThreshold))
        {
            notes.Add($"deviceBatteries: low threshold {LowThreshold} is not offered; {DefaultThreshold}");
            LowThreshold = DefaultThreshold;
        }

        notes.AddRange(ListLayouts.Repair(this, "deviceBatteries", ItemDensity.Regular));
        Hidden = ItemOrder.Repaired(Hidden, "deviceBatteries", "hidden", notes);
        Order = ItemOrder.Repaired(Order, "deviceBatteries", "order", notes);
        return notes;
    }

    public override WidgetConfig Clone() => new DeviceBatteriesConfig
    {
        Head = Head.Clone(),
        LowThreshold = LowThreshold,
        ShowCharging = ShowCharging,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Hidden = [.. Hidden],
        Order = [.. Order],
        Style = Style,
        Density = Density,
        IconLayout = IconLayout,
        IconSize = IconSize,
        ColumnTitles = ColumnTitles,
    };
}
