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
public sealed class DeviceBatteriesConfig : WidgetConfig, IItemList, IItemChoice, IStyled
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a battery, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-11028] [S-16665] How many devices a new card stands (its natural height), 1..20; a new list three.</summary>
    public int Rows { get; set; } = ItemLayout.DefaultRows;

    /// <summary>[S-16940] How its devices are arranged: the item base's styles, the device list first.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    [JsonIgnore]
    ItemStyle IItemList.Arrangement => Style;

    IReadOnlyList<StyleOption> IStyled.Styles => ItemStyles.All;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    /// <summary>[S-16952] A table's column titles over its rows.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-16665] A device item has its one face: the menu offers no lines.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: a device item has its one face.
        }
    }

    /// <summary>[S-16666] One grid cell between two devices, so each stands as a card of its own.</summary>
    public int Gap { get; set; }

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

    /// <summary>[S-10001] The most rows the list holds: a ceiling, not a setting.</summary>
    public const int MaxDevices = 30;

    /// <summary>[S-10003] At or below this percentage a battery is low (its number in the Critical role).</summary>
    public int LowThreshold { get; set; } = DefaultThreshold;

    /// <summary>[S-10004] List a device that is charging (on by default: it still has a level).</summary>
    public bool ShowCharging { get; set; } = true;

    /// <summary>[S-10003] The threshold in use: a hand-edited value off the offered steps is the default.</summary>
    [JsonIgnore]
    public int EffectiveThreshold => Thresholds.Contains(LowThreshold) ? LowThreshold : DefaultThreshold;

    /// <summary>[S-10003] A threshold off the offered steps is put back to the default, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Thresholds.Contains(LowThreshold))
        {
            notes.Add($"deviceBatteries: low threshold {LowThreshold} is not offered; {DefaultThreshold}");
            LowThreshold = DefaultThreshold;
        }

        notes.AddRange(ItemOrder.Repair(this, "deviceBatteries"));
        Hidden = ItemOrder.Repaired(Hidden, "deviceBatteries", "hidden", notes);
        Order = ItemOrder.Repaired(Order, "deviceBatteries", "order", notes);
        return notes;
    }

    public override WidgetConfig Clone() => new DeviceBatteriesConfig
    {
        LowThreshold = LowThreshold,
        ShowCharging = ShowCharging,
        Gap = Gap,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        Hidden = [.. Hidden],
        Order = [.. Order],
        Rows = Rows,
        Style = Style,
        ColumnTitles = ColumnTitles,
    };
}
