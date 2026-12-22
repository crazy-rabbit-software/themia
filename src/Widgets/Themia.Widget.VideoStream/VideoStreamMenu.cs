using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.VideoStream;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-473] The camera stream's options, all on its page ([S-3719]): its parts' cards first ([S-19003]: the hover
/// controls, the status chip), Appearance ([S-3723]), the address and how often it is read; after a divider how the
/// picture fills and turns; then a note on what the right-click menu does. It has
/// no settings page.
/// </summary>
internal static class VideoStreamMenu
{
    /// <summary>What an address looks like, in the box that asks for one.</summary>
    private const string Example = "http://192.168.1.50:8080/?action=stream";

    /// <summary>[S-20397] The intervals offered, in seconds: live, then ever further apart. One between two stands at the last it reaches.</summary>
    internal static readonly int[] Intervals = [VideoStreamRules.LiveRefreshSeconds, 1, 2, 5, 10, 30, 60, 120, VideoStreamRules.MaxRefreshSeconds];

    public static void Lines(WidgetMenuLines menu, VideoStreamConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // [S-1312] [S-19003] Its parts: the hover controls and the status chip, each at every size.
        PartLines.Add<VideoStreamPart, VideoStreamParts>(menu, config);

        var lines = menu.Lines;
        lines.Add(WidgetMenuLines.SetsUp(AddressLine(menu, config)));

        // [S-20397] Zero keeps the stream live; otherwise one frame per interval: how the address is read.
        lines.Add(menu.Steps(Glyphs.Timer, Str.Common_Refresh.Text(), [.. Intervals.Select(seconds => (seconds, Interval(seconds)))],
            config.EffectiveRefreshSeconds, value => config.RefreshSeconds = value));

        // [S-466] Whole picture, fill and crop, or stretch.
        lines.Add(SettingsLine.Separator);
        lines.Add(menu.Choice(Glyphs.Fit, VideoStreamStr.WidgetsC_VideoStream_Settings_Fit_Label.Text(),
            [(StreamFit.Contain, VideoStreamStr.WidgetsC_VideoStream_Settings_Fit_Whole.Text()), (StreamFit.Cover, VideoStreamStr.WidgetsC_VideoStream_Settings_Fit_Crop.Text()), (StreamFit.Stretch, VideoStreamStr.VideoStream_FitStretch.Text())],
            config.EffectiveFit, value => config.Fit = value));

        // [S-468] [S-20397] For a camera mounted sideways or upside down.
        lines.Add(menu.Steps(Glyphs.Rotate, VideoStreamStr.VideoStream_RotationLabel.Text(),
            [(StreamRotation.None, "0°"), (StreamRotation.Quarter, "90°"), (StreamRotation.Half, "180°"), (StreamRotation.ThreeQuarter, "270°")],
            config.EffectiveRotation, value => config.Rotation = value));

        // [S-11208] The shape the card keeps; its height follows its width.
        lines.Add(menu.Choice(Glyphs.FullScreen, VideoStreamStr.VideoStream_Aspect.Text(),
            [(StreamAspect.Wide, "16:9"), (StreamAspect.Standard, "4:3"), (StreamAspect.Square, "1:1"), (StreamAspect.Free, VideoStreamStr.VideoStream_AspectFree.Text())],
            config.EffectiveAspect, value => config.Aspect = value));

        lines.Add(SettingsLine.Separator);
        lines.Add(WidgetMenuLines.Note(VideoStreamStr.WidgetsC_VideoStream_Settings_Note.Text()));
    }

    /// <summary>
    /// [S-473] [S-467] The address, typed in place in its box ([S-2332]).
    /// It is the trust boundary (what is typed is what the widget connects to), so it is checked by
    /// <see cref="WebInput"/> as it is typed and a refusal says why, never repaired into one that
    /// works. Empty clears it: the widget waits for setup again.
    /// </summary>
    private static SettingsLine AddressLine(WidgetMenuLines menu, VideoStreamConfig config)
    {
        return menu.Path(Glyphs.Link, VideoStreamStr.WidgetsC_VideoStream_Settings_Address_Label.Text(), config.Url,
            typed => config.Url = typed.Trim(), Example, AddressRefusal);
    }

    /// <summary>[S-467] Why a typed address cannot be used, or null when it can (empty: none).</summary>
    internal static string? AddressRefusal(string typed)
    {
        var text = (typed ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        var checkedUrl = WebInput.Url(text);
        if (checkedUrl.IsValid)
        {
            return null;
        }

        return checkedUrl.Problem == WebUrlProblem.UnsupportedScheme
            ? VideoStreamStr.WidgetsC_VideoStream_Settings_OnlyHttp.Text()
            : WebInput.Explain(checkedUrl.Problem);
    }

    /// <summary>"Live" for zero, else the interval with its unit ("10 s", "5 min").</summary>
    private static string Interval(int seconds)
        => seconds == VideoStreamRules.LiveRefreshSeconds ? VideoStreamStr.VideoStream_Menu_Live.Text() : DurationEntry.Format(seconds, DurationUnit.Seconds);
}
