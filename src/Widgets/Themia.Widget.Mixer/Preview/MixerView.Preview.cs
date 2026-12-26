using Themia.App.Services;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the mixer's sample (<see cref="ShowSampleAsync"/>); <c>one</c>, <c>three</c>
/// and <c>six</c> that many apps playing (three at 62, 100 and 0 %; six one of them muted); <c>icons</c> the six
/// and one Windows gave neither a name nor an icon; <c>glyphs</c> three of which none has an icon; <c>empty</c> nothing playing; <c>unavailable</c> a PC with no output device ([S-1940]); never this PC's.
/// </summary>
internal sealed partial class MixerView : IWidgetPreviewState
{
    private static readonly AudioSessionInfo[] Six =
    [
        new("p1", "spotify.exe", "Spotify", "spotify", 0.62, false, true, false),
        new("p2", "msedge.exe", "Microsoft Edge", "edge", 1.0, false, true, false),
        new("p3", "discord.exe", "Discord", "discord", 0.0, false, true, false),
        new("p4", "steam.exe", "Steam", "steam", 0.62, true, true, false),
        new("p5", "teams.exe", "Microsoft Teams", "teams", 0.35, false, true, false),
        new("p6", "vlc.exe", "VLC media player", "vlc", 0.8, false, true, false),
    ];

    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "one", "three", "six", "icons", "glyphs", "empty", "unavailable"];

    public Task ShowPreviewStateAsync(string state)
    {
        _picture = SampleIcon;
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();

            case "one":
                Hold(Playing(Six[..1]));
                break;

            case "three":
                Hold(Playing(Six[..3]));
                break;

            case "six":
                Hold(Playing(Six));
                break;

            case "icons":
                Hold(Playing([.. Six, new("p7", "x.exe", "", null, 0.5, false, true, false)]));
                break;

            case "glyphs":
                Hold(Playing([.. Six[..3].Select(s => s with { Path = null })]));
                break;

            case "empty":
                Hold(Playing([]));
                break;

            case "unavailable":
                Hold(new AudioSnapshot(AudioStatus.NoDevice, null, [], [], null, AudioTarget.Default));
                break;
        }

        return Task.CompletedTask;
    }

    private static AudioSnapshot Playing(AudioSessionInfo[] sessions) => new(AudioStatus.Ready, null, sessions, [], null, AudioTarget.Default);
}
