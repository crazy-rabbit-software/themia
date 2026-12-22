using Themia.App.Shell.Gallery;
using Themia.App.Widgets.Meters;
using Themia.Sdk.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> is the sample machine's reading ([S-15744], <c>--machine sample</c>, [S-1931]),
/// drawn through the widget's own code; <c>filling</c> the same with its history just begun ([S-20100]).
/// </summary>
internal sealed partial class NetworkView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates => [.. _feed.PreviewStates, Filling];

    private const string Filling = "filling";

    /// <summary>How many samples a history just begun holds.</summary>
    private const int Begun = 6;

    public Task ShowPreviewStateAsync(string state)
    {
        _feed.ShowPreviewState(state);
        Lay();
        if (state == Filling && _graph is { } graph)
        {
            var items = _feed.Source.Items(_feed.Last, ColourRole.Accent);
            var full = _feed.Graph(ColourRole.Accent);
            graph.Show(items, MeterFeed.Draw(items), [full with { Values = [.. full.Values.TakeLast(Begun)], Second = full.Second?.TakeLast(Begun).ToArray(), Added = Begun }]);
        }

        return Task.CompletedTask;
    }
}
