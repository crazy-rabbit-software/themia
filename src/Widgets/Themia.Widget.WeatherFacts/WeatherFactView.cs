using Themia.Core.Links;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-13901] One weather reading at the card's place on the one card (<see cref="MetricView"/>). The reading comes from the background
/// sync through <see cref="SkyFeed{TWant, T}"/>, the same answer the reading card (<c>weatherNow</c>) draws. A reading kept through a
/// failed refresh stays and says since when ([S-7042], [S-21969]); with none the figure is "--" and why its context ([S-13902]). A card with
/// room for a sentence reads the place's hours too, one answer with every weather card there ([S-21971]). What it says is
/// <see cref="WeatherFactCards"/>'s.
/// </summary>
internal sealed partial class WeatherFactView : MetricView
{
    private readonly WeatherFactKind _fact;
    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private readonly SkyFeed<HoursInterest, WeatherHours> _hours;
    private WeatherFactConfig _config;

    /// <summary>The moment the hours are counted from: now, or the sample moment in a picture.</summary>
    private Func<DateTimeOffset> _clock = () => DateTimeOffset.Now;

    public WeatherFactView(IWidgetHost host, WeatherFactKind fact)
        : base(host, WeatherFactKinds.Of(fact))
    {
        _fact = fact;
        _config = (WeatherFactConfig)WeatherFactKinds.Of(fact).Create();
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Hours, host.Weather.Show),
            () => ReadsHours ? _config.HoursInterest(_config.TickInterval) : null,
            Render);
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.Latitude, _config.Longitude)), Day()],
            LinkTopics.HoveredPlace, LinkTopics.HoveredDate);
    }

    /// <summary>[S-24530] Of the day ahead it shows; with today, which the pointer on a reading of now does not ask about.</summary>
    private LinkTie? Day()
    {
        var ahead = _config.TakesDay ? _config.Day : 0;
        var day = LinkKeys.Day(_clock().AddDays(ahead));
        return ahead > 0 ? LinkTie.Of(LinkTopics.HoveredDate, day) : LinkTie.With(LinkTopics.HoveredDate, day);
    }

    /// <summary>How often the card is written again: a time to go counts by the minute ([S-22372]); nothing is asked for by it.</summary>
    private TimeSpan Beat => _fact is WeatherFactKind.Sunrise or WeatherFactKind.Sunset && _config.TickInterval > TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : _config.TickInterval;

    /// <summary>
    /// [S-21971] Whether the card has room for a sentence and stands on today: the hours are the present's. The pressure's least box is
    /// which way it goes ([S-22366]), so it reads them in every box.
    /// </summary>
    private bool ReadsHours => (Reach.Context || _fact == WeatherFactKind.Pressure) && (_config.Day == 0 || !_config.TakesDay) && Kind.Hours is not null;

    /// <summary>[S-730] "Refresh": the network now.</summary>
    public override IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _hours.Attach(ticker, _config.TickInterval);
        _feed.Attach(ticker, Beat);
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = Own(config);
        _hours.Cadence(_config.TickInterval);
        _feed.Cadence(Beat);
        _hours.Reload();
        _feed.Reload();
    }

    protected override void OnDetach()
    {
        _feed.Detach();
        _hours.Detach();
    }

    private void Refresh()
    {
        _feed.Refresh();
        _hours.Refresh();
    }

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
            if (!PresentFault(_feed.Status, Refresh))
            {
                Present(Unread(_feed.Status));
            }

            return;
        }

        PresentFault(FetchStatus.Ok, Refresh);
        var hours = Kind.Hours ?? MetricHours.Weather;
        var sky = new WeatherFactSky(reading, ReadsHours ? _hours.Held?.Value : null, _feed.Want?.Unit ?? RegionFormat.Current.Temperature, _clock(), TimeZoneInfo.Local, Strings.Current)
        {
            ReadAt = held.At,
            Day = _config.TakesDay ? _config.Day : 0,
            Span = hours.Of((_config as IMetricSpan)?.Span ?? 0),
            Stale = OnlineParts.Since(held),
            Place = _config.PlaceLabel,
            Spot = _config.HasLocation ? (_config.Latitude!.Value, _config.Longitude!.Value) : null,
        };
        Present(WeatherFactCards.Of(_fact, sky) ?? Unread(FetchStatus.Empty));
    }

    private FactCard Unread(FetchStatus status)
        => FactCard.Unread(WeatherFactCards.Names(_fact, Strings.Current), WeatherFactCards.Tags(_fact, Strings.Current),
            OnlineParts.Caption(status) is { Length: > 0 } why ? [why] : []) with { Where = _config.PlaceLabel };
}
