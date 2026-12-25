using Themia.Core.Astronomy;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22440] The day's track: what is light on the line from midnight to midnight, and now.</summary>
public sealed class SunTrackTests
{
    private static readonly TimeOnly Now = new(10, 42), Rise = new(8, 11), Set = new(16, 38), Dawn = new(7, 35), Dusk = new(17, 14);

    private static double Share(int hour, int minute = 0) => ((hour * 60) + minute) / 1440.0;

    [Fact]
    public void S22440_twilight_lies_under_daylight_and_now_is_the_one_dot()
    {
        var track = SunTrack.Of(Now, new SunHours(Rise, Set), new SunHours(Dawn, Dusk));

        Assert.Equal(
            [new FactStretch(Share(7, 35), Share(17, 14), ColourRole.Sun, Faint: true), new FactStretch(Share(8, 11), Share(16, 38), ColourRole.Sun)],
            track.Stretches);
        Assert.Equal(Share(10, 42), track.Now);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S22440_a_day_without_a_rise_or_a_set_is_all_light_or_all_dark(bool light)
    {
        // Longyearbyen at the two solstices.
        var noon = new DateTimeOffset(2026, light ? 6 : 12, 21, 12, 0, 0, TimeSpan.Zero);
        var sun = SunHours.Of(SolarPosition.TimesFor(noon, 78.2, 15.6), TimeZoneInfo.Utc);
        var twilight = SunHours.Of(SolarPosition.CivilTwilightFor(noon, 78.2, 15.6), TimeZoneInfo.Utc);
        var track = SunTrack.Of(Now, sun, twilight);

        Assert.True(sun.From is null && sun.To is null);
        Assert.Equal(light, sun.Always);
        Assert.Equal(
            light ? [new FactStretch(0, 1, ColourRole.Sun, Faint: true), new FactStretch(0, 1, ColourRole.Sun)] : Array.Empty<FactStretch>(),
            track.Stretches);
    }

    [Fact]
    public void S22440_a_polar_night_with_twilight_shows_the_twilight_alone()
        => Assert.Equal(
            [new FactStretch(Share(10), Share(13), ColourRole.Sun, Faint: true)],
            SunTrack.Of(Now, default, new SunHours(new TimeOnly(10, 0), new TimeOnly(13, 0))).Stretches);

    [Fact]
    public void S22440_a_day_with_one_end_only_reaches_midnight()
    {
        Assert.Equal([new FactStretch(Share(2), 1, ColourRole.Sun)], SunTrack.Of(Now, new SunHours(new TimeOnly(2, 0), null)).Stretches);
        Assert.Equal([new FactStretch(0, Share(23), ColourRole.Sun)], SunTrack.Of(Now, new SunHours(null, new TimeOnly(23, 0))).Stretches);
    }

    [Fact]
    public void S22440_a_set_past_midnight_and_a_rise_after_the_set_light_both_ends_of_the_line()
    {
        // A far north June, and a place read on another zone's clock.
        foreach (var (rise, set) in new[] { (new TimeOnly(2, 50), new TimeOnly(0, 20)), (new TimeOnly(16, 0), new TimeOnly(4, 30)) })
        {
            var track = SunTrack.Of(Now, new SunHours(rise, set));
            Assert.Equal(
                [new FactStretch(0, Share(set.Hour, set.Minute), ColourRole.Sun), new FactStretch(Share(rise.Hour, rise.Minute), 1, ColourRole.Sun)],
                track.Stretches);
        }
    }

    [Fact]
    public void S22440_the_line_is_the_day_of_the_clock_the_card_writes()
    {
        var times = SolarPosition.TimesFor(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero), 47.37, 8.54);
        var (here, there) = (SunHours.Of(times, TimeZoneInfo.Utc), SunHours.Of(times, TimeZoneInfo.CreateCustomTimeZone("+10", TimeSpan.FromHours(10), null, null)));
        Assert.Equal(here.From!.Value.AddHours(10), there.From!.Value);
        Assert.True(here.From < here.To && there.From > there.To);
    }
}
