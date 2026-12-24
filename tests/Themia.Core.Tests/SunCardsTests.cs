using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Sdk.Facts;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22441] [S-22442] What a card about the sun says: the next moment, its reason, the weeks ahead, the day's length.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class SunCardsTests
{
    /// <summary>Central Europe's clock, without the machine's zone.</summary>
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    private static readonly DateOnly Day = new(2026, 12, 23);

    private static SunDays Days(int hour, int minute = 0, DateOnly? date = null, double latitude = 47.37, double longitude = 8.54)
    {
        var at = (date ?? Day).ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Unspecified);
        return SunDays.Of(new DateTimeOffset(at, Zone.GetUtcOffset(at)), Zone, latitude, longitude);
    }

    private static FactCard Card(SunMoment moment, SunDays days) => SunCards.Of(moment, days, [moment.ToString()]);

    private static string? Say(IEnumerable<FactWords>? words) => words is null ? null : string.Join(", ", words.Select(w => w.Ways[0]));

    private static IReadOnlyList<string> Names(FactCard card) => [.. card.Rows.Select(r => r.Row.Name)];

    [Fact]
    public void S22441_a_moment_still_to_come_today_says_in_how_long_and_what_it_means()
    {
        var days = Days(10, 42);
        var card = Card(SunMoment.Sunset, days);
        var (at, day) = days.Next(SunMoment.Sunset)!.Value;

        Assert.Equal(FactFigure.Of(days.Clock(at)).Text, Assert.Single(card.Figures).Text);
        Assert.Equal(Day, days.Date(at));
        Assert.Equal(FactSay.In(TimeSpan.FromMinutes(Math.Floor((at - days.Now).TotalMinutes))).Ways[0], card.Note!.Ways[0]);
        Assert.StartsWith("last light at ", Say(card.Context), StringComparison.Ordinal);
        Assert.Contains(FactFigure.Of(days.Clock(day.Twilight.Sunset!.Value)).Text, Say(card.Context), StringComparison.Ordinal);
        Assert.Equal(card.Note!.Ways[0], Say(card.Line));
        Assert.Equal(["Sunrise tomorrow", "Daylight today", "In two weeks", "In a month", "In three months", "In six months"], Names(card));
    }

    [Fact]
    public void S22441_a_moment_that_is_over_is_tomorrow_s_and_says_so()
    {
        var card = Card(SunMoment.Sunrise, Days(10, 42));

        Assert.StartsWith("tomorrow, in ", Say(card.Line), StringComparison.Ordinal);
        Assert.Equal("1d", card.Dot!.Text);
        Assert.Contains("Daylight tomorrow", Names(card));

        // Before sunrise the same card is today's, and names its partners without their day.
        var early = Card(SunMoment.Sunrise, Days(6));
        Assert.DoesNotContain("tomorrow", Say(early.Line), StringComparison.Ordinal);
        Assert.Contains("Daylight today", Names(early));
        Assert.Contains("Sunset", Names(early));
    }

    [Fact]
    public void S22441_at_the_moment_itself_the_card_is_the_next_one_s_and_the_last_minute_is_one()
    {
        var days = Days(12);
        var set = days.On(Day).Sun.Sunset!.Value;
        SunDays At(DateTimeOffset now) => SunDays.Of(now, Zone, 47.37, 8.54);

        Assert.Equal(set, At(set.AddSeconds(-20)).Next(SunMoment.Sunset)!.Value.At);
        Assert.Equal("in 1m", Card(SunMoment.Sunset, At(set.AddSeconds(-20))).Note!.Ways[0]);
        Assert.Equal(Day.AddDays(1), days.Date(At(set).Next(SunMoment.Sunset)!.Value.At));
    }

    [Theory]
    [InlineData(6, 21, "light all day")]
    [InlineData(12, 21, "dark all day")]
    public void S22441_where_the_sun_does_not_do_it_the_card_says_why_and_holds_no_picture(int month, int day, string why)
    {
        var card = Card(SunMoment.Sunset, Days(12, 0, new DateOnly(2026, month, day), 78.2, 15.6));

        Assert.Equal(why, Say(card.Off));
        Assert.Equal("--", card.Figures[0].Text);
        Assert.Null(card.Picture);
        Assert.Empty(card.Rows);
    }

    [Fact]
    public void S22441_a_night_that_never_gets_dark_is_light_all_night_and_solar_noon_never_ends()
    {
        // 62 north at the solstice: the sun sets, civil twilight does not end.
        var bright = Days(12, 0, new DateOnly(2026, 6, 21), 62, 10);
        Assert.Equal("light all night", Say(Card(SunMoment.Dusk, bright).Off));
        Assert.Null(Card(SunMoment.Sunset, bright).Off);

        var night = Card(SunMoment.Noon, Days(8, 0, new DateOnly(2026, 12, 21), 78.2, 15.6));
        Assert.Null(night.Off);
        Assert.Equal("dark all day", Say(night.Context));
        Assert.DoesNotContain("Half of the daylight", Names(night));
    }

    [Fact]
    public void S22441_the_weeks_ahead_are_against_the_moment_shown_and_a_clock_change_is_no_change_of_light()
    {
        // A month from the middle of March is summer time: the time alone, without an hour that is no light.
        var card = Card(SunMoment.Sunset, Days(12, 0, new DateOnly(2026, 3, 10)));
        var rows = card.Rows.ToDictionary(r => r.Row.Name, r => r);
        Assert.Contains("later", rows["In two weeks"].Row.Values[0].Text, StringComparison.Ordinal);
        Assert.DoesNotContain("later", rows["In a month"].Row.Values[0].Text, StringComparison.Ordinal);
        Assert.All(new[] { "In two weeks", "In a month", "In three months", "In six months" }, n => Assert.True(rows[n].Keeps));

        var autumn = Card(SunMoment.Sunset, Days(12, 0, new DateOnly(2026, 9, 1)));
        Assert.Contains("earlier", autumn.Rows.Single(r => r.Row.Name == "In two weeks").Row.Values[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S22441_a_family_with_its_own_times_for_a_day_is_said_with_those()
    {
        var sky = Days(10, 42);
        var set = new DateTimeOffset(2026, 12, 23, 16, 30, 0, TimeSpan.FromHours(1));
        var served = new SunDays(sky.Now, Zone, date => date == Day ? sky.On(date) with { Sun = new SunTimes(set.AddHours(-8), set, PolarState.None) } : sky.On(date));
        var card = Card(SunMoment.Sunset, served);

        Assert.Equal(FactFigure.Of(new TimeOnly(16, 30)).Text, card.Figures[0].Text);
        Assert.Equal("in 5h 48m", card.Note!.Ways[0]);
        Assert.Equal("8h", card.Rows.Single(r => r.Row.Name == "Daylight today").Row.Values[0].Text);
    }

    [Fact]
    public void S22442_the_day_s_length_says_what_is_left_of_it_then_the_next_one_s()
    {
        FactCard At(int hour, int minute = 0) => SunCards.Daylight(Days(hour, minute), ["Daylight"]);

        Assert.StartsWith("from ", Say([At(6).Note!]), StringComparison.Ordinal);
        Assert.EndsWith(" left", Say([At(10, 42).Note!]), StringComparison.Ordinal);
        Assert.Contains("until ", Say(At(10, 42).Context), StringComparison.Ordinal);
        Assert.StartsWith("tomorrow ", Say([At(20).Note!]), StringComparison.Ordinal);
        Assert.Equal(At(6).Figures[0].Text, At(20).Figures[0].Text);
    }

    [Fact]
    public void S22442_the_length_grows_or_shrinks_and_a_polar_day_is_whole()
    {
        string? Change(DateOnly date) => Say(SunCards.Daylight(Days(12, 0, date), ["Daylight"]).Context);

        Assert.Contains("longer than yesterday", Change(new DateOnly(2026, 3, 10)), StringComparison.Ordinal);
        Assert.Contains("shorter than yesterday", Change(new DateOnly(2026, 9, 10)), StringComparison.Ordinal);
        Assert.Contains("longer in two weeks", Change(Day), StringComparison.Ordinal);

        var light = SunCards.Daylight(Days(12, 0, new DateOnly(2026, 6, 21), 78.2, 15.6), ["Daylight"], year: true);
        Assert.Equal("24h", light.Figures[0].Text);
        Assert.Equal("light all day", light.Note!.Ways[0]);
        Assert.Equal("dark all day", Say(SunCards.Daylight(Days(12, 0, new DateOnly(2026, 12, 21), 78.2, 15.6), ["Daylight"]).Off));
    }

    [Fact]
    public void S22442_the_year_is_drawn_only_where_there_is_room_and_marks_the_turn_to_come()
    {
        Assert.Null(SunCards.Daylight(Days(12), ["Daylight"]).Graph);
        var winter = Assert.IsType<FactCourse>(SunCards.Daylight(Days(12), ["Daylight"], year: true).Graph);
        Assert.False(Assert.Single(winter.Peaks).Under);
        var summer = Assert.IsType<FactCourse>(SunCards.Daylight(Days(12, 0, new DateOnly(2026, 7, 10)), ["Daylight"], year: true).Graph);
        Assert.True(Assert.Single(summer.Peaks).Under);
        Assert.Equal(4, winter.Hours.Count);
    }

    [Fact]
    public void S22441_every_moment_holds_in_every_box_at_every_hour_and_place()
    {
        foreach (var (date, latitude) in new[] { (Day, 47.37), (new DateOnly(2026, 6, 21), 62.0), (new DateOnly(2026, 6, 21), 78.2), (Day, 78.2), (new DateOnly(2026, 3, 28), -33.9) })
        {
            foreach (var hour in new[] { 0, 10, 23 })
            {
                var days = Days(hour, 42, date, latitude, 15.6);
                foreach (var moment in Enum.GetValues<SunMoment>())
                {
                    FactPlans.Hold(Card(moment, days));
                }

                FactPlans.Hold(SunCards.Daylight(days, ["Daylight"], year: true));
            }
        }
    }

    [Fact]
    public void S22441_a_24_hour_clock_and_german_lengths_hold_in_every_box_too()
    {
        try
        {
            Strings.SetLocale(Locale.De);
            foreach (var hour in new[] { 0, 10, 23 })
            {
                var days = Days(hour, 42);
                Assert.All(Enum.GetValues<SunMoment>(), m => Assert.DoesNotContain("M", Card(m, days).Figures[0].Text, StringComparison.Ordinal));
                Assert.All(Enum.GetValues<SunMoment>(), m => FactPlans.Hold(Card(m, days)));
                FactPlans.Hold(SunCards.Daylight(days, ["Tageslicht"], year: true));
            }
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
