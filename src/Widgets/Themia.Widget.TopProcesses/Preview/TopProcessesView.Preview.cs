using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// Debug renders only: <c>sample</c> is the host's sample PC's processes (<c>--machine sample</c>, [S-1931]: the view has no
/// sample of its own); <c>unavailable</c> Windows not listing the processes, the problem message ([S-9703]); <c>focus</c> the
/// keyboard cursor on the second item; <c>many</c> a PC's worth of processes, 300, far more than a card holds, every call
/// another read ranked the other way round and named after its read ("read2-017": <c>--check list-draw</c>, [S-16639]).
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
                Hold([.. Enumerable.Range(0, 300).Select(i => new ProcessSample(
                    $"read{_reads}-{i:000}",
                    Cpu: (_reads % 2 == 0 ? i + 1 : 300 - i) / 1200.0,
                    Memory: (1 + i) * 4L * 1024 * 1024,
                    Process: new ProcessIdentity(4000 + i, 1)))]);
                break;

            default:
                break;
        }

        return Task.CompletedTask;
    }
}
