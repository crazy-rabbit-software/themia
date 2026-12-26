using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1917] The mixer's sample: a fixed set of apps (five rows, one of them two sessions grouped,
/// one silent, one muted), each with a made-up icon; never this PC's.
/// </summary>
internal sealed partial class MixerView : IWidgetSample
{
    private static readonly AudioSessionInfo[] Sample =
    [
        new("s1", "spotify.exe", "Spotify", "spotify", 0.8, false, true, false),
        new("s2", "msedge.exe", "Microsoft Edge", "edge", 0.45, false, true, false),
        new("s3", "msedge.exe", "Microsoft Edge", "edge", 0.3, false, true, false),
        new("s4", "discord.exe", "Discord", "discord", 1.0, false, false, false),
        new("s5", "steam.exe", "Steam", "steam", 0.6, true, true, false),
        new("s6", "teams.exe", "Microsoft Teams", "teams", 0.7, false, true, false),
    ];

    public Task ShowSampleAsync()
    {
        _picture = SampleIcon;
        Hold(new AudioSnapshot(AudioStatus.Ready, null, Sample, [], null, AudioTarget.Default));
        return Task.CompletedTask;
    }

    /// <summary>[S-24420] A sample app's icon: its first letter on the colour the app is known by. No program's own, and nothing of this PC is read.</summary>
    private static FrameworkElement SampleIcon(ItemLead lead, string? app, double side)
    {
        if (app is null || SampleAppColours.Of(app) is not { } colour)
        {
            return AppIcon(lead, null, side);
        }

        var letter = Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary);
        letter.Text = app[..1].ToUpperInvariant();
        letter.Foreground = Family.Data(SampleAppColours.Letter);
        return new Border
        {
            Width = side,
            Height = side,
            CornerRadius = new CornerRadius(FamilyShape.Radius),
            Background = Family.Data(colour),
            Child = new Viewbox { Child = letter },
        };
    }

    /// <summary>Show <paramref name="snapshot"/> and hold it: the live feed would put this machine's sessions back.</summary>
    internal void Hold(AudioSnapshot snapshot)
    {
        _frozen = true;
        _feed.Dispose();
        _snapshot = snapshot;
        Show();
    }
}
