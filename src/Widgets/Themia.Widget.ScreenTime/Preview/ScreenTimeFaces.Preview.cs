using Themia.App.Shell.Gallery;
using Themia.App.Widgets;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// Debug renders only ([S-1917]): [S-17410] every face's states (the sample history's, <c>empty</c>, <c>off</c>); the face
/// shown draws a state it knows, its sample one it does not.
/// </summary>
internal sealed partial class ScreenTimeFaces : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates => [.. SampleScreenTime.States, "empty", "off"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (_face is not IWidgetPreviewState face)
        {
            return ShowSampleAsync();
        }

        return face.ShowPreviewStateAsync(face.PreviewStates.Contains(state) ? state : "sample");
    }
}
