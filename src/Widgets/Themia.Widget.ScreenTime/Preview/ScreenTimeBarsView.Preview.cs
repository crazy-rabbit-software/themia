using Themia.App.Shell.Gallery;
using Themia.App.Widgets;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// Debug renders only ([S-1917]): the screen-time widgets' one sample history (<see cref="SampleScreenTime"/>; <c>sample</c>
/// is <see cref="ShowSampleAsync"/>) and its linked states (<c>hovered</c>, <c>selected</c>: the sample app's days in place of
/// the totals, [S-3333]); [S-15774] <c>empty</c> (a recording with nothing in the window) and <c>off</c> (no recording at all):
/// the chart kept, why in its caption.
/// </summary>
internal sealed partial class ScreenTimeBarsView : IWidgetPreviewState
{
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
