using Themia.Core.Links;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.AirQuality;

namespace Themia.App.Widgets;

/// <summary>[S-21230] The air at a place, its index among its bands, on the system widgets' card (<see cref="MeterFrameView"/>, <see cref="AirIndexFacts"/>).</summary>
internal sealed partial class AirQualityView : MeterFrameView
{
    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private AirQualityConfig _config = new();

    public AirQualityView(IWidgetHost host)
        : base(host)
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Air, host.Weather.Show),
            () => _config.Interest(),
            Render);
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.Latitude, _config.Longitude))],
            LinkTopics.HoveredPlace);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<string> Titles => AirIndexFacts.Titles(Strings.Current);

    /// <summary>[S-730] Refresh: the network now.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = Own(config);
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
    }

    private static AirQualityConfig Own(WidgetConfig config) => config as AirQualityConfig ?? new AirQualityConfig();

    private void Refresh()
    {
        _feed.Refresh();
    }

    private void Render()
    {
        var scale = AirQualityRules.Resolve(_config.Scale, _config.Latitude, _config.Longitude);
        if (_feed.Held is not { Value: { } reading } held || AirQualityRules.Index(reading, scale) is not { } index)
        {
            // [S-6734] An answer without this index is one with nothing in it.
            ShowNothing(_feed.Held is null ? _feed.Status : FetchStatus.Empty, Refresh);
            return;
        }

        Show(AirIndexFacts.Of(Strings.Current, scale, index, OnlineParts.Since(held), _config.Style == MeterStyle.Gauge), OnlineParts.Problems(held));
    }
}
