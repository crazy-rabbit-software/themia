using Themia.App.Shell.Gallery;

using Themia.App.Widgets;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>Debug renders only ([S-1917]): the screen-time widgets' one sample history (<see cref="SampleScreenTime"/>; <c>sample</c> is <see cref="ShowSampleAsync"/>) and its linked states.</summary>
internal sealed partial class ScreenTimeAppsView : IWidgetPreviewState
{
    /// <summary>The sample history's states; <c>empty</c> and <c>off</c>: the message base ([S-18670]).</summary>
    public IReadOnlyList<string> PreviewStates => [.. SampleScreenTime.States, "empty", "off"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        _feed.Use(state == "off" ? null : new SampleScreenTime(state));
        ScreenTimePreviewStates.Apply(_links, state);
        Render();
        return Task.CompletedTask;
    }
}
