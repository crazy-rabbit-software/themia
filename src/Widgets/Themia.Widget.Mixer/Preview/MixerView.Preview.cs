using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the mixer's sample (<see cref="ShowSampleAsync"/>); <c>one</c>, <c>three</c>
/// and <c>six</c> that many apps playing (three at 62, 100 and 0 %; six one of them muted); <c>long</c> an app whose name outruns its row;
/// <c>icons</c> the six with made-up icons and one Windows gave no name; <c>empty</c> nothing playing; <c>unavailable</c> a PC with no output device ([S-1940]); never this PC's.
/// </summary>
internal sealed partial class MixerView : IWidgetPreviewState
{
    private static readonly AudioSessionInfo[] Six =
    [
        new("p1", "spotify.exe", "Spotify", null, 0.62, false, true, false),
        new("p2", "msedge.exe", "Microsoft Edge", null, 1.0, false, true, false),
        new("p3", "discord.exe", "Discord", null, 0.0, false, true, false),
        new("p4", "steam.exe", "Steam", null, 0.62, true, true, false),
        new("p5", "teams.exe", "Microsoft Teams", null, 0.35, false, true, false),
        new("p6", "vlc.exe", "VLC media player", null, 0.8, false, true, false),
    ];

    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "one", "three", "six", "long", "icons", "empty", "unavailable"];

    public Task ShowPreviewStateAsync(string state)
    {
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

            case "long":
                Hold(Playing([new("l1", "app.exe", "Contoso Conference Room Companion for Windows", null, 0.62, false, true, false), Six[0]]));
                break;

            case "icons":
                _picture = MadeUp;
                Hold(Playing([.. Six.Select(s => s with { Path = s.SessionKey }), new("p7", "x.exe", "", null, 0.5, false, true, false)]));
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

    /// <summary>A plain square in a colour of its own: no program's icon, and nothing of this PC is read.</summary>
    private static Border MadeUp(ItemLead lead, string? path, double side) => new()
    {
        Width = side,
        Height = side,
        CornerRadius = new CornerRadius(side / 5),
        Background = new SolidColorBrush(path switch { "p1" => Colors.SeaGreen, "p2" => Colors.SteelBlue, "p3" => Colors.SlateBlue, "p4" => Colors.DimGray, "p5" => Colors.IndianRed, _ => Colors.DarkOrange }),
    };

    private static AudioSnapshot Playing(AudioSessionInfo[] sessions) => new(AudioStatus.Ready, null, sessions, [], null, AudioTarget.Default);
}
