using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// Debug renders only: <c>sample</c> is the host's sample PC's processes (<c>--machine sample</c>, [S-1931]: the view has no
/// sample of its own); <c>unavailable</c> Windows not listing the processes, the problem message ([S-9703]); <c>focus</c> the
/// keyboard cursor on the second item; <c>many</c> a PC's worth of processes, 300, far more than a card holds, every call
/// another read ranked the other way round and named after its read ("read2-017": <c>--check list-draw</c>, [S-16639]), none with a live process id (<see cref="SampleRows"/>, [S-22186]).
/// </summary>
internal sealed partial class TopProcessesView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "unavailable", "focus", "many"];

    /// <summary>The <c>many</c> state's reads so far.</summary>
    private int _reads;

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

            case "many":
                _reads++;
                Hold(SampleRows.Many(_reads));
                break;

            default:
                break;
        }

        return Task.CompletedTask;
    }
}
