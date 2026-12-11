using Themia.Core.Widgets;
using System.Text.Json.Serialization;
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
/// ([S-16636]: the drives hidden, the user's order, the block gap, the rows). Every property is stored; copy each in
/// <see cref="Clone"/>.
/// </summary>
public sealed class DrivesConfig : WidgetConfig, IItemList, IItemChoice, IStyled
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): a drive's used share, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-17423] What it lists (its preset): the PC's drives, the USB sticks, the network drives.</summary>
    public DrivesShows Shows { get; set; } = DrivesShows.Local;

    /// <inheritdoc />
    public List<string> Hidden { get; set; } = [];

    /// <inheritdoc />
    public List<string> Order { get; set; } = [];

    /// <inheritdoc />
    public int Gap { get; set; }

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <inheritdoc />
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-16940] How its drives are arranged: the item base's styles, the device list first.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    [JsonIgnore]
    ItemStyle IItemList.Arrangement => Style;

    IReadOnlyList<Themia.Core.Widgets.StyleOption> IStyled.Styles => ItemStyles.All;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    /// <inheritdoc />
    public bool ColumnTitles { get; set; } = true;

    /// <inheritdoc cref="IKitRows.Rows" />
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
            // ignore: a device item has its one face; the menu offers no lines.
        }
    }

    /// <summary>Roots that are no drive or are there twice, rows out of range: repaired to the nearest, loudly.</summary>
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
        Gap = ItemOrder.Repaired(Gap, Kind.Value, notes);
        notes.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(this, Kind.Value));
        PartOrder = ItemOrder.Repaired(PartOrder, Kind.Value, notes);
        var rows = KitSizing.ClampRows(Rows);
        if (rows != Rows)
        {
            notes.Add($"{Kind}: {Rows} rows is outside {KitSizing.MinRows}..{KitSizing.MaxRows}; using {rows}");
            Rows = rows;
        }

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
        Shows = Shows,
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
