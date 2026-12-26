using System.Globalization;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;

namespace Themia.Sdk.Devices;

/// <summary>[S-24074] [S-24075] The weather at a place, a stock, a coin and an exchange rate as desktop icons: by what each is known, what it asks the shared sync for and what it shows of the answer.</summary>
public static partial class DeskThings
{
    /// <summary>[S-24075] What <see cref="DeskThing.Which"/> of a stock's icon says of a coin.</summary>
    public const string Coin = "coin";

    /// <summary>The coldest a tile's figure makes room for.</summary>
    private const string WidestDegrees = "-88";

    // ---- the weather ---------------------------------------------------------------------------------

    /// <summary>[S-24074] The weather at a place: known by its coordinates, called by the first part of the name the search gave it.</summary>
    public static DeskThing Weather(string place, double latitude, double longitude)
    {
        ArgumentNullException.ThrowIfNull(place);
        return new() { Kind = DeskThingKind.Weather, Id = PlaceId(latitude, longitude), Name = DeviceRules.DisplayName(place.Split(',', 2)[0]) };
    }

    /// <summary>[S-24100] What the id of a weather icon says that stands where the device is: never its coordinates ([S-2853]).</summary>
    public const string Here = "here";

    /// <summary>[S-24100] The weather where the device is.</summary>
    public static DeskThing WeatherHere(Locale locale) => new() { Kind = DeskThingKind.Weather, Id = Here, Name = Strings.Get(locale, Str.Shell_Place_MyLocation) };

    /// <summary>[S-24100] Whether <paramref name="thing"/> stands where the device is.</summary>
    public static bool IsHere(DeskThing? thing) => thing is { Kind: DeskThingKind.Weather, Id: Here };

    /// <summary>[S-24100] <paramref name="thing"/> as it is read: one where the device is, at its position; any other, and while there is none, itself.</summary>
    public static DeskThing At(DeskThing thing, DeviceLocation device)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (!IsHere(thing) || !device.IsLocated)
        {
            return thing;
        }

        var there = thing.Clone();
        there.Id = PlaceId(device.Latitude, device.Longitude);
        return there;
    }

    /// <summary>[S-24100] The face of the weather where the device is while Windows gives no position: still looked for, or why there is none.</summary>
    public static DeskThingFace Unplaced(Locale locale, DeskThing thing, DeviceLocationState waits)
    {
        ArgumentNullException.ThrowIfNull(thing);
        string[] tip = [DevicePlaces.Sentence(locale, waits)];
        var picture = new DeskThingPicture(Glyphs.Weather);
        return waits == DeviceLocationState.Locating
            ? new(DeskThingState.Reading, thing.Name, picture, [], tip)
            : new(DeskThingState.Away, thing.Name, picture, Wordings(null, [.. DevicePlaces.Shorter(locale, waits)]), tip);
    }

    /// <summary>A place's id: its coordinates to some ten metres; empty for none on Earth.</summary>
    public static string PlaceId(double latitude, double longitude)
    {
        static string Said(double at) => Math.Round(at, 4).ToString("0.####", CultureInfo.InvariantCulture);
        return WebInput.AreCoordinates(latitude, longitude) ? $"{Said(latitude)},{Said(longitude)}" : string.Empty;
    }

    /// <summary>The coordinates <paramref name="id"/> names; null where it names none.</summary>
    public static (double Latitude, double Longitude)? PlaceOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Split(',') is [var north, var east]
            && double.TryParse(north, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            && double.TryParse(east, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
            && WebInput.AreCoordinates(latitude, longitude) ? (latitude, longitude) : null;
    }

    /// <summary>What the sync keeps for the weather's icon: the reading its widget asks for at the same place.</summary>
    public static WeatherInterest? WeatherWant(DeskThing thing, TemperatureUnit unit, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return PlaceOf(thing.Id) is { } place ? new WeatherInterest(place.Latitude, place.Longitude, unit, null, interval) : null;
    }

    /// <summary>[S-24074] The face of a place's weather: its sky and the temperature, in words the sky as well.</summary>
    public static DeskThingFace Weather(Locale locale, DeskThing thing, Fetched<CurrentWeather>? held, FetchStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (held?.Value is not { Temperature: { } degrees } reading || !double.IsFinite(degrees))
        {
            return Unanswered(locale, thing, Glyphs.Weather, held is null ? status : FetchStatus.Empty);
        }

        var night = PlaceOf(thing.Id) is { } place && IsDark(now, place.Latitude, place.Longitude);
        var look = WeatherReport.Look(reading.Code);
        var (sky, figure) = (WeatherReport.Describe(locale, reading.Code), WeatherReport.Degrees(degrees));
        var glyph = WeatherGlyph.Of(look, night);
        List<string> tip = [$"{sky}, {figure}"];
        if (WeatherReport.HighLow(locale, reading.Today?.High, reading.Today?.Low) is { Length: > 0 } day)
        {
            tip.Add(day);
        }

        return Answered(locale, held, new(DeskThingState.Here, thing.Name, new DeskThingPicture(glyph), [new($"{sky}, {figure}"), new(figure, WidestDegrees + "\u00B0")], tip,
            Shows: new SkyTile(glyph, look, night) { Number = new TileNumber(figure.TrimEnd('\u00B0'), "\u00B0", WidestDegrees), Reading = true }), now);
    }

    /// <summary>Whether the sun is down at a place: by the sun, so a place far away is right without its time zone.</summary>
    public static bool IsDark(DateTimeOffset now, double latitude, double longitude)
    {
        var sun = SolarPosition.TimesFor(now, latitude, longitude);
        return sun.Polar == PolarState.Night || (sun is { Sunrise: { } rise, Sunset: { } set } && (now < rise || now >= set));
    }

    // ---- the markets ---------------------------------------------------------------------------------

    /// <summary>[S-24075] A stock's icon, called by its symbol, or a coin's, called by its name ("Bitcoin" of "Bitcoin (BTC)").</summary>
    public static DeskThing Stock(string symbol, QuoteMarket market, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var coin = market == QuoteMarket.Crypto;
        var id = WebInput.IsPlausibleSymbol(symbol) ? WebInput.NormaliseSymbol(symbol, coin) : string.Empty;
        var called = coin && name.Length > 0 ? name.LastIndexOf(" (", StringComparison.Ordinal) is > 0 and var at ? name[..at] : name : id.ToUpperInvariant();
        return new() { Kind = DeskThingKind.Stock, Id = id, Which = coin && id.Length > 0 ? Coin : null, Name = id.Length > 0 ? DeviceRules.DisplayName(called) : string.Empty };
    }

    /// <summary>Which service quotes a stock's icon.</summary>
    public static QuoteMarket MarketOf(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Which == Coin ? QuoteMarket.Crypto : QuoteMarket.Listed;
    }

    /// <summary>What the sync keeps for a stock's icon: its day, as a stock widget of one day asks for it.</summary>
    public static QuoteInterest? QuoteWant(DeskThing thing, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Chosen && WebInput.IsPlausibleSymbol(thing.Id)
            ? new QuoteInterest(WebInput.NormaliseSymbol(thing.Id, thing.Which == Coin), MarketOf(thing), QuoteRange.Day, PrePost: false, interval) : null;
    }

    /// <summary>[S-24075] The face of a stock or a coin: its day from edge to edge in the colour of its change, the price and the change its answer.</summary>
    public static DeskThingFace Stock(Locale locale, DeskThing thing, Fetched<TickerQuote>? held, FetchStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (held?.Value is not { Price: { } price } quote || !double.IsFinite(price))
        {
            return Unanswered(locale, thing, Glyphs.Stocks, held is null ? status : FetchStatus.Empty);
        }

        var said = MarketQuote.Price(locale, price, quote.PriceHint);
        List<string> tip = [$"{said} {quote.Currency.Trim()}".TrimEnd()];
        if (quote.Name.Trim() is { Length: > 0 } full && !string.Equals(full, thing.Name, StringComparison.OrdinalIgnoreCase))
        {
            tip.Insert(0, full);
        }

        return Answered(locale, held, Priced(locale, thing, Glyphs.Stocks, said, quote.ChangePercent, [.. quote.Bars.Select(b => b.Close)], tip), now);
    }

    /// <summary>[S-24075] One currency in another.</summary>
    public static DeskThing Pair(string basis, string quote)
        => PairId(basis, quote) is { Length: > 0 } id ? new() { Kind = DeskThingKind.Rate, Id = id, Name = id } : new() { Kind = DeskThingKind.Rate };

    /// <summary>A pair's id; empty where a code is none the ECB publishes, or both are one.</summary>
    public static string PairId(string? basis, string? quote)
        => ExchangeRules.Normalise(basis) is { } one && ExchangeRules.Normalise(quote) is { } other && one != other ? $"{one}/{other}" : string.Empty;

    /// <summary>The pair <paramref name="id"/> names; null where it names none.</summary>
    public static (string Base, string Quote)? PairOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Split('/') is [var basis, var quote] && PairId(basis, quote).Length > 0 ? (ExchangeRules.Normalise(basis)!, ExchangeRules.Normalise(quote)!) : null;
    }

    /// <summary>Under this a rate has not moved in its ninety days, as its widget says ([S-21109]).</summary>
    private const double RateMoves = 0.1;

    /// <summary>[S-24075] The face of a rate: its ninety days, what one buys and the change over them.</summary>
    public static DeskThingFace Rate(Locale locale, DeskThing thing, Fetched<RateTable>? held, FetchStatus status, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (PairOf(thing.Id) is not { } pair || held?.Value is not { } table || ExchangeRules.Cross(table, pair.Base, pair.Quote) is not { } rate)
        {
            return Unanswered(locale, thing, Glyphs.CurrencyExchange, held is null ? status : FetchStatus.Empty);
        }

        var said = ExchangeRules.Format(locale, rate.Rate);
        var change = rate.History.Count > 1 && MarketQuote.PercentChange(rate.History[^1], rate.History[0]) is { } over && Math.Abs(over) >= RateMoves ? over : (double?)null;
        return Answered(locale, held, Priced(locale, thing, Glyphs.CurrencyExchange, said, change, rate.History,
            [$"1 {pair.Base} = {said} {pair.Quote}", LocaleFormat.Date(locale, rate.Date, DateStyle.Long)], figureFirst: true), now);
    }

    private static DeskThingFace Priced(Locale locale, DeskThing thing, string glyph, string price, double? change, IReadOnlyList<double> course, IReadOnlyList<string> tip, bool figureFirst = false)
    {
        // Rounded as it is written: a change that reads 0.00 is none.
        var moved = change is { } c && double.IsFinite(c) ? Math.Round(c, 2, MidpointRounding.AwayFromZero) : (double?)null;
        var percent = moved is { } m ? MarketQuote.ChangePercent(locale, m) : null;
        var role = moved switch { > 0 => ColourRole.Gain, < 0 => ColourRole.Critical, _ => ColourRole.Accent };
        return new(DeskThingState.Here, thing.Name, new DeskThingPicture(glyph),
            percent is null ? [new(price)] : [new($"{price}  {percent}"), .. figureFirst ? [new DeskThingWord(price)] : (DeskThingWord[])[new(percent), new(price)]],
            percent is null ? tip : [.. tip, percent],
            Shows: course.Count > 1 ? new GraphTile(glyph, new ItemGraph(course, Scale: ItemGraphScale.Values, Role: role)) { Reading = true } : null);
    }

    // ---- an answer that is old, or none ---------------------------------------------------------------

    /// <summary>[S-24076] <paramref name="face"/> as its answer is: one the last sync could not renew is quieter, and its tip says since when and why.</summary>
    private static DeskThingFace Answered<T>(Locale locale, Fetched<T> held, DeskThingFace face, DateTimeOffset now)
        where T : class
        => KitFreshness.Lines(locale, [new KitOutcome(null, held.Status, null, held.At)], now) is { Count: > 0 } old ? face with { Dim = true, Tip = [.. face.Tip, .. old] } : face;

    /// <summary>[S-24076] No answer: nothing is claimed while it is on its way, else the picture is faded and the words say why.</summary>
    private static DeskThingFace Unanswered(Locale locale, DeskThing thing, string glyph, FetchStatus status)
    {
        var picture = new DeskThingPicture(glyph);
        if (!thing.Chosen)
        {
            return new(DeskThingState.Waiting, thing.Name, picture, [], []);
        }

        return status is FetchStatus.Loading or FetchStatus.Ok
            ? new(DeskThingState.Reading, thing.Name, picture, [], [])
            : new(DeskThingState.Away, thing.Name, picture, Wordings(null, [.. status == FetchStatus.Empty ? [] : FetchState.Shorter(locale, status), Strings.Get(locale, Str.Desktop_Thing_NoData)]), [FetchState.Message(locale, status)]);
    }

    /// <summary>[S-24074] [S-24075] What Add icon shows of a kind whose thing is chosen later, and of one that is there: the sample day's, so the page asks no service.</summary>
    public static DeskThingFace SampleWeb(Locale locale, DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        var now = SampleDay.Now;
        var shown = thing.Kind switch
        {
            DeskThingKind.Weather => Weather(locale, Weather(SamplePlace.Name, SamplePlace.Latitude, SamplePlace.Longitude), new(FetchStatus.Ok, SampleWeather.Reading(), null, now), FetchStatus.Ok, now),
            DeskThingKind.Stock => Stock(locale, Stock("MSFT", QuoteMarket.Listed, string.Empty), SampleQuote.Quote(rising: true), FetchStatus.Ok, now),
            DeskThingKind.Rate => Rate(locale, Pair("CHF", "EUR"), SampleRates.Table(), FetchStatus.Ok, now),
            _ => throw new ArgumentOutOfRangeException(nameof(thing), thing.Kind, "no sample of this kind"),
        };
        return shown with { Name = Called(locale, thing) };
    }
}
