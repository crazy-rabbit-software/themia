using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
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
public sealed class MixerConfig : WidgetConfig, IHeaded, IAudioOutput, Themia.Sdk.Kit.IKitRows, IHasParts<MixerPart>
{
    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20025] A new card stands five apps; how many are seen is its size's alone (WR-124), never a setting.</summary>
    int Themia.Sdk.Kit.IKitRows.Rows => MixerLayout.NewRows;

    /// <summary>[S-21022] How much each item shows, as it is stored (<c>"style"</c>, the name it always had): the thin row, or the row with its app's name over its slider.</summary>
    public MixerStyle Style { get; set; } = MixerStyle.Thin;

    /// <summary>[S-21022] The lists' own words for it: Compact (the default) or Regular. A mixer has no Dense: two lines and a slider do not stand in 40.</summary>
    [JsonIgnore]
    public ItemDensity Density
    {
        get => Style == MixerStyle.Row ? ItemDensity.Regular : ItemDensity.Compact;
        set => Style = value == ItemDensity.Regular ? MixerStyle.Row : MixerStyle.Thin;
    }

    /// <summary>[S-21022] The items' arrangement: the density's.</summary>
    [JsonIgnore]
    public ItemStyle Arrangement => ItemDensities.Style(Density);

    /// <summary>[S-19760] An item's lines are its base's (the density): no Lines to choose.</summary>
    [JsonIgnore]
    bool Themia.Sdk.Kit.IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an item's lines are its density's; the menu offers no lines.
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
        if (!Enum.IsDefined(Style))
        {
            // [S-6004] A name this build does not know: a new mixer's.
            Style = MixerStyle.Thin;
            repairs.Add("mixer style is unknown; thin");
        }

        if (DeviceId is not null && string.IsNullOrWhiteSpace(DeviceId))
        {
            DeviceId = null;
            DeviceName = null;
            repairs.Add("mixer device id was blank; following the default output");
        }

        return repairs;
    }
}

/// <summary>[S-21022] How much each of the mixer's items shows, as it is stored.</summary>
[JsonConverter(typeof(StyleJsonConverter<MixerStyle>))]
public enum MixerStyle
{
    /// <summary>Compact, 30 high: the app's icon, its name, its slider and its mute on one line.</summary>
    Thin = 0,

    /// <summary>Regular, 60 high: the app's icon, its name and what it is doing over its slider, its mute.</summary>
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
