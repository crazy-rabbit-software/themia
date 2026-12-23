using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Widget.VideoStream;

namespace Themia.Core.Model;

/// <summary>[S-1312] [S-19000] A part of the stream's chrome that can be left out.</summary>
public enum VideoStreamPart
{
    /// <summary>
    /// On pointer-over, a strip with the stream's state and age and Pause, Rotate and Refresh with the resolution and frame
    /// rate, at every size. Shown on a new card: it is invisible until the pointer is on the picture.
    /// </summary>
    Controls = 0,

    /// <summary>
    /// A persistent status chip (LIVE, reconnecting, "every 10 s", the transport) at every size. Left out on a new card: the
    /// original was the picture and nothing else.
    /// </summary>
    Status = 1,
}

/// <summary>[S-19001] The stream's part table: its hover controls and its status chip.</summary>
public sealed class VideoStreamParts : IPartTable<VideoStreamPart>
{
    private VideoStreamParts()
    {
    }

    public static PartGroup Group(VideoStreamPart part) => part switch
    {
        VideoStreamPart.Controls => PartGroup.Controls,
        VideoStreamPart.Status => PartGroup.Details,
    };

    public static string Name(VideoStreamPart part) => part switch
    {
        VideoStreamPart.Controls => VideoStreamStr.WidgetsC_VideoStream_Settings_Hover_Label.Text(),
        VideoStreamPart.Status => VideoStreamStr.WidgetsC_VideoStream_Settings_Chip_Label.Text(),
    };

    public static bool StartsHidden(VideoStreamPart part) => part == VideoStreamPart.Status;
}

/// <summary>
/// A live camera picture: an MJPEG stream, a snapshot endpoint polled on an interval, or a video
/// stream Windows can play itself.
/// <para>
/// The address comes from a text box and from the hand-editable state file and is handed to a
/// socket, so it is checked by <see cref="WebInput.Url"/> on every read — see
/// <see cref="ResolvedUrl"/>. Nothing else in the widget re-checks the scheme.
/// </para>
/// </summary>
public sealed class VideoStreamConfig : WidgetConfig, ISetupRule, IHasParts<VideoStreamPart>
{
    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => ResolvedUrl.Problem == WebUrlProblem.Empty;

    /// <summary>[S-1862] The Set up row's sentence.</summary>
    string? ISetupRule.SetupSentence => VideoStreamStr.VideoStream_Setup.Text();

    /// <summary>The stream address, exactly as typed. Never repaired; never normalised, because cameras route on the query.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>[S-466] [S-20878] How the picture fills the card: a new one's fills it, cropped where its shape is not the stream's.</summary>
    public StreamFit Fit { get; set; } = StreamFit.Cover;

    public StreamRotation Rotation { get; set; } = StreamRotation.None;

    /// <summary>[S-469] Stopped by the user. Persisted, so a parked camera stays parked across restarts.</summary>
    public bool Paused { get; set; }

    /// <summary>[S-470] 0 holds the stream open; anything else grabs one frame that often and hangs up.</summary>
    public int RefreshSeconds { get; set; }

    /// <summary>[S-1312] [S-19000] The parts left out: a new card leaves out its status chip.</summary>
    [JsonConverter(typeof(PartsJsonConverter<VideoStreamPart>))]
    public List<VideoStreamPart> HiddenParts { get; set; } = PartRules.Initial<VideoStreamPart, VideoStreamParts>();

    /// <summary>[S-11208] [S-14500] The picture's shape a new card and its least take; Free takes none.</summary>
    public StreamAspect Aspect { get; set; } = StreamAspect.Wide;

    [JsonIgnore]
    public StreamAspect EffectiveAspect => Enum.IsDefined(Aspect) ? Aspect : StreamAspect.Wide;

    /// <summary>The checked address, or why it was refused. Read on every use, never cached.</summary>
    [JsonIgnore]
    public WebUrlResult ResolvedUrl => WebInput.Url(Url);

    [JsonIgnore]
    public int EffectiveRefreshSeconds => VideoStreamRules.ClampRefreshSeconds(RefreshSeconds);

    /// <summary>A rotation the file names but the enum does not is read as no rotation, never as 45 degrees.</summary>
    [JsonIgnore]
    public StreamRotation EffectiveRotation => Enum.IsDefined(Rotation) ? Rotation : StreamRotation.None;

    [JsonIgnore]
    public StreamFit EffectiveFit => Enum.IsDefined(Fit) ? Fit : StreamFit.Contain;

    /// <summary>[S-19006] The parts repaired; nothing else here is repaired (the address is never touched, the rest read through their Effective values).</summary>
    public override IReadOnlyList<string> Repair() => PartRules.Repair<VideoStreamPart, VideoStreamParts>(this, "video stream");

    public override WidgetConfig Clone() => new VideoStreamConfig
    {
        Url = Url,
        Fit = Fit,
        Rotation = Rotation,
        Paused = Paused,
        RefreshSeconds = RefreshSeconds,
        HiddenParts = [.. HiddenParts ?? []],
        Aspect = Aspect,
    };
}
