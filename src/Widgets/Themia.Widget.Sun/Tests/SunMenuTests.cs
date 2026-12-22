using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-3107] The Sun's options on its page, the sky's shared location search among them ([S-3101]).</summary>
public sealed class SunMenuTests
{
    private int _saves;

    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(SunConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        SunMenu.Lines(lines, config);
        return lines;
    }

    private SettingsSearch Location(SunConfig config) => Assert.Single(Build(config).Lines, l => l.Search is not null).Search!;

    private static SettingsLine Fixed(SettingsSearch search, string text) => Assert.Single(search.Fixed, f => f.Text == text);

    [Fact]
    public void S3107_nothing_stands_under_style()
    {
        Assert.Empty(Build(new SunConfig { Style = SunStyle.Arc }).StyleLines);
        Assert.Empty(Build(new SunConfig { Style = SunStyle.DayBar }).StyleLines);
    }

    [Fact]
    public void S3107_the_first_level_is_appearance_then_use_my_location_and_the_location_search()
    {
        var lines = Build(new SunConfig());

        Assert.True(lines.Lines[0].IsSeparator);
        Assert.Equal(Str.Shell_Place_UseDevice.Text(), lines.Lines[1].Text);
        var location = Assert.Single(lines.Lines, l => l.Search is not null);
        Assert.Equal(Str.Shell_Place_Location.Text(), location.Text);
        Assert.NotNull(location.Search);
        Assert.Equal(
            [Str.Shell_Place_Clear.Text(), Str.SunMoon_Latitude_Label.Text(), Str.SunMoon_Longitude_Label.Text()],
            location.Search!.Fixed.Select(f => f.Text));
    }

    [Fact]
    public void S3107_the_line_names_the_place_its_coordinates_or_nothing()
    {
        Assert.Equal("Zürich", Location(new SunConfig { Place = "Zürich, Zurich, Switzerland" }).Value);
        Assert.Equal("-33.8688, 151.2093", Location(new SunConfig { Latitude = -33.8688, Longitude = 151.2093, Place = "" }).Value);

        var cleared = new SunConfig();
        cleared.ClearLocation();
        var search = Location(cleared);
        Assert.Null(search.Value);
        Assert.True(Fixed(search, Str.Shell_Place_Clear.Text()).Disabled);
        Assert.Equal(Str.SettingsPages_Why_PlaceFirst.Text(), Fixed(search, Str.Shell_Place_Clear.Text()).Why);

        // [S-20394] Half a pair of coordinates is no place: they come back with one.
        Assert.DoesNotContain(search.Fixed, f => f.Text == Str.SunMoon_Latitude_Label.Text());
        Assert.DoesNotContain(search.Fixed, f => f.Text == Str.SunMoon_Longitude_Label.Text());
    }

    [Fact]
    public void S3107_clear_forgets_the_place_and_saves()
    {
        var config = new SunConfig();
        Fixed(Location(config), Str.Shell_Place_Clear.Text()).Action!();

        Assert.False(config.HasLocation);
        Assert.Equal(string.Empty, config.Place);
        Assert.Equal(1, _saves);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("NaN")]
    [InlineData("")]
    public void S3107_a_latitude_that_is_not_a_number_moves_nobody(string typed)
    {
        var config = new SunConfig();
        _asked = Typed.Ask(Fixed(Location(config), Str.SunMoon_Latitude_Label.Text()));

        var ask = Assert.IsType<WidgetTextAsk>(_asked);
        Assert.NotNull(ask.Refuse(typed));
        ask.Done(typed);
        Assert.Equal(SkyPlaceConfig.DefaultLatitude, config.Latitude);
        Assert.Equal(0, _saves);
    }

    [Fact]
    public void S3107_the_coordinates_are_numbers_with_their_range()
    {
        var search = Location(new SunConfig());
        var latitude = Assert.IsType<SettingsSlider>(Fixed(search, Str.SunMoon_Latitude_Label.Text()));
        var longitude = Assert.IsType<SettingsSlider>(Fixed(search, Str.SunMoon_Longitude_Label.Text()));

        Assert.Equal((-90, 90, false), (latitude.Min, latitude.Max, latitude.Free));
        Assert.Equal((-180, 180, false), (longitude.Min, longitude.Max, longitude.Free));

        var config = new SunConfig();
        Typed.Ask(Fixed(Location(config), Str.SunMoon_Latitude_Label.Text())).Done("47.3769");
        Assert.Equal(47.3769, config.Latitude);
    }

    [Fact]
    public void S3107_a_typed_longitude_moves_the_observer_and_the_same_one_saves_nothing()
    {
        var config = new SunConfig();
        _asked = Typed.Ask(Fixed(Location(config), Str.SunMoon_Longitude_Label.Text()));
        var ask = Assert.IsType<WidgetTextAsk>(_asked);

        Assert.Equal("8.54°", ask.Initial);
        Assert.Null(ask.Refuse("-179.5"));
        ask.Done("8.54");
        Assert.Equal(0, _saves);

        ask.Done(" -179.5 ");
        Assert.Equal(-179.5, config.Longitude);
        Assert.Equal(1, _saves);
    }

    [Theory]
    [InlineData("")]
    [InlineData("z")]
    [InlineData("42")]
    public async Task S3107_nothing_typed_one_letter_or_no_letter_asks_no_geocoder(string typed)
    {
        var answer = await Location(new SunConfig()).Find(typed, CancellationToken.None);

        Assert.Empty(answer.Lines);
    }
}
