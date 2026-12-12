using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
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
public sealed class MixerConfig : WidgetConfig, IAudioOutput, Themia.Sdk.Kit.IKitLocalConfig, Themia.Sdk.Kit.IKitRows, IHasParts<MixerPart>
{
    /// <summary>[S-11309] How many rows it shows, 1 to 12; a new one 4. More apps scroll inside them.</summary>
    public int Rows { get; set; } = MixerLayout.DefaultRows;

    /// <summary>[S-11309] One line a row (the app's name) or two (its detail under it); a new one one.</summary>
    public int Lines { get; set; } = 1;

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

    /// <summary>[S-446] The app's icon as the row's lead while it is on; what it is doing on the second line where Lines gives two.</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitShow Shows => Themia.Sdk.Kit.KitShow.Subtitle | (PartRules.Shows(this, MixerPart.Icons) ? Themia.Sdk.Kit.KitShow.Lead : Themia.Sdk.Kit.KitShow.None);

    public override WidgetConfig Clone() => new MixerConfig
    {
        DeviceId = DeviceId,
        DeviceName = DeviceName,
        GroupByApp = GroupByApp,
        ShowSystemSounds = ShowSystemSounds,
        OnlyActive = OnlyActive,
        HiddenParts = [.. HiddenParts ?? []],
        Rows = Rows,
        Lines = Lines,
    };

    /// <summary>A blank id is "follow the default", stored as null so there is one way to say it.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<MixerPart, MixerParts>(this, "mixer"));
        if (Rows != MixerLayout.ClampRows(Rows) || Lines is < 1 or > 2)
        {
            repairs.Add($"mixer rows {Rows} or lines {Lines} out of range");
            Rows = MixerLayout.ClampRows(Rows);
            Lines = Math.Clamp(Lines, 1, 2);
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
