using Themia.App.Services;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>[S-11850] [S-1917] The volume's sample: a made-up device at 62 %, a second one, and the mixer's apps, never this PC's.</summary>
internal sealed partial class VolumeView : IWidgetSample
{
    private static readonly AudioDevice[] SampleOutputs = [new("sample", "Speakers"), new("sample2", "Surface Headphones 2")];

    private static readonly AudioSessionInfo[] SampleApps =
    [
        new("s1", "spotify.exe", "Spotify", null, 0.8, false, true, false),
        new("s2", "msedge.exe", "Microsoft Edge", null, 0.45, false, true, false),
        new("s4", "discord.exe", "Discord", null, 1.0, false, false, false),
        new("s5", "steam.exe", "Steam", null, 0.6, true, true, false),
        new("s6", "teams.exe", "Microsoft Teams", null, 0.7, false, true, false),
    ];

    public Task ShowSampleAsync()
    {
        HoldSnapshot(Sample(0.62));
        return Task.CompletedTask;
    }

    /// <summary>The sample's device at <paramref name="level"/> with its first <paramref name="outputs"/> outputs and first <paramref name="apps"/> apps.</summary>
    private static AudioSnapshot Sample(double level, bool muted = false, int outputs = 2, int apps = 5)
        => new(AudioStatus.Ready, new AudioLevel("sample", "Speakers", level, muted), SampleApps[..apps], SampleOutputs[..outputs], "sample", AudioTarget.Default);

    /// <summary>Show <paramref name="snapshot"/> and let go of the live feed, which would put this machine's device back.</summary>
    private void HoldSnapshot(AudioSnapshot snapshot)
    {
        _frozen = true;
        _feed.Dispose();
        _snapshot = snapshot;
        Lay();
    }
}
