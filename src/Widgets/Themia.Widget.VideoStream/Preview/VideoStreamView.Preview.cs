using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1314]): a render never opens a camera, so every state is a still. "sample" is the live picture, "hover" the
/// same with the buttons over it; "paused" and "dropped" keep a picture four minutes old; "connecting", "unavailable" and
/// "refused" have none. The address is a placeholder no render connects to.
/// </summary>
internal sealed partial class VideoStreamView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "hover", "paused", "dropped", "connecting", "unavailable", "refused"];

    public Task ShowPreviewStateAsync(string state)
    {
        _panel.Reveal(state == "hover");
        var before = TimeSpan.FromMinutes(4);
        return state switch
        {
            "paused" => ShowStillAsync(StreamPhase.Live, before, paused: true),
            "dropped" => ShowStillAsync(StreamPhase.Retrying, before),
            "connecting" => ShowStillAsync(StreamPhase.Connecting, null),
            "unavailable" => ShowStillAsync(StreamPhase.Retrying, null),
            "refused" => ShowStillAsync(StreamPhase.Unsupported, null),
            _ => ShowSampleAsync(),
        };
    }
}
