using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-21250] [S-21255]..[S-21257] The sun's card: its one look, its size, its title bar and its gauge.</summary>
public sealed class SunTests
{
    private const double Latitude = 47.37, Longitude = 8.54;

    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private static DateTimeOffset At(int month, int day, int hour, int minute = 0)
    {
        var local = new DateTime(2026, month, day, hour, minute, 0);
        return new DateTimeOffset(local, Zurich.GetUtcOffset(local));
    }

    private static MeterFacts Say(DateTimeOffset now, double latitude = Latitude, double longitude = Longitude, Locale locale = Locale.En)
        => SunFacts.Of(locale, SunSky.Of(now, latitude, longitude), Zurich);

    private static MeterLevel Gauge(MeterFacts facts) => Assert.IsType<MeterLevel>(facts.Picture);

    [Theory]
    [InlineData("arc")]
    [InlineData("dayBar")]
    [InlineData("row")]
    [InlineData("thinRow")]
    [InlineData("tile")]
    public void S21255_a_saved_look_it_no_longer_has_opens_as_the_one_it_has(string saved)
    {
        var config = (SunConfig)ConfigJson.Read("Sun", $$"""{ "kind": "sun", "style": "{{saved}}", "place": "Bern", "latitude": 46.95, "longitude": 7.45 }""");

        Assert.Equal(("Bern", 46.95), (config.Place, config.Latitude));
        Assert.IsNotAssignableFrom<IStyled>(config);
        Assert.Null(WidgetStyles.Repair(config));
    }

    [Fact]
    public void S21257_a_new_card_is_300_by_160_with_its_title_bar_and_130_without()
    {
        Assert.Equal(new Themia.Sdk.SizeDip(300, 160), SunLayout.Sizing(new SunConfig()).Natural);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), SunLayout.Sizing(new SunConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
        Assert.Empty(SunLayout.Sizing(new SunConfig()).Problems());
    }

    [Fact]
    public void S21251_by_day_the_bar_says_the_sunset_and_the_gauge_the_day_that_is_over()
    {
        var facts = Say(At(12, 23, 10, 42));
        Assert.Equal(("Sunset", "4:38", "in 5h 56m"), (facts.Title, facts.Figure.Value, facts.Detail!.Value));
        Assert.Equal((ColourRole.Sun, true), (Gauge(facts).Role!.Value, Gauge(facts).Arched));
        Assert.InRange(Gauge(facts).Share, 0.28, 0.31);
        Assert.True(Gauge(Say(At(12, 23, 15))).Share > Gauge(facts).Share);
    }

    [Fact]
    public void S21251_from_sunset_on_everything_turns_to_the_sunrise()
    {
        var evening = Say(At(12, 23, 22));
        Assert.Equal(("Sunrise", ColourRole.Moon), (evening.Title, Gauge(evening).Role!.Value));

        // One night, over midnight too.
        var early = Say(At(12, 24, 6));
        Assert.Equal(evening.Figure.Value, early.Figure.Value);
        Assert.True(Gauge(early).Share > Gauge(evening).Share);
    }

    [Fact]
    public void S21254_a_polar_day_and_night_say_their_state_and_when_it_ends()
    {
        var day = Say(At(6, 21, 12), 78.22, 15.65);
        Assert.Equal(("Sun", "Light all day", 1.0), (day.Title, day.Figure.Value, Gauge(day).Share));
        Assert.Contains("\nNext sunset August ", day.Tooltip, StringComparison.Ordinal);

        var night = Say(At(12, 21, 12), 78.22, 15.65);
        Assert.Equal(("Dark all day", 0.0), (night.Figure.Value, Gauge(night).Share));
        Assert.Contains("\nNext sunrise February ", night.Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S21254_no_day_of_the_year_and_no_latitude_is_without_words()
    {
        for (var day = 0; day < 365; day++)
        {
            foreach (var hour in new[] { 0, 7, 13, 23 })
            {
                foreach (var latitude in new[] { -90, -66.6, 0, 66.6, 69.65, 78.22, 90 })
                {
                    var facts = Say(At(1, 1, 0).AddDays(day).AddHours(hour), latitude, 18.96);
                    Assert.NotEmpty(facts.Figure.Value);
                    Assert.InRange(Gauge(facts).Share, 0, 1);
                }
            }
        }
    }

    [Fact]
    public void S21251_every_box_keeps_its_parts_apart_and_one_form_as_the_hours_run_down()
        => MeterWalk.OneForm(_ => "#", Say(At(12, 23, 8, 30)), Say(At(12, 23, 16, 30)), Say(At(6, 21, 12, 0)));

    [Fact]
    public void S21251_german_keeps_its_24_hour_clock() => Assert.Equal("16:38", Say(At(12, 23, 10, 42), locale: Locale.De).Figure.Value);
}
