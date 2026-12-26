using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24074]..[S-24076] The weather, a stock, a coin and a rate as desktop icons.</summary>
public sealed class DeskWebTests
{
    private static readonly DateTimeOffset Noon = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static DeskThing Zurich => DeskThings.Weather("Zürich, Zurich, Switzerland", 47.37, 8.54);

    [Theory]
    [InlineData("47.37,8.54", "47.37,8.54")]
    [InlineData("0,0", "0,0")]
    [InlineData("47.3700001, 8.54", "47.37,8.54")]
    [InlineData("91,0", "")]
    [InlineData("47", "")]
    [InlineData("NaN,8", "")]
    [InlineData("a,b", "")]
    [InlineData("1,2,3", "")]
    public void S24074_a_place_is_its_coordinates_and_anything_else_is_no_choice(string stored, string usable)
        => Assert.Equal(usable, DeskThingRules.Of(DeskThingKind.Weather).Usable(stored));

    [Fact]
    public void S24100_where_the_device_is_a_thing_holds_no_coordinates_and_is_read_at_its_position()
    {
        var here = DeskThings.WeatherHere(Locale.En);
        var rules = DeskThingRules.Of(DeskThingKind.Weather);
        Assert.Equal(("My location", DeskThings.Here), (here.Name, rules.Usable(here.Id)));
        Assert.Null(DeskThings.PlaceOf(here.Id));

        var there = DeviceLocation.At(47.3769, 8.5417);
        Assert.Equal((47.38, 8.54), DeskThings.PlaceOf(DeskThings.At(here, there).Id));
        Assert.Equal(DeskThings.Here, here.Id);
        Assert.Same(here, DeskThings.At(here, DeviceLocation.Locating));
        Assert.Equal(Zurich.Id, DeskThings.At(Zurich, DeviceLocation.At(10, 10)).Id);

        // Its icon and a widget of one place cost one request; without a position nothing is asked for.
        List<WeatherInterest> Wants(DeviceLocation device)
        {
            var interests = new InterestsBuilder(new RefreshPreferences(), TemperatureUnit.Celsius) { Device = device };
            rules.AddInterests(here, interests);
            return interests.Of<WeatherInterest>();
        }

        Assert.Equal((47.38, 8.54), Assert.Single(Wants(there)) is var want ? (want.Latitude, want.Longitude) : default);
        Assert.Empty(Wants(DeviceLocation.Denied));
    }

    [Fact]
    public void S24100_without_a_position_the_icon_says_why()
    {
        var here = DeskThings.WeatherHere(Locale.En);
        var looking = DeskThings.Unplaced(Locale.En, here, DeviceLocationState.Locating);
        Assert.Equal(DeskThingState.Reading, looking.State);
        Assert.Empty(looking.Words);

        var denied = DeskThings.Unplaced(Locale.En, here, DeviceLocationState.Denied);
        Assert.Equal(DeskThingState.Away, denied.State);
        Assert.NotEmpty(denied.Words);
        Assert.NotEqual(looking.Tip, denied.Tip);
    }

    [Fact]
    public void S24074_the_tile_is_the_sky_and_its_figure_and_the_words_say_the_sky()
    {
        Assert.Equal("Zürich", Zurich.Name);
        var face = DeskThings.Weather(Locale.En, Zurich, new(FetchStatus.Ok, SampleWeather.Reading(), null, Noon), FetchStatus.Ok, Noon);
        var sky = Assert.IsType<SkyTile>(face.Shows);
        Assert.Equal((WeatherLook.Overcast, false, "9"), (sky.Look, sky.Night, sky.Number!.Value));
        Assert.Equal(["Overcast, 9\u00B0", "9\u00B0"], face.Words.Select(w => w.Text));
        Assert.False(face.Dim);
    }

    [Fact]
    public void S24074_night_is_the_places_own_whatever_the_clock_here_says()
    {
        Assert.False(DeskThings.IsDark(Noon, 47.37, 8.54));
        Assert.True(DeskThings.IsDark(Noon, -33.87, 151.2));
        Assert.True(DeskThings.IsDark(Noon.AddHours(11), 47.37, 8.54));
        Assert.False(DeskThings.IsDark(Noon.AddHours(12), 78.2, 15.6));
        Assert.True(DeskThings.IsDark(new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero), 78.2, 15.6));
    }

    [Theory]
    [InlineData(DeskThingKind.Stock, "AAPL", "coins", "AAPL", null)]
    [InlineData(DeskThingKind.Stock, "bitcoin", "coin", "bitcoin", "coin")]
    [InlineData(DeskThingKind.Stock, "<script>", null, "", null)]
    [InlineData(DeskThingKind.Rate, "chf/eur", null, "CHF/EUR", null)]
    [InlineData(DeskThingKind.Rate, "CHF/CHF", null, "", null)]
    [InlineData(DeskThingKind.Rate, "CHF/XYZ", null, "", null)]
    public void S24075_a_stored_instrument_is_made_whole_or_is_no_choice(DeskThingKind kind, string id, string? which, string usable, string? part)
    {
        var thing = new DeskThing { Kind = kind, Id = id, Which = which };
        Assert.True(thing.Repair([]));
        Assert.Equal((usable, part), (thing.Id, thing.Which));
    }

    [Fact]
    public void S24075_a_stock_is_its_day_in_the_colour_of_its_change()
    {
        var face = DeskThings.Stock(Locale.En, DeskThings.Stock("msft", QuoteMarket.Listed, "Microsoft Corporation"), SampleQuote.Quote(rising: false), FetchStatus.Ok, SampleDay.Now);
        var graph = Assert.IsType<GraphTile>(face.Shows);
        Assert.Equal("MSFT", face.Name);
        Assert.Equal((ColourRole.Critical, true), (graph.Course.Role, graph.Reading));
        Assert.StartsWith("-", face.Words[1].Text, StringComparison.Ordinal);
        Assert.Contains("Microsoft Corporation", face.Tip);
    }

    [Fact]
    public void S24075_a_coin_is_called_by_its_name_and_opens_its_own_page()
    {
        var coin = DeskThings.Stock("Bitcoin", QuoteMarket.Crypto, "Bitcoin (BTC)");
        Assert.Equal(("bitcoin", "coin", "Bitcoin"), (coin.Id, coin.Which, coin.Name));
        Assert.Equal("https://www.coingecko.com/en/coins/bitcoin", DeskThings.Target(coin));
        Assert.False(DeskThings.Same(coin, DeskThings.Stock("bitcoin", QuoteMarket.Listed, string.Empty)));
    }

    [Fact]
    public void S24075_a_rate_that_hardly_moved_says_its_figure_alone()
    {
        var face = DeskThings.Rate(Locale.En, DeskThings.Pair("CHF", "EUR"), SampleRates.Table(), FetchStatus.Ok, SampleDay.Now);
        Assert.StartsWith("1.07", face.Words[^1].Text, StringComparison.Ordinal);
        Assert.IsType<GraphTile>(face.Shows);
    }

    [Fact]
    public void S24076_an_old_answer_is_quieter_and_none_is_said_why()
    {
        var old = DeskThings.Weather(Locale.En, Zurich, new(FetchStatus.Offline, SampleWeather.Reading(), null, Noon.AddHours(-3)), FetchStatus.Offline, Noon);
        Assert.Equal((DeskThingState.Here, true), (old.State, old.Dim));
        var none = DeskThings.Weather(Locale.En, Zurich, null, FetchStatus.Offline, Noon);
        Assert.Equal((DeskThingState.Away, "Offline"), (none.State, none.Fact));
        Assert.Equal((DeskThingState.Reading, null), (DeskThings.Weather(Locale.En, Zurich, null, FetchStatus.Loading, Noon) is var asked ? asked.State : default, asked.Fact));
        Assert.Equal(DeskThingState.Waiting, DeskThings.Weather(Locale.En, new() { Kind = DeskThingKind.Weather }, null, FetchStatus.Loading, Noon).State);
        Assert.Equal("No data", DeskThings.Stock(Locale.En, DeskThings.Stock("NOPE", QuoteMarket.Listed, string.Empty), null, FetchStatus.Empty, Noon).Fact);
    }

    [Fact]
    public void S24062_an_icon_asks_the_sync_for_what_its_widget_asks_for()
    {
        Assert.Equal(new WeatherInterest(47.37, 8.54, TemperatureUnit.Celsius, null, TimeSpan.FromMinutes(15)), DeskThings.WeatherWant(Zurich, TemperatureUnit.Celsius, TimeSpan.FromMinutes(15)));
        Assert.Equal(new QuoteInterest("AAPL", QuoteMarket.Listed, QuoteRange.Day, false, TimeSpan.FromMinutes(5)), DeskThings.QuoteWant(DeskThings.Stock("aapl", QuoteMarket.Listed, string.Empty), TimeSpan.FromMinutes(5)));
        Assert.Null(DeskThings.QuoteWant(new() { Kind = DeskThingKind.Stock }, TimeSpan.FromMinutes(5)));
    }
}
