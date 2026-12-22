using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2711], [S-2056]): <c>--render widget Email --state sample</c> draws the
/// sample (<see cref="ShowSampleAsync"/>). <c>accounts</c> reads two accounts, so the compose button asks
/// which; <c>empty</c> is an empty folder, which still offers compose. <c>focused</c> is the messages
/// with the second row under the keyboard, so its quick actions show ([S-1284]). <c>stale</c> is the
/// messages with the last refresh of the account failed (no network), the list held from 20 minutes
/// ago (the list with the corner glyph, WR-54); <c>offline</c> the same failure with nothing held (the problem message with
/// Retry, [S-18672]). [S-18840] The head's <c>search</c> open, <c>searching</c> with words typed, <c>searchClosed</c> typed in
/// and closed again, <c>title</c> its title being renamed, each over the sample.
/// </summary>
internal sealed partial class EmailView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "accounts", "empty", "focused", "stale", "offline", "search", "searching", "searchClosed", "title"];

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state is "search" or "searching" or "searchClosed" or "title")
        {
            // Held open without the keys: a render's cards each show their box.
            await ShowSampleAsync().ConfigureAwait(true);
            if (state == "title")
            {
                _frame.Rename();
                return;
            }

            _frame.Head.OpenSearch(state == "search" ? string.Empty : "re", takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }

            return;
        }

        await ShowStateAsync(state).ConfigureAwait(true);
    }

    private Task ShowStateAsync(string state)
    {
        if (!PreviewStates.Contains(state, StringComparer.Ordinal))
        {
            return Task.CompletedTask;
        }

        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        HoldSample(
            twoAccounts: state == "accounts",
            empty: state is "empty" or "offline",
            failed: state is "stale" or "offline");

        if (state == "focused")
        {
            _binding.List.Focus(1);
        }

        return Task.CompletedTask;
    }
}
