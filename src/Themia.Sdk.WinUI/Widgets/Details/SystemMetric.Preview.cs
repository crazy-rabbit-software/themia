#if DEBUG
using Themia.Sdk.Facts;

namespace Themia.App.Widgets.Details;

/// <summary>[S-14605] A state a system metric can be rendered in.</summary>
/// <param name="State">Its name after <c>--state</c>.</param>
/// <param name="Card">What the card is given: fixture data only, made when the state is shown.</param>
public sealed record PreviewRead(string State, Func<FactCard> Card);

/// <summary>
/// Debug renders only ([S-1917], [S-14605]): lists and shows the states the family's part names (<see cref="SystemMetricPart.PreviewReads"/>).
/// Without a state the figures are the sample machine's (<c>--machine sample</c>, [S-1931]).
/// </summary>
public sealed partial class SystemMetricView
{
    protected override IReadOnlyList<string> OwnPreviewStates => [.. _part.PreviewReads.Select(r => r.State)];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        if (_part.PreviewReads.FirstOrDefault(r => r.State == state) is { } read)
        {
            // The state stays: no feed is taken up again when the card's size changes what it may show.
            _attached = false;
            _part.Detach();
            Present(read.Card());
        }

        return Task.CompletedTask;
    }
}
#endif
