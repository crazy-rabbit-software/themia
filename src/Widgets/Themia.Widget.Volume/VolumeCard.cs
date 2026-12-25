using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Volume;

/// <summary>[S-21013] What a volume card shows, whatever its size.</summary>
/// <param name="Status">Whether the device could be read; null: Core Audio has not answered yet.</param>
/// <param name="Level">The device's level, 0..1.</param>
/// <param name="CanSet">Whether changes are allowed: else a bar that is only read, and no button.</param>
/// <param name="Missing">[S-1221] The name of a chosen device that is not connected.</param>
public sealed record ShownVolume(AudioStatus? Status, double Level, bool Muted, bool CanSet, string Missing = "");

/// <summary>[S-21013] The volume in words and as a level: the title bar says how loud, the body is the mute button and the bar. Pure.</summary>
public static class VolumeCard
{
    /// <summary>
    /// [S-21016] What the card says where there is no level to set (null: there is one, or no answer yet): the message base's, its reason a ladder of
    /// wordings, the mixer's own.
    /// </summary>
    public static ItemListState? State(ShownVolume shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        static ItemListState Says(StatusKind kind, string sentence, VolumeStr shorter)
            => new(kind, sentence) { Shorter = [shorter.Text()], Nameless = true };

        return shown.Status switch
        {
            null or AudioStatus.Ready => null,
            AudioStatus.NoDevice => Says(StatusKind.Empty, VolumeStr.WidgetsC_Volume_NoDevice.Text(), VolumeStr.Volume_NoOutput),
            AudioStatus.DeviceMissing => Says(StatusKind.Empty, VolumeStr.WidgetsC_Volume_NotConnected.Format(("device", shown.Missing)), VolumeStr.Volume_NotConnected),
            _ => Says(StatusKind.Problem, VolumeStr.WidgetsC_Volume_Unavailable.Text(), VolumeStr.Volume_NotAvailable),
        };
    }

    /// <summary>[S-21013] The card of a level there is, of one not answered yet, or the reason there is none.</summary>
    public static LevelTold Told(ShownVolume shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var (pending, percent) = (shown.Status is null, VolumeRules.Percent(shown.Level));
        var muted = Str.WidgetsB_Mixer_Detail_Muted.Text();
        return new LevelTold(
            pending ? LevelTold.Unknown : shown.Muted ? muted : Formatting.Percent(percent / 100.0),
            [Formatting.Percent(1), muted],
            pending ? 0 : percent / 100.0,
            Quiet: shown.Muted,
            Drags: shown.CanSet && !pending)
        {
            Button = !shown.CanSet ? null
                : pending ? (Glyphs.Volume3, Str.Mixer_Mute.Text())
                : (AudioLook.OutputGlyph(shown.Level, shown.Muted), (shown.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text()),
            Absent = State(shown),
        };
    }
}
