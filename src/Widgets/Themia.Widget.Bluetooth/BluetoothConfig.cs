using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Bluetooth;

namespace Themia.Core.Model;

/// <summary>[S-19013] A device item's own details in its line, beside the item base's parts.</summary>
public enum BluetoothDetail
{
    /// <summary>[S-1257] The connection word ("Connected", "Paired").</summary>
    Connection = 0,

    /// <summary>[S-1256] The signal ("-67 dBm"): a short LE scan a refresh, so left out on a new card.</summary>
    Signal = 1,
}

/// <summary>[S-19013] A device item's detail table: both in the Details card, the signal left out on a new card.</summary>
public sealed class BluetoothDetails : Themia.Sdk.Parts.IPartTable<BluetoothDetail>
{
    private BluetoothDetails()
    {
    }

    public static Themia.Sdk.Parts.PartGroup Group(BluetoothDetail detail) => detail switch
    {
        BluetoothDetail.Connection => Themia.Sdk.Parts.PartGroup.Details,
        BluetoothDetail.Signal => Themia.Sdk.Parts.PartGroup.Details,
    };

    public static string Name(BluetoothDetail detail) => detail switch
    {
        BluetoothDetail.Connection => BluetoothStr.WidgetsA_Bluetooth_Settings_Connection_Label.Text(),
        BluetoothDetail.Signal => BluetoothStr.WidgetsA_Bluetooth_Settings_Signal_Label.Text(),
    };

    public static bool StartsHidden(BluetoothDetail detail) => detail is BluetoothDetail.Signal;
}

/// <summary>
/// Paired Bluetooth devices, their connection state, and their battery where they report one, as device items ([S-16660]).
/// </summary>
public sealed class BluetoothConfig : WidgetConfig, IItemListLayout, IHeaded, IItemChoice, Themia.Sdk.Parts.IHasDetails<BluetoothDetail>
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a device's battery, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-22134] How many devices a new card stands, a desk's worth; its size alone decides how many are seen (WR-124).</summary>
    int IKitRows.Rows => 5;

    /// <summary>
    /// [S-19926] The kind of list (owner, 2026-12-22, WR-117, WR-122): all four, List first. How compact a List is is
    /// <see cref="Density"/>, never a style of its own.
    /// </summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>[S-22134] A new list's density, and one's that stored none.</summary>
    private const ItemDensity StartDensity = ItemDensity.Dense;

    /// <summary>[S-19903] A List's density (WR-114): [S-22134] Dense on a new list.</summary>
    public ItemDensity Density { get; set; } = StartDensity;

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

    /// <summary>
    /// [S-1257] [S-1256] [S-19013] The details left out of an item's line: its connection word, its signal (RSSI where the
    /// radio reports it). A new card leaves out the signal: it needs a short Bluetooth LE scan on every refresh, and most
    /// paired Classic devices never report one.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<BluetoothDetail>))]
    public List<BluetoothDetail> HiddenDetails { get; set; } = Themia.Sdk.Parts.PartRules.Initial<BluetoothDetail, BluetoothDetails>();

    /// <summary>List only what is connected, rather than everything ever paired.</summary>
    public bool ConnectedOnly { get; set; }

    /// <summary>
    /// [S-16672] The parts its items leave out. [S-3252] With both the percentage and the bar left out no battery is read:
    /// the GATT read opens a BLE connection per device, the slowest part of a refresh.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <summary>[S-16661] The devices hidden by their endpoint ids: the checklist's off ones.</summary>
    public List<string> Hidden { get; set; } = [];

    /// <summary>[S-16661] The user's order by endpoint ids: these first, every other after them ([S-22131]).</summary>
    public List<string> Order { get; set; } = [];

    /// <summary>[S-16660] What an item says besides its name.</summary>
    [JsonIgnore]
    public Themia.Widget.Bluetooth.BluetoothShows Shows => new(
        Themia.Widget.Bluetooth.BluetoothItems.ReadsBattery(HiddenParts),
        Themia.Sdk.Parts.PartRules.Shows(this, BluetoothDetail.Connection),
        Themia.Sdk.Parts.PartRules.Shows(this, BluetoothDetail.Signal));

    /// <summary>
    /// [S-3256] [S-19002] The connection word is offered only where the list can hold a device that is not connected: while
    /// only connected devices are listed every item would say "Connected" (the icon's colour still does, [S-3961]).
    /// </summary>
    bool Themia.Sdk.Parts.IHasDetails<BluetoothDetail>.Offers(BluetoothDetail detail) => !(detail == BluetoothDetail.Connection && ConnectedOnly);

    /// <summary>
    /// [S-3794] How often the list is redrawn: every 30 seconds, not a setting. The radios are the host's to read, on its
    /// own cadence ([S-4474]), and a headset does not connect twice a minute.
    /// </summary>
    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromSeconds(30);

    public override WidgetConfig Clone() => new BluetoothConfig
    {
        Head = Head.Clone(),
        HiddenDetails = [.. HiddenDetails ?? []],
        ConnectedOnly = ConnectedOnly,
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

    /// <summary>[S-19928] Its layout (density, item style and size, parts) and details repaired; ids empty or twice dropped.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(ListLayouts.Repair(this, "bluetooth", StartDensity));
        notes.AddRange(Themia.Sdk.Parts.PartRules.Repair<BluetoothDetail, BluetoothDetails>(this, "bluetooth"));
        Hidden = ItemOrder.Repaired(Hidden, "bluetooth", "hidden", notes);
        Order = ItemOrder.Repaired(Order, "bluetooth", "order", notes);
        return notes;
    }
}

/// <summary>[S-16662] One paired Bluetooth device's widget: which device and what its face says besides its battery.</summary>
public sealed class BluetoothDeviceConfig : WidgetConfig, IItemParts, Themia.Sdk.Bases.IItemBase, Themia.Sdk.Parts.IHasDetails<BluetoothDetail>
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): the device's battery, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-18645] The item base its device is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-16662] The device's endpoint id; empty for the first connected one (else the first paired).</summary>
    public string Device { get; set; } = string.Empty;

    /// <summary>
    /// [S-16663] The chosen device's name as it was when chosen: its item's title while the radio cannot name it (paired no
    /// more, the radio off; WR-10: the item keeps its name). Empty with no device chosen.
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>[S-16672] The parts its face leaves out (its percentage and bar both: no battery is read).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <summary>[S-16950] The parts' order (a face has no columns).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-19013] The details left out of its line: its connection word, its signal (a short LE scan a refresh; left out on a new card).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<BluetoothDetail>))]
    public List<BluetoothDetail> HiddenDetails { get; set; } = Themia.Sdk.Parts.PartRules.Initial<BluetoothDetail, BluetoothDetails>();

    /// <summary>[S-16662] What its face says besides its name.</summary>
    [JsonIgnore]
    public Themia.Widget.Bluetooth.BluetoothShows Shows => new(
        Themia.Widget.Bluetooth.BluetoothItems.ReadsBattery(HiddenParts),
        Themia.Sdk.Parts.PartRules.Shows(this, BluetoothDetail.Connection),
        Themia.Sdk.Parts.PartRules.Shows(this, BluetoothDetail.Signal));

    /// <summary>[S-19006] The stored details repaired.</summary>
    public override IReadOnlyList<string> Repair() => Themia.Sdk.Parts.PartRules.Repair<BluetoothDetail, BluetoothDetails>(this, "bluetoothDevice");

    public override WidgetConfig Clone() => new BluetoothDeviceConfig
    {
        Device = Device,
        DeviceName = DeviceName,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
        HiddenDetails = [.. HiddenDetails ?? []],
        Base = Base,
    };
}
