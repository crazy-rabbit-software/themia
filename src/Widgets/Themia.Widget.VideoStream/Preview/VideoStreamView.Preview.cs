using Themia.App.Services.Web;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1314]): a render never opens a camera, so every state is a still. "sample" is the
/// sample (<see cref="ShowSampleAsync"/>, its hover item shown); "plain" the same stream with the pointer away (the chip
/// alone); "paused", "connecting", "dropped" and "refused" are the message's states. The address is a placeholder no render connects to.
/// </summary>
internal sealed partial class VideoStreamView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "plain", "paused", "connecting", "dropped", "refused"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        if (state == "plain")
        {
            return PlainAsync();
        }

        ShowStill(
            state == "refused" ? "ftp://camera.local/video" : PreviewAddress,
            paused: state == "paused",
            state == "dropped" ? StreamPhase.Retrying : StreamPhase.Connecting,
            reconnects: state == "dropped" ? 3 : 0);
        Render();
        return Task.CompletedTask;
    }

    /// <summary>The sample with the pointer away: the picture and its chip, the hover item hidden.</summary>
    private async Task PlainAsync()
    {
        await ShowSampleAsync().ConfigureAwait(true);
        _view.Reveal(false);
        RenderChrome();
    }
}
