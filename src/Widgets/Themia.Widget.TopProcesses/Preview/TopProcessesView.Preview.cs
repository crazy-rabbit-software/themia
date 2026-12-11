using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// Debug renders only: <c>sample</c> is the host's sample PC's processes (<c>--machine sample</c>, [S-1931]: the view has no
/// sample of its own); <c>unavailable</c> Windows not listing the processes, the problem message ([S-9703]); <c>focus</c> the
/// keyboard cursor on the second item.
/// </summary>
internal sealed partial class TopProcessesView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "unavailable", "focus"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "unavailable":
                _shown = [];
                Hold(null);
                break;

            case "focus":
                HandleKey(WidgetKey.Down);
                HandleKey(WidgetKey.Down);
                break;

            default:
                break;
        }

        return Task.CompletedTask;
    }
}
