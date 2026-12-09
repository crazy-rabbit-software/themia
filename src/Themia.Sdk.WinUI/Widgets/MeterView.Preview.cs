#if DEBUG
using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>unavailable</c> ([S-1940]) is the kind's reading for a thing not
/// on this machine (no battery), for a kind that can be missing. A fixed reading and a full history
/// are the sample machine's (<c>--machine sample</c>, [S-1931]; [S-15744] the <c>sample</c> state, first, so every style is
/// drawn with readings), drawn by the meter's own code.
/// </summary>
public sealed partial class MeterView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates
        => ["sample", .. _part.AbsentReading is null ? [] : new[] { "unavailable" }];

    public Task ShowPreviewStateAsync(string state)
    {
        // [S-15744] "sample": the sample machine's reading and items, which the render hands the card's host for this state
        // (as --machine sample): the meter draws them through its own code, nothing of its own to set.
        if (state == "sample")
        {
            return Task.CompletedTask;
        }

        if (state == "unavailable" && _part.AbsentReading is { } absent)
        {
            // The live series and the part's own watch (the GPU's adapters) would put this machine's back.
            _watch?.Dispose();
            _watch = null;
            _part.Unwatch();
            _standIn = false;
            Present(absent);
            Lay();
        }

        return Task.CompletedTask;
    }
}
#endif
