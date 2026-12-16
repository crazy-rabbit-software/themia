namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): the quote shown is the rotation's of the day, so a render pins one: <c>sample</c> the
/// quote's sample (<see cref="ShowSampleAsync"/>), <c>tree</c> the longest bundled one (the plant-a-tree proverb), so the
/// face compares across runs and days; the text base adds <c>long</c> ([S-14936]: the sample six times over, cut at its lines).
/// </summary>
internal sealed partial class QuoteView
{
    /// <summary>The bundled quote the <c>tree</c> state pins: the longest of the sixteen.</summary>
    private const int TreeQuote = 13;

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "tree"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        if (state == "tree")
        {
            _pinned = TreeQuote;
            Render();
        }

        return Task.CompletedTask;
    }
}
