using Themia.Core.Links;
using System.Text.Json.Serialization;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.Widget.AirFacts;

public sealed class AirUvModule() : AirMetricModule("Uv")
{
    public override Microsoft.UI.Xaml.FrameworkElement CreateView(IWidgetHost host) => new AirUvView(host);
}

/// <summary>[S-22407] What the UV card remembers: a place, as every air card; it asks for the weather's answers there, the ones <c>weatherUv</c> reads.</summary>
public sealed class AirUvConfig() : AirMetricConfig("Uv"), IShowsFormats
{
    /// <summary>[S-24370] When the sun is strong and when it is up.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-20660] The weather's shared cadence, whole.</summary>
    protected override CadenceUse Use => new(HostCadences.Weather);

    /// <inheritdoc />
    public override void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    /// <summary>[S-21971] The place's weather hours, the graph's; null without a place.</summary>
    public HoursInterest? WeatherHours(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new HoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;
}

/// <summary>
/// [S-22407] The UV index at the card's place on the one card (<see cref="MetricView"/>), from the weather's reading and hours: one answer with every
/// weather card there. A reading kept through a failed refresh stays and says since when ([S-7042], [S-21969]). What it says is <see cref="AirUvRecord"/>'s.
/// </summary>
internal sealed partial class AirUvView : MetricView
{
    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private readonly SkyFeed<HoursInterest, WeatherHours> _hours;
    private AirUvConfig _config = new();
    private Func<DateTimeOffset> _clock = () => DateTimeOffset.Now;

    public AirUvView(IWidgetHost host)
        : base(host, AirKinds.Of("Uv"))
    {
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Hours, host.Weather.Show),
            () => Reach.Context ? _config.WeatherHours(_config.TickInterval) : null,
            Render);
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.Latitude, _config.Longitude))],
            LinkTopics.HoveredPlace);
    }

    /// <summary>[S-730] Refresh: the network now.</summary>
    public override IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    private void Refresh()
    {
        _feed.Refresh();
        _hours.Refresh();
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _hours.Attach(ticker, _config.TickInterval);
        _feed.Attach(ticker, _config.TickInterval);
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = Own(config);
        _hours.Cadence(_config.TickInterval);
        _feed.Cadence(_config.TickInterval);
        _hours.Reload();
        _feed.Reload();
    }

    protected override void OnDetach()
    {
        _feed.Detach();
        _hours.Detach();
    }

    /// <summary>The card's config, or a new one for one that is not its kind's.</summary>
    private static AirUvConfig Own(WidgetConfig config) => config as AirUvConfig ?? new AirUvConfig();

    private void Render()
    {
        if (_feed.Held is not { Value: { } reading } held)
        {
            // [S-18673] A real error with nothing held is the message; loading, offline and no data keep the card, "--", the reason its context.
            if (!PresentFault(_feed.Status, Refresh))
            {
                Present(Unread(OnlineParts.Caption(_feed.Status)));
            }

            return;
        }

        PresentFault(FetchStatus.Ok, Refresh);
        var record = new AirUvRecord(reading, Reach.Context ? _hours.Held?.Value : null, _clock(), TimeZoneInfo.Local)
        {
            ReadAt = held.At,
            Stale = OnlineParts.Since(held),
        };
        Present(record.Card() is { } card ? card with { Where = _config.PlaceLabel } : Unread(OnlineParts.Caption(FetchStatus.Empty)));
    }

    private Sdk.Facts.FactCard Unread(string? why) => AirRecord.Unread(AirFactKind.Uv, default, why) with { Where = _config.PlaceLabel };
}
