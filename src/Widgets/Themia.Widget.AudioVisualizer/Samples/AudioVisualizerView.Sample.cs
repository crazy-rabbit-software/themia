using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-3207] The visualizer's sample: a picture cannot capture the PC's sound and never shows what this PC plays, so it
/// draws a still, made-up spectrum (the bass high, falling unevenly towards the treble) beside the renders' one track.
/// </summary>
internal sealed partial class AudioVisualizerView : IWidgetSample
{
    /// <summary>The sample's bands, low to high.</summary>
    private static readonly float[] SampleBands =
    [
        0.72f, 0.86f, 0.94f, 0.80f, 0.70f, 0.78f, 0.84f, 0.66f, 0.56f, 0.64f, 0.70f, 0.58f,
        0.46f, 0.50f, 0.60f, 0.52f, 0.38f, 0.36f, 0.46f, 0.42f, 0.28f, 0.24f, 0.32f, 0.22f,
    ];

    public Task ShowSampleAsync()
    {
        var track = NowPlayingFeed.SampleTrack(DateTimeOffset.UtcNow);
        ShowStill(new VisualizerWords(track.Title!, track.Artist!, track.Album!), VisualizerPhase.Sounding, SampleBands);
        return Task.CompletedTask;
    }

    /// <summary>One still moment: <paramref name="words"/> beside <paramref name="bands"/>, in <paramref name="phase"/>.</summary>
    private void ShowStill(VisualizerWords? words, VisualizerPhase phase, float[] bands)
    {
        ShowAvailability(available: true);
        _words = words;
        _last = new AudioFrame(bands);
        _phase = phase;
        Lay();
    }
}
