using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-19750] The volume's look: its one item on a base, the slider in it on the rows.</summary>
[JsonConverter(typeof(StyleJsonConverter<VolumeStyle>))]
public enum VolumeStyle
{
    /// <summary>The thin row: the speaker, the name, the slider, the level on one line.</summary>
    Thin = 0,

    /// <summary>The row item: the speaker, the title over the slider, the level.</summary>
    Row = 1,

    /// <summary>The tile: the speaker, the level, the title, the level's bar along its foot; no slider.</summary>
    Tile = 2,
}

/// <summary>
/// The master level of one output device, and whether this tile is allowed to move it.
/// [S-2730] The tile is the slider and nothing else, so there is nothing to show or hide.
/// <para>
/// Reading is the widget's job; setting is opt-out rather than opt-in, because a volume tile you
/// cannot drag is a strange thing to put on a desktop — but a surface that sits under every other
/// window can be scrolled or clicked across by accident, so the switch exists.
/// </para>
/// <para>
/// [S-1220] No refresh interval: the tile follows Core Audio's volume notifications, so there is no
/// poll for a setting to tune.
/// </para>
/// </summary>
public sealed class VolumeConfig : WidgetConfig, IAudioOutput, IStyled, Themia.Sdk.Bases.IItemBase
{
    private static readonly StyleOption[] VolumeStyles =
    [
        Themia.Sdk.Bases.BaseStyles.Thin(VolumeStyle.Thin),
        Themia.Sdk.Bases.BaseStyles.Row(VolumeStyle.Row),
        Themia.Sdk.Bases.BaseStyles.Tile(VolumeStyle.Tile),
    ];

    /// <summary>[S-19750] Its look: the item with its slider on the Thin row (the default, nearest its one-row look before) or the Row, or the Tile.</summary>
    public VolumeStyle Style { get; set; } = VolumeStyle.Thin;

    IReadOnlyList<StyleOption> IStyled.Styles => VolumeStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (VolumeStyle)value;
    }

    /// <summary>[S-19750] The base its style draws the item on.</summary>
    [JsonIgnore]
    public Themia.Sdk.Bases.ItemBase OnBase => Style switch
    {
        VolumeStyle.Row => Themia.Sdk.Bases.ItemBase.Row,
        VolumeStyle.Tile => Themia.Sdk.Bases.ItemBase.Tile,
        _ => Themia.Sdk.Bases.ItemBase.Thin,
    };

    [JsonIgnore]
    Themia.Sdk.Bases.ItemBase Themia.Sdk.Bases.IItemBase.Base
    {
        get => OnBase;
        set => Style = value switch
        {
            Themia.Sdk.Bases.ItemBase.Row => VolumeStyle.Row,
            Themia.Sdk.Bases.ItemBase.Tile => VolumeStyle.Tile,
            _ => VolumeStyle.Thin,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    /// <summary>[S-18649] Its tile's widest value (WR-51): the level, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-1221] The output device's endpoint id, or null to follow Windows' default output.</summary>
    public string? DeviceId { get; set; }

    /// <summary>[S-1221] The chosen device's name when it was chosen, so an unplugged one is still named.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Let the slider and the mute button write back to the system mixer.</summary>
    public bool AllowControl { get; set; } = true;

    public override WidgetConfig Clone() => new VolumeConfig
    {
        DeviceId = DeviceId,
        DeviceName = DeviceName,
        AllowControl = AllowControl,
        Style = Style,
    };

    /// <summary>A blank id is "follow the default", stored as null so there is one way to say it.</summary>
    public override IReadOnlyList<string> Repair()
    {
        if (DeviceId is not null && string.IsNullOrWhiteSpace(DeviceId))
        {
            DeviceId = null;
            DeviceName = null;
            return ["volume device id was blank; following the default output"];
        }

        return [];
    }
}
