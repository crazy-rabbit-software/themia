using Themia.Core.Links;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.RainNextHour;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21200] Will I get wet if I go now, on the system widgets' card (<see cref="MeterFrameView"/>), from the nowcast (<see cref="RainFacts"/>). It is
/// read again from the held one every minute, so "in 30m" counts down between fetches.
/// </summary>
internal sealed partial class RainNextHourView : MeterFrameView
{
    private readonly SkyFeed<RainInterest, RainNowcast> _feed;
    private RainNextHourConfig _config = new();

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    public RainNextHourView(IWidgetHost host)
        : base(host)
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Rain, host.Weather.Show),
            () => _config.Interest(),
            Render);
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.Latitude, _config.Longitude)), LinkTie.With(LinkTopics.HoveredDate, LinkKeys.Day(_pinned ?? DateTimeOffset.Now))],
            LinkTopics.HoveredPlace, LinkTopics.HoveredDate);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<string> Titles => RainFacts.Titles(Strings.Current);

    /// <inheritdoc />
    public override CardOpen? Opens => RainNextHourModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-730] "Refresh": the network now.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = (RainNextHourConfig)config;

        // [S-5121] The sentence counts down with the clock; a minute is the finest it changes.
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (RainNextHourConfig)config;
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
    }

    private void Refresh()
    {
        _feed.Refresh();
    }

    private void Render()
    {
        if (_feed.Held is not { Value: { } cast } held)
        {
            ShowNothing(_feed.Status, Refresh);
            return;
        }

        var outlook = RainRules.Outlook(cast, _pinned ?? DateTimeOffset.Now);
        if (outlook.Headline == RainHeadline.Outdated)
        {
            ShowNothing(RainNextHourStr.Online_Rain_Outdated.Text());
            return;
        }

        Show(RainFacts.Of(Strings.Current, outlook, OnlineParts.Since(held)), OnlineParts.Problems(held));
    }
}
