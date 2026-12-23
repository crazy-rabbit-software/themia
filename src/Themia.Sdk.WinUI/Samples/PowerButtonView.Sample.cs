using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>[S-21063] The power buttons' sample: three apps are heard, never what this PC plays.</summary>
public sealed partial class PowerButtonView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        _sessions =
        [
            new("s1", "msedge.exe", "Microsoft Edge", null, 0.6, false, true, false),
            new("s2", "spotify.exe", "Spotify", null, 0.8, false, true, false),
            new("s3", "vlc.exe", "VLC media player", null, 0.5, false, true, false),
        ];
        Heard();
        Paint();
        return Task.CompletedTask;
    }
}
