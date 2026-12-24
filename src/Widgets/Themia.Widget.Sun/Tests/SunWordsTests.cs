using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Sun.Tests;

/// <summary>[S-21250]..[S-21254] What the sun card says at a moment: by day, at night, at the event itself, where nothing rises.</summary>
public sealed class SunWordsTests
{
    private const double Latitude = 47.37, Longitude = 8.54;

    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private static DateTimeOffset At(int month, int day, int hour, int minute = 0, int year = 2026)
    {
        var local = new DateTime(year, month, day, hour, minute, 0);
        return new DateTimeOffset(local, Zurich.GetUtcOffset(local));
    }

    private static (SunSky Sky, SunWords Words) Say(DateTimeOffset now, double latitude = Latitude, double longitude = Longitude, Locale locale = Locale.En)
    {
        var sky = SunSky.Of(now, latitude, longitude, Zurich);
        return (sky, SunWords.Of(locale, sky, Zurich));
    }

    [Fact]
    public void S21251_by_day_the_card_counts_to_the_sunset()
    {
        var (sky, words) = Say(At(12, 23, 10, 42));

        Assert.True(sky.Light);
        Assert.Equal("Sunset in 5h 56m", words.Answer[0]);
        Assert.Equal(["Sunset in", "Sunset"], words.Pair.Names);
        Assert.Equal(["5h 56m", "5h"], words.Pair.Values);
        Assert.Equal(("5h", " left"), words.Tag);
        Assert.Equal("5h", words.Dot);
        Assert.Equal(["Sunset", "4:38", "5h 56m"], words.Stack);
        Assert.Equal(["Sunset in", "Sunset", "Set"], words.Tile.Over);
        Assert.Equal(("5h 56m", "4:38 PM"), (words.Tile.Figure, words.Tile.Under));
        Assert.Equal(["Sunset 4:38 PM", "Sunset 4:38", "Set 4:38", "Set"], words.TwoLines.Over);
        Assert.Equal("4:38 PM", words.Figure.Value);
        Assert.StartsWith("Rose 8:1", words.Figure.Under, StringComparison.Ordinal);

        // Two days after the solstice the day is seconds longer: nothing worth a word.
        Assert.Equal("8h 27m of daylight today", words.Line[0]);
        Assert.Equal("4:38 PM, 8h 27m of light", words.LineWithTime[0]);
    }

    [Fact]
    public void S21251_from_sunset_on_everything_turns_to_the_sunrise()
    {
        var (sky, words) = Say(At(12, 23, 22, 59));

        Assert.False(sky.Light);
        Assert.StartsWith("Sunrise in 9h 1", words.Answer[0], StringComparison.Ordinal);
        Assert.Equal(("9h", " dark"), words.Tag);
        Assert.Equal("Set 4:38 PM", words.Figure.Under);
        Assert.Equal("8h 27m of daylight tomorrow", words.Line[0]);
        Assert.Equal(["First light", "Sunset, Jan 23", "Sun at noon", "Sunset, Feb 23", "Sunset, Mar 23"], words.Facts(1)[0].Select(f => f.Name));

        // After midnight the sunrise is today's.
        Assert.Equal("8h 27m of daylight today", Say(At(12, 24, 2)).Words.Line[0]);
    }

    [Fact]
    public void S21251_a_span_rounds_down_and_the_last_minute_is_never_none()
    {
        var set = SunSky.Of(At(12, 23, 12), Latitude, Longitude, Zurich).Next!.Value.At;

        Assert.Equal("Sunset in 59m", Say(set.AddMinutes(-59.9)).Words.Answer[0]);
        Assert.Equal("59", Say(set.AddMinutes(-59.9)).Words.Dot);
        Assert.Equal("59m", Say(set.AddMinutes(-59.9)).Words.Tag.Value);
        Assert.Equal("Sunset in 1h", Say(set.AddMinutes(-60.5)).Words.Answer[0]);
        Assert.Equal("Sunset in <1m", Say(set.AddSeconds(-20)).Words.Answer[0]);

        // At the moment itself the sunset is over.
        Assert.StartsWith("Sunrise in 15h", Say(set).Words.Answer[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21251_a_day_a_minute_longer_or_shorter_says_so()
    {
        Assert.EndsWith(" of daylight today, 3m more than yesterday", Say(At(3, 20, 10)).Words.Line[0], StringComparison.Ordinal);
        Assert.EndsWith(" of daylight today, 3m less than yesterday", Say(At(9, 23, 10)).Words.Line[0], StringComparison.Ordinal);

        // Tomorrow's day is said without it: yesterday is not what it would be measured against.
        Assert.EndsWith(" of daylight tomorrow", Say(At(3, 20, 22)).Words.Line[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21252_the_pass_is_the_running_day_s_then_the_coming_one_s()
    {
        var day = At(12, 23, 10, 42);
        var running = SunSky.Of(day, Latitude, Longitude, Zurich);
        Assert.True(running.Pass!.Value.Holds(day));

        var coming = SunSky.Of(At(12, 23, 22), Latitude, Longitude, Zurich);
        Assert.Equal(coming.Next!.Value.At, coming.Pass!.Value.From);
    }

    [Fact]
    public void S21252_the_path_meets_the_horizon_at_both_ends_with_noon_on_top()
    {
        var sky = SunSky.Of(At(12, 23, 10, 42), Latitude, Longitude, Zurich);
        var points = SkyTrack.Points(sky.Pass!.Value, at => SunSky.Altitude(at, Latitude, Longitude), SunSky.Horizon);

        Assert.InRange(points[1].Y, 0.01, 0.1);
        Assert.InRange(points.MaxBy(p => p.Y).X, 0.48, 0.52);
        Assert.InRange(sky.Pass.Value.ShareOf(sky.Noon.At), 0.49, 0.51);
    }

    [Fact]
    public void S21253_the_facts_stand_in_their_order_and_every_column_count_holds_what_a_smaller_one_does()
    {
        var words = Say(At(12, 23, 10, 42)).Words;

        Assert.Equal(["Last light", "Sunset, Jan 23", "First light tomorrow", "Sun at noon", "Sunset, Feb 23", "Sunset, Mar 23"], words.Facts(1)[0].Select(f => f.Name));
        Assert.Equal("5:12 PM, 34m later", words.Facts(1)[0][1].Values[0]);
        Assert.Equal("5:12 PM", words.Facts(1)[0][1].Values[1]);
        Assert.Equal("First light", words.Facts(1)[0][2].Shorter);
        Assert.Equal("19° up", words.Facts(1)[0][3].Values[0]);
        Assert.Equal(["Sunset, Jan 23", "Sunset, Feb 23", "Sunset, Mar 23"], words.Facts(2)[1].Select(f => f.Name));
        Assert.Equal(["Last light", "First light tomorrow", "Sun at noon"], words.Facts(2)[0].Select(f => f.Name));

        // Today and the months ahead are the two groups there are: a third column has none.
        Assert.Equal(words.Facts(2).Select(c => string.Join(',', c.Select(f => f.Name))), words.Facts(3).Select(c => string.Join(',', c.Select(f => f.Name))));
        Assert.Subset(words.Facts(2).SelectMany(c => c).Select(f => f.Name).ToHashSet(), words.Facts(1)[0].Select(f => f.Name).ToHashSet());
    }

    [Fact]
    public void S21253_across_a_clock_change_the_time_stands_alone_and_an_earlier_sunset_says_so()
    {
        // The clocks go forward on 29 March 2026.
        Assert.Null(SunSky.Of(At(3, 10, 12), Latitude, Longitude, Zurich).Ahead[0].MinutesLater);
        Assert.DoesNotContain(Say(At(3, 10, 12)).Words.Facts(1)[0][1].Values, value => value.Contains(',', StringComparison.Ordinal));

        Assert.EndsWith(" earlier", Say(At(8, 1, 12)).Words.Facts(1)[0][1].Values[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21254_a_polar_day_and_night_say_their_state_and_the_day_that_ends_it()
    {
        // Longyearbyen.
        var (light, day) = Say(At(6, 21, 12), 78.22, 15.65);
        Assert.Null(light.Next);
        Assert.Null(light.Pass);
        Assert.Equal("Light all day", day.Answer[0]);
        Assert.StartsWith("Next sunset August ", day.Line[0], StringComparison.Ordinal);
        Assert.Equal(("24h", "Light", "Light all day"), (day.Dot, day.Tag.Value, day.Pair.Values[0]));
        Assert.Equal(string.Empty, day.Figure.Value);

        var (dark, night) = Say(At(12, 21, 12), 78.22, 15.65);
        Assert.False(dark.Light);
        Assert.Equal("Dark all day", night.Answer[0]);
        Assert.StartsWith("Next sunrise February ", night.Line[0], StringComparison.Ordinal);
        Assert.Equal("0h", night.Dot);
        Assert.DoesNotContain(night.Facts(1)[0], f => f.Name == "Sun at noon");
    }

    [Fact]
    public void S21254_the_last_sunset_before_a_polar_night_and_the_first_after_a_polar_day_never_throw()
    {
        for (var day = 0; day < 365; day++)
        {
            foreach (var hour in new[] { 0, 7, 13, 23 })
            {
                foreach (var latitude in new[] { -90, -66.6, 0, 66.6, 69.65, 78.22, 90 })
                {
                    var (sky, words) = Say(At(1, 1, 0).AddDays(day).AddHours(hour), latitude, 18.96);
                    Assert.NotEmpty(words.Answer);
                    Assert.All(words.Stack, line => Assert.NotEmpty(line));
                    Assert.True(sky.Pass is not { } pass || pass.To > pass.From);
                    Assert.True(sky.Next is not null || sky.Return is not null);
                }
            }
        }
    }

    [Fact]
    public void S21251_the_24_hour_clock_and_german_keep_their_own_times()
    {
        var words = Say(At(12, 23, 10, 42), locale: Locale.De).Words;

        Assert.Equal("16:38", words.Figure.Value);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Fa)]
    public void S21251_a_span_a_time_and_a_day_are_the_apps_own(Locale locale)
    {
        var (sky, words) = Say(At(12, 23, 10, 42), locale: locale);
        var minutes = TimeSpan.FromMinutes(Math.Floor((sky.Next!.Value.At - sky.Now).TotalMinutes));

        Assert.Equal(Formatting.Duration(locale, minutes), words.Tile.Figure);
        Assert.Contains(Formatting.Duration(locale, minutes), words.Answer[0], StringComparison.Ordinal);
        Assert.Equal(LocaleFormat.Time(locale, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(sky.Next.Value.At, Zurich).DateTime)), words.Figure.Value);
        Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(34)), words.Facts(1)[0][1].Values[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Date(locale, new DateOnly(2027, 1, 23), DateStyle.MonthDayShort), words.Facts(1)[0][1].Name, StringComparison.Ordinal);
    }
}
