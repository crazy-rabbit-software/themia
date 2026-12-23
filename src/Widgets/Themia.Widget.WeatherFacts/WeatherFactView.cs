using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-13901] One weather reading at the card's place on the one card (<see cref="MetricView"/>). The reading comes from the background
/// sync through <see cref="SkyFeed{TWant, T}"/>, the same answer the reading card (<c>weatherNow</c>) draws. A reading kept through a
/// failed refresh stays and says since when ([S-7042], [S-21969]); with none the figure is "--" and why its context ([S-13902]).
/// </summary>
internal sealed partial class WeatherFactView : MetricView
{
    private readonly WeatherFactKind _fact;
    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private WeatherFactConfig _config;

    public WeatherFactView(IWidgetHost host, WeatherFactKind fact)
        : base(host, WeatherFactKinds.Of(fact))
    {
        _fact = fact;
        _config = (WeatherFactConfig)WeatherFactKinds.Of(fact).Create();
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
    }

    /// <summary>[S-730] "Refresh": the network now.</summary>
    protected override IReadOnlyList<WidgetAction> OwnActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : [];

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _feed.Attach(ticker, _config.TickInterval);
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = Own(config);
        _feed.Cadence(_config.TickInterval);
        _feed.Reload();
    }

    protected override void OnDetach() => _feed.Detach();

    /// <summary>The card's config, or its kind's default for one that is not (never another fact's).</summary>
    private WeatherFactConfig Own(WidgetConfig config)
        => config is WeatherFactConfig own && own.Fact == _fact ? own : (WeatherFactConfig)WeatherFactKinds.Of(_fact).Create();

    /// <summary>The reading on the card, or why there is none.</summary>
    private void Render()
    {
        if (_feed.Held is not { Value: { } reading } held)
        {
            // [S-13902] [S-18673] A real error with nothing held is the message; loading, offline and no data keep the card, "--",
            // the reason its context.
            if (!PresentFault(_feed.Status, _feed.Refresh))
            {
                Present(MetricRules.Unread(Kind, OnlineParts.Caption(_feed.Status)));
            }

            return;
        }

        PresentFault(FetchStatus.Ok, _feed.Refresh);

        // [S-15513] A day from today: that day's reading and its name.
        var day = _config.TakesDay ? _config.Day : 0;
        var locale = Strings.Current;
        var value = WeatherFactRules.Value(locale, _fact, reading, _feed.Want?.Unit ?? RegionFormat.Current.Temperature, day);
        Present(MetricRules.Plain(Kind, value, WeatherFactRules.DayRowName(locale, _fact, reading, day)) with { Stale = OnlineParts.Since(held) });
    }
}
