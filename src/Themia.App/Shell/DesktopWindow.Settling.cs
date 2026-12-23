using System.Diagnostics;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;

namespace Themia.App.Shell;

/// <summary>
/// [S-20904] A gesture on a display that shows its view scaled is drawn where its widgets will stand once it has landed: beside the
/// pointer's cell where no place in the view's design shows on it. The search for that (<see cref="Settling"/>) scales the whole
/// view a few times, more than a frame has on a crowded desk: it runs off the UI thread, a step waits for it a moment alone, and the
/// widgets stand at the pointer's cell until it is over, then where it found. The drop stores what it found, at its end if it
/// is not there yet. Moves, resizes, the arrow keys and the ghost of a placement all ask here.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>How long a step waits for the search it began, in milliseconds: a desk of a few widgets is done in it, so nothing is drawn twice.</summary>
    private const double SettleWaitMs = 4;

    /// <summary>The search a step began and has not drawn the outcome of.</summary>
    private Settling? _settling;

    /// <summary>[S-20904] Where the widgets of <paramref name="places"/> will stand, let go there now; null: there. The fences take the icons they would.</summary>
    private SettledPlaces? Settle(IReadOnlyDictionary<string, FracRect> places) => Settle(places, _host.FencePreview(this, places, null, null));

    private SettledPlaces? Settle(IReadOnlyDictionary<string, FracRect> places, FencePreview? fences)
    {
        var settled = _host.Settle(this, places, fences);
        if (settled is not null)
        {
            Work(settled.Search);
        }

        return settled;
    }

    /// <summary>The search under way, with a moment's wait for it; where that is not enough the gesture is drawn again at its end (<see cref="Restand"/>).</summary>
    private void Work(Settling search)
    {
        if (search.Done || ReferenceEquals(_settling, search))
        {
            return;
        }

        _settling = search;
        _ = WorkAsync(search);
        for (var from = Stopwatch.GetTimestamp(); !search.Done && Stopwatch.GetElapsedTime(from).TotalMilliseconds < SettleWaitMs;)
        {
            Thread.Yield();
        }

        if (search.Done)
        {
            _settling = null;
        }
    }

    private async Task WorkAsync(Settling search)
    {
        try
        {
            await Task.Run(search.Run).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "where a gesture lands could not be worked out: it is shown at the pointer", ex);
            return;
        }

        if (!_closed && search.Done && ReferenceEquals(_settling, search))
        {
            _settling = null;
            Restand();
        }
    }

    /// <summary>The gesture held now drawn again, its pointer where it was.</summary>
    private void Restand()
    {
        if (_move is { Moved: true } move)
        {
            var away = move.Leaving || move.OverPage;
            RestandMove();
            SyncFrame();
            ShowLanding(move, away);
        }
        else if (_blockResize is { Stepped: true } block)
        {
            StandBlock(block);
        }
        else if (_sizing is { } sizing)
        {
            StandSizing(sizing.Card, sizing.Rect);
        }
        else if (_nudged.Count > 0)
        {
            StandNudged();
            JoinCards();
        }

        // Apart from the others: a move held here may be aimed at another display, whose ghost this is.
        if (_aimed is { } aimed)
        {
            _ = Aim(aimed.Payload, aimed.X, aimed.Y); // ignore: drawn
        }
    }
}
