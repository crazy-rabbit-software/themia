using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the sample machine's reading ([S-15744], <c>--machine sample</c>, [S-1931]),
/// drawn through the widget's own code.
/// </summary>
internal sealed partial class NetworkView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates => _feed.PreviewStates;

    public Task ShowPreviewStateAsync(string state)
    {
        _feed.ShowPreviewState(state);
        Lay();
        return Task.CompletedTask;
    }
}
