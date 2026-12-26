using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24077] A thing told by the shared web sync: the answer its widget draws, followed the one way every widget of the family follows its own
/// (<see cref="SkyFeed{TWant,T}"/>), so an icon and a widget of one place cost one request. A picture of an icon asks for nothing and shows the sample day's.
/// </summary>
internal abstract class LiveWeb<TWant, T>(IWidgetHost host) : LiveThing(host)
    where TWant : class
    where T : class
{
    private SkyFeed<TWant, T>? _feed;

    protected Fetched<T>? Held => _feed?.Held;

    protected FetchStatus Status => _feed?.Status ?? FetchStatus.Loading;

    /// <summary>How often the face is drawn again without an answer: a sky turns to night, an old answer says so.</summary>
    protected virtual TimeSpan Often => TimeSpan.FromMinutes(5);

    protected abstract SkyFeedSource<TWant, T> Source();

    protected abstract TWant? Want();

    protected abstract DeskThingFace Drawn(Locale locale);

    protected override void Begin(Ticker ticker)
    {
        if (Host.IsPreview || !Thing.Chosen)
        {
            return;
        }

        _feed = new SkyFeed<TWant, T>(Source, Want, Changed);
        _feed.Attach(ticker, Often);
        _feed.Reload();
    }

    /// <summary>What it asks for is another now.</summary>
    protected void Reload() => _feed?.Reload();

    public override DeskThingFace Face(Locale locale) => Host.IsPreview ? DeskThings.SampleWeb(locale, Thing) : Drawn(locale);

    public override IReadOnlyList<FileCommand> Commands => _feed is null ? [] : [FileCommand.Refresh];

    public override void Run(FileCommand command)
    {
        if (command == FileCommand.Refresh)
        {
            _feed?.Refresh();
            return;
        }

        base.Run(command);
    }

    public override void Dispose()
    {
        _feed?.Detach();
        _feed = null;
        base.Dispose();
    }
}

/// <summary>[S-24074] The weather at a place, [S-24100] or where the device is: read at its position, followed as it moves.</summary>
internal sealed class LiveWeather(IWidgetHost host) : LiveWeb<WeatherInterest, CurrentWeather>(host)
{
    protected override SkyFeedSource<WeatherInterest, CurrentWeather> Source()
        => new(h => Host.Weather.Updated += h, h => Host.Weather.Updated -= h, Host.Weather.Key, Host.Weather.Reading, Host.Weather.Show);

    protected override WeatherInterest? Want() => DeskThings.WeatherWant(There, RegionFormat.Current.Temperature, UpdateCadence.Interval(HostCadences.Weather));

    private bool IsHere => DeskThings.IsHere(Thing);

    /// <summary>The thing at the place it is read at.</summary>
    private DeskThing There => DeskThings.At(Thing, Host.Place.Now);

    private DeviceLocationState? Waits => DevicePlaces.Waits(IsHere, Host.Place.Now);

    protected override void Begin(Ticker ticker)
    {
        base.Begin(ticker);
        if (!Host.IsPreview && IsHere)
        {
            Host.Place.Changed += Moved;
        }
    }

    private void Moved()
    {
        Reload();
        Changed();
    }

    protected override DeskThingFace Drawn(Locale locale)
        => Waits is { } waits ? DeskThings.Unplaced(locale, Thing, waits) : DeskThings.Weather(locale, There, Held, Status, DateTimeOffset.Now);

    public override void Run(FileCommand command)
    {
        if (command == FileCommand.Refresh && Waits is not null)
        {
            Host.Place.LookAgain();
            return;
        }

        base.Run(command);
    }

    /// <summary>[S-24100] Where the device is: its forecast, or what helps while Windows gives no position. Any other place opens as an icon's target does.</summary>
    public override bool Open()
    {
        if (!IsHere)
        {
            return false;
        }

        if (Host.IsPreview)
        {
            return true;
        }

        switch (Waits)
        {
            case null:
                if (Host.Launcher.Open(DeskThings.Target(There)) is var outcome && outcome != LaunchOutcome.Opened)
                {
                    Log.Warn("desktop-icon", $"the forecast where the device is did not open ({outcome})");
                }

                break;
            case DeviceLocationState.Denied:
                Host.Place.OpenSettings();
                break;
            default:
                Host.Place.LookAgain();
                break;
        }

        return true;
    }

    public override void Dispose()
    {
        Host.Place.Changed -= Moved;
        base.Dispose();
    }
}

/// <summary>[S-24075] A stock or a coin.</summary>
internal sealed class LiveStock(IWidgetHost host) : LiveWeb<QuoteInterest, TickerQuote>(host)
{
    protected override SkyFeedSource<QuoteInterest, TickerQuote> Source()
        => new(h => Host.Quotes.Updated += h, h => Host.Quotes.Updated -= h, Host.Quotes.Key, Host.Quotes.Quote, Host.Quotes.Show);

    protected override QuoteInterest? Want() => DeskThings.QuoteWant(Thing, UpdateCadence.Interval(HostCadences.Markets));

    protected override DeskThingFace Drawn(Locale locale) => DeskThings.Stock(locale, Thing, Held, Status, DateTimeOffset.Now);
}

/// <summary>[S-24075] An exchange rate, off the one table every pair is read from.</summary>
internal sealed class LiveRate(IWidgetHost host) : LiveWeb<RatesInterest, RateTable>(host)
{
    protected override SkyFeedSource<RatesInterest, RateTable> Source() => SkyFeeds.Rates(Host.Rates);

    protected override RatesInterest? Want() => new(OnlineCadence.Rates);

    protected override DeskThingFace Drawn(Locale locale) => DeskThings.Rate(locale, Thing, Held, Status, DateTimeOffset.Now);
}
