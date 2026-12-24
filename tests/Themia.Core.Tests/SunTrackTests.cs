using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22440] The day's track: what is light on the line from midnight to midnight, now, the own moment and the words.</summary>
public sealed class SunTrackTests
{
    private static readonly TimeOnly Now = new(10, 42), Rise = new(8, 11), Set = new(16, 38), Dawn = new(7, 35), Dusk = new(17, 14), Noon = new(12, 24);

    private static double Share(int hour, int minute = 0) => ((hour * 60) + minute) / 1440.0;

    private static FactTrack Winter((TimeOnly, string)? own = null) => SunTrack.Of(Locale.En, Now, new SunHours(Rise, Set), new SunHours(Dawn, Dusk), Noon, own);

    /// <summary>A name under the track is always the same words: its room is its own width.</summary>
    private static double Room(string name) => FactPlans.Measure(name, FamilyType.Caption);

    [Fact]
    public void S22440_twilight_lies_under_daylight_and_now_is_the_one_dot()
    {
        var track = Winter((Set, "Sunset"));

        Assert.Equal(
            [new FactStretch(Share(7, 35), Share(17, 14), ColourRole.TextDisabled), new FactStretch(Share(8, 11), Share(16, 38), ColourRole.TextTertiary)],
            track.Stretches);
        Assert.Equal(Share(10, 42), track.Now);
        Assert.Equal(new FactStop(Share(16, 38), "Sunset"), track.Own);

        var drawn = FactPictures.Lay(track, 12, 52, 276, ColourRole.Accent, FactPlans.Measure, Room);
        var dot = Assert.Single(drawn.OfType<FactShape>(), s => s.Role == ColourRole.Accent);
        Assert.Equal(12 + (Share(10, 42) * 276), dot.Box.X + (dot.Box.Width / 2), 1.0);
    }

    [Fact]
    public void S22440_the_own_moment_is_named_once_and_the_rest_the_more_telling_first()
    {
        Assert.Equal(["Sunrise", "Midnight", "Midnight", "Noon"], Winter((Set, "Sunset")).Labels.Select(l => l.Label));
        Assert.Equal(["Sunrise", "Sunset", "Midnight", "Midnight"], Winter((Noon, "Solar noon")).Labels.Select(l => l.Label));
        Assert.Equal(["Sunrise", "Sunset", "Midnight", "Midnight", "Noon"], Winter((Dusk, "Dusk")).Labels.Select(l => l.Label));

        // A length has no moment of its own: no mark, only names.
        var length = Winter();
        Assert.Null(length.Own);
        Assert.Equal(["Rise", "Set", "Midnight", "Midnight", "Noon"], length.Labels.Select(l => l.Label));

        // Both ends stand on a tile: one alone would read as the day's only one.
        var words = FactPictures.Lay(length, 0, 0, 96, ColourRole.Accent, FactPlans.Measure, Room).OfType<FactText>().Select(t => t.Text).ToList();
        Assert.Contains("Rise", words);
        Assert.Contains("Set", words);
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
        var track = SunTrack.Of(Locale.En, Now, sun, twilight, Noon);

        Assert.True(sun.From is null && sun.To is null);
        Assert.Equal(light, sun.Always);
        Assert.Equal(
            light ? [new FactStretch(0, 1, ColourRole.TextDisabled), new FactStretch(0, 1, ColourRole.TextTertiary)] : Array.Empty<FactStretch>(),
            track.Stretches);
        Assert.Null(track.Own);
        Assert.Equal(["Midnight", "Midnight", "Noon"], track.Labels.Select(l => l.Label));
    }

    [Fact]
    public void S22440_a_polar_night_with_twilight_shows_the_twilight_alone()
        => Assert.Equal(
            [new FactStretch(Share(10), Share(13), ColourRole.TextDisabled)],
            SunTrack.Of(Locale.En, Now, default, new SunHours(new TimeOnly(10, 0), new TimeOnly(13, 0))).Stretches);

    [Fact]
    public void S22440_a_day_with_one_end_only_reaches_midnight()
    {
        Assert.Equal([new FactStretch(Share(2), 1, ColourRole.TextTertiary)], SunTrack.Of(Locale.En, Now, new SunHours(new TimeOnly(2, 0), null)).Stretches);
        Assert.Equal([new FactStretch(0, Share(23), ColourRole.TextTertiary)], SunTrack.Of(Locale.En, Now, new SunHours(null, new TimeOnly(23, 0))).Stretches);
    }

    [Fact]
    public void S22440_a_set_past_midnight_and_a_rise_after_the_set_light_both_ends_of_the_line()
    {
        // A far north June, and a place read on another zone's clock.
        foreach (var (rise, set) in new[] { (new TimeOnly(2, 50), new TimeOnly(0, 20)), (new TimeOnly(16, 0), new TimeOnly(4, 30)) })
        {
            var track = SunTrack.Of(Locale.En, Now, new SunHours(rise, set));
            Assert.Equal(
                [new FactStretch(0, Share(set.Hour, set.Minute), ColourRole.TextTertiary), new FactStretch(Share(rise.Hour, rise.Minute), 1, ColourRole.TextTertiary)],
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

    [Fact]
    public void S22440_the_words_hold_no_time_so_a_12_and_a_24_hour_clock_draw_the_same()
    {
        var german = SunTrack.Of(Locale.De, Now, new SunHours(Rise, Set), new SunHours(Dawn, Dusk), Noon);
        Assert.All(german.Labels, l => Assert.DoesNotContain(l.Label, char.IsDigit));
        Assert.Equal(Winter().Labels.Select(l => l.At), german.Labels.Select(l => l.At));
    }

    [Fact]
    public void S22440_no_two_words_touch_at_any_width_and_the_own_one_always_stands()
    {
        for (var width = 100.0; width <= 800; width += 10)
        {
            foreach (var own in new[] { (Set, "Sunset"), (Noon, "Solar noon"), (Dawn, "Dawn"), (new TimeOnly(0, 5), "Dusk"), (new TimeOnly(23, 58), "Dusk") })
            {
                var words = FactPictures.Lay(Winter(own), 0, 0, width, ColourRole.Accent, FactPlans.Measure, Room).OfType<FactText>().OrderBy(t => t.Box.X).ToList();
                Assert.Contains(words, t => t.Text == own.Item2 && t.Runs[0].Role == ColourRole.TextPrimary);
                Assert.All(words, t => Assert.True(t.Box.X >= 0 && t.Box.X + t.Box.Width <= width));
                for (var i = 1; i < words.Count; i++)
                {
                    Assert.True(words[i].Box.X - (words[i - 1].Box.X + words[i - 1].Box.Width) >= 6, $"{own.Item2} at {width}: {words[i - 1].Text}, {words[i].Text}");
                }
            }
        }
    }
}
