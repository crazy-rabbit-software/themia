using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Parts;
using Themia.Widget.Mixer;

namespace Themia.Core.Model;

/// <summary>
/// [S-440] Per-application volume for one output device — Windows' default unless the user chose one.
/// <para>
/// No refresh interval, unlike the original: the list follows Core Audio's own notifications, so
/// there is no poll for a setting to tune.
/// </para>
/// </summary>
public sealed class MixerConfig : WidgetConfig, IHeaded, IAudioOutput, Themia.Sdk.Kit.IKitRows, IHasParts<MixerPart>, IStyled
{
    private static readonly StyleOption[] MixerStyles =
    [
        Themia.Sdk.Bases.BaseStyles.Thin(MixerStyle.Thin),
        Themia.Sdk.Bases.BaseStyles.Row(MixerStyle.Row),
    ];

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20025] A new card stands four apps; how many are seen is its size's alone (WR-124), never a setting.</summary>
    int Themia.Sdk.Kit.IKitRows.Rows => MixerLayout.NewRows;

    /// <summary>[S-19760] Its items' base: the Thin row (the default, nearest its one-line look before) or the Row item, each app's slider in it.</summary>
    public MixerStyle Style { get; set; } = MixerStyle.Thin;

    IReadOnlyList<StyleOption> IStyled.Styles => MixerStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MixerStyle)value;
    }

    /// <summary>[S-19760] The items' arrangement: a list of row items, or of thin rows.</summary>
    [JsonIgnore]
    public Themia.Sdk.Items.ItemStyle Arrangement => Style == MixerStyle.Thin ? Themia.Sdk.Items.ItemStyle.ColumnList : Themia.Sdk.Items.ItemStyle.List;

    /// <summary>[S-19760] An item's lines are its base's (the style): no Lines to choose.</summary>
    [JsonIgnore]
    bool Themia.Sdk.Kit.IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an item's lines are its style's base; the menu offers no lines.
        }
    }

    /// <summary>
    /// [S-1221] The output device's endpoint id, or null to follow Windows' default output (and
    /// move with it when a headset is plugged in).
    /// </summary>
    public string? DeviceId { get; set; }

    /// <summary>[S-1221] The chosen device's name when it was chosen, so an unplugged one is still named.</summary>
    public string? DeviceName { get; set; }

    /// <summary>[S-442] One row per application rather than one per audio session.</summary>
    public bool GroupByApp { get; set; } = true;

    /// <summary>[S-445] Include the Windows system-sounds row.</summary>
    public bool ShowSystemSounds { get; set; }

    /// <summary>[S-445] Only the apps playing right now.</summary>
    public bool OnlyActive { get; set; }

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<MixerPart>))]
    public List<MixerPart> HiddenParts { get; set; } = [];

    public override WidgetConfig Clone() => new MixerConfig
    {
        Head = Head.Clone(),
        DeviceId = DeviceId,
        DeviceName = DeviceName,
        GroupByApp = GroupByApp,
        ShowSystemSounds = ShowSystemSounds,
        OnlyActive = OnlyActive,
        HiddenParts = [.. HiddenParts ?? []],
        Style = Style,
    };

    /// <summary>A blank id is "follow the default", stored as null so there is one way to say it.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<MixerPart, MixerParts>(this, "mixer"));
        repairs.AddRange(RollUps.Repair(this, "mixer"));
        if (DeviceId is not null && string.IsNullOrWhiteSpace(DeviceId))
        {
            DeviceId = null;
            DeviceName = null;
            repairs.Add("mixer device id was blank; following the default output");
        }

        return repairs;
    }
}

/// <summary>[S-19760] The mixer's look: its apps as a list of one base's items, each with its slider.</summary>
[JsonConverter(typeof(StyleJsonConverter<MixerStyle>))]
public enum MixerStyle
{
    /// <summary>Thin rows: the app's icon, its name, its slider and its mute on one line.</summary>
    Thin = 0,

    /// <summary>Row items: the app's icon, its name over its slider, its mute.</summary>
    Row = 1,
}

/// <summary>[S-19000] A part of the mixer's rows that can be left out.</summary>
public enum MixerPart
{
    /// <summary>[S-446] Each app's own icon rather than a generic glyph.</summary>
    Icons = 0,
}

/// <summary>[S-19001] The mixer's part table: each app's icon is content.</summary>
public sealed class MixerParts : IPartTable<MixerPart>
{
    private MixerParts()
    {
    }

    public static PartGroup Group(MixerPart part) => part switch
    {
        MixerPart.Icons => PartGroup.Content,
    };

    public static string Name(MixerPart part) => part switch
    {
        MixerPart.Icons => MixerStr.Mixer_Cfg_IconsLabel.Text(),
    };
}
