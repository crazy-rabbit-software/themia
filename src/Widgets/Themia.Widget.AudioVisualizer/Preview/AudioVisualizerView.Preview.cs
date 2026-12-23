using Themia.Core.Localization;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-3207]): "sample" is the sample's still moment (<see cref="ShowSampleAsync"/>), "notrack" sound no
/// player names, "graph" the graph alone, "sunk" the first seconds of silence, "quiet" silence, "unavailable" no output to listen to.
/// </summary>
internal sealed partial class AudioVisualizerView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "notrack", "graph", "sunk", "quiet", "unavailable"];

    public async Task ShowPreviewStateAsync(string state)
    {
        await ShowSampleAsync().ConfigureAwait(true);
        switch (state)
        {
            case "notrack":
                ShowStill(new VisualizerWords(Str.WidgetsB_Mixer_Detail_Playing.Text(), "Speakers", string.Empty), VisualizerPhase.Sounding, SampleBands);
                break;
            case "graph":
                ShowStill(null, VisualizerPhase.Sounding, SampleBands);
                break;
            case "sunk":
                ShowStill(_words, VisualizerPhase.Sounding, []);
                break;
            case "quiet":
                ShowStill(null, VisualizerPhase.Quiet, []);
                break;
            case "unavailable":
                ShowAvailability(available: false);
                break;
        }
    }
}
