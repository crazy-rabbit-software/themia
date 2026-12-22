using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2056]): <c>sample</c> is the history's sample (<see cref="ShowSampleAsync"/>);
/// <c>confirm</c> opens the clear question ([S-1500]) over the empty history a render has; nothing is
/// copied or cleared.
/// </summary>
internal sealed partial class ClipboardView : IWidgetPreviewState
{
    IReadOnlyList<string> IWidgetPreviewState.PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "confirm"];

    async Task IWidgetPreviewState.ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            await ShowSampleAsync().ConfigureAwait(true);
            return;
        }

        if (state is "search" or "searching" or "searchClosed")
        {
            // [S-13950] The head's search over the sample: open and empty, typed in, closed again; nothing takes the keys.
            await ShowSampleAsync().ConfigureAwait(true);
            _frame.Head.OpenSearch(state == "search" ? string.Empty : "the", takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }

            return;
        }

        if (state != "confirm")
        {
            return;
        }

        // Never answered: the render closes with the question open.
        _ = AskToClearAsync();

        // The flyout opens with an animation; the render draws it once it has settled.
        await Task.Delay(900).ConfigureAwait(true);
    }
}
