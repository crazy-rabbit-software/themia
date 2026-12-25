using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Storage;
using Themia.Core.Sync;

namespace Themia.App.Services;

/// <summary>[S-23824] The one Refresh: whichever widget it is asked on, every widget shown on every display reads its sources again.</summary>
internal sealed partial class AppHost
{
    /// <summary>The user's Refresh on <paramref name="asked"/> (its menu, F5 in it): that widget first, then the others.</summary>
    public void RefreshWidgets(WidgetCard asked)
    {
        ArgumentNullException.ThrowIfNull(asked);

        // Windows' location is a source too: asked again where it gave none.
        AppServices.DeviceLocation?.LookAgain();
        var cards = _windows.Where(w => w.IsAlive).SelectMany(w => w.ShownCards).Prepend(asked).Distinct();
        var round = RefreshRound.Run(
            cards.Select(card => (card, Refresh: card.OwnRefresh(asked: ReferenceEquals(card, asked)))).Where(c => c.Refresh is not null).Select(c => (c.card, c.Refresh!)).ToList(),
            (card, ex) => Log.Error("refresh", $"{card.Model.Kind} could not refresh", ex));
        foreach (var (card, done) in round)
        {
            card.ShowRefreshing(done);
        }
    }

#if DEBUG
    /// <summary>Debug checks: Windows' location said something new, as <see cref="DeviceLocationService.Changed"/> says it (<c>--check refresh</c>).</summary>
    internal void DeviceLocationChangedForCheck() => StateChanged?.Invoke(StateChange.All);
#endif
}
