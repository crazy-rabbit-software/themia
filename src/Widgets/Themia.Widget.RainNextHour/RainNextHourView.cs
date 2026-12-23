using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.RainNextHour;

namespace Themia.App.Widgets;

/// <summary>
/// [S-5120] [S-19850] Rain in the next two hours at a place on the one card (<see cref="MetricView"/>): the nowcast read through
/// <see cref="SkyFeed{TWant, T}"/>, the sentence ("Rain in 15 min") its name, the window's total its figure, the intensity and chance its
/// context, a bar a quarter hour its graph (<see cref="RainText"/>). The sentence is read again from the held nowcast every minute, so
/// "in 30 min" counts down between fetches. A nowcast kept through a failed refresh stays and says since when; with none "--" and why; a
/// real error with nothing held is the message base (WR-44).
/// </summary>
internal sealed partial class RainNextHourView : MetricView
{
    private readonly SkyFeed<RainInterest, RainNowcast> _feed;
    private RainNextHourConfig _config = new();

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinnedNow;

    public RainNextHourView(IWidgetHost host)
        : base(host, RainKind.Kind)
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Rain, host.Weather.Show),
            () => _config.Interest(),
            Render);
    }

    /// <summary>[S-730] "Refresh": the network now.</summary>
    protected override IReadOnlyList<WidgetAction> OwnActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : [];

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = config as RainNextHourConfig ?? new RainNextHourConfig();

        // [S-5121] The sentence counts down with the clock; a minute is the finest it changes.
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = config as RainNextHourConfig ?? new RainNextHourConfig();
        _feed.Reload();
    }

    protected override void OnDetach() => _feed.Detach();

    /// <summary>[S-19850] The held nowcast as the card's record, or why there is none.</summary>
    private void Render()
    {
        if (_feed.Held is not { Value: { } cast } held)
        {
            // [S-18673] A real error with nothing held is the message; loading, offline and no data keep the card, "--", why
            // its context (WR-53).
            if (!PresentFault(_feed.Status, _feed.Refresh))
            {
                Present(MetricRules.Unread(Kind, OnlineParts.Caption(_feed.Status)));
            }

            return;
        }

        PresentFault(FetchStatus.Ok, _feed.Refresh);
        var outlook = RainRules.Outlook(cast, _pinnedNow ?? DateTimeOffset.Now);
        if (RainText.Amount(outlook) is not { } amount)
        {
            Present(MetricRules.Unread(Kind, RainText.Headline(outlook)));
            return;
        }

        Present(MetricRules.Plain(Kind, amount) with
        {
            Names = [.. new[] { RainText.Headline(outlook), RainText.TileHeadline(outlook) }.OfType<string>().Distinct()],
            Context = RainText.Detail(outlook) is { Length: > 0 } detail ? [detail] : [],
            Graph = RainText.Quarters(outlook),
            Stale = OnlineParts.Since(held),
        });
    }
}
