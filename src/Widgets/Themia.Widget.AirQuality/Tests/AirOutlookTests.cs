using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.AirQuality.Tests;

/// <summary>[S-21230]..[S-21235] What the coming hours say about the air: how long its band holds, what follows, the peak, the days.</summary>
public sealed class AirOutlookTests
{
    /// <summary>Wednesday 23 December 2026, 10:42, at a place on UTC.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly AirReading Clean = new(Now);

    /// <summary>The hours from the one before the one under way: <paramref name="runs"/> of an index and its count.</summary>
    private static AirHours Hours(params (double Index, int Count)[] runs)
    {
        var at = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        return new AirHours([.. runs.SelectMany(r => Enumerable.Repeat(r.Index, r.Count)).Select((v, i) => new AirHour(at.AddHours(i)) { EuropeanAqi = v, UsAqi = v * 2.5 })]);
    }

    private static AirOutlook Look(double index, AirHours? hours, DateTimeOffset? now = null, AirQualityScale scale = AirQualityScale.European)
        => AirOutlook.Of(scale, index, hours, now ?? Now, TimeZoneInfo.Utc);

    private static string Said(IReadOnlyList<string> wordings) => string.Join(" | ", wordings);

    [Fact]
    public void S21230_fair_air_holds_until_the_first_worse_hour_and_says_what_follows()
    {
        // 9:00 Wednesday + 57 hours: Friday 18:00.
        var air = Look(25, Hours((25, 57), (46, 4), (30, 40)));

        Assert.Equal(new DateTime(2026, 12, 25, 18, 0, 0), air.Until);
        Assert.Equal((AirBand.Third, true, false), (air.Next, air.Brief, air.Lasts));
        Assert.Equal("Fair until Friday evening | Fair until Friday", Said(AirText.Answer(air, named: false)));
        Assert.Equal("Air is fair until Friday evening | Air is fair until Friday", Said(AirText.Answer(air, named: true)));
        Assert.Equal("Then moderate for a few hours | Then moderate", Said(AirText.Follows(air, Clean)));
        Assert.Equal("Moderate on Friday evening | Moderate on Friday", Said(AirText.Coming(air, Clean)));
        Assert.Equal("Until Friday evening | Until Friday", Said(AirText.Ends(air)));
        Assert.Equal((new DateTime(2026, 12, 25, 18, 0, 0), 46), (air.Highest!.Value.At, air.Highest.Value.Index));
    }

    [Fact]
    public void S21230_a_dip_to_better_air_does_not_end_fine_air()
        => Assert.Equal(new DateTime(2026, 12, 23, 23, 0, 0), Look(25, Hours((25, 5), (12, 5), (25, 4), (55, 60))).Until);

    [Fact]
    public void S21230_bad_air_holds_until_the_first_better_hour_a_worse_one_does_not_end_it()
    {
        var air = Look(72, Hours((72, 4), (90, 4), (50, 30), (72, 20)));

        Assert.Equal(new DateTime(2026, 12, 23, 17, 0, 0), air.Until);
        Assert.Equal("Poor until tonight", Said(AirText.Answer(air, named: false)));
        Assert.Equal("Then moderate", Said(AirText.Follows(air, Clean)));
        Assert.Equal("Moderate tonight", Said(AirText.Coming(air, Clean)));
        Assert.Equal("Birch pollen high", Said(AirText.Coming(air, Clean with { Pollen = new Dictionary<PollenType, double> { [PollenType.Birch] = 140 } })));
    }

    [Theory]
    [InlineData(6, 25, true)]   // six hours, then fair again
    [InlineData(7, 25, false)]  // longer than a few
    [InlineData(3, 70, false)]  // short, but poor straight after it: "for a few hours" would hide that
    public void S21230_a_few_hours_is_at_most_six_with_nothing_worse_after_them(int hours, double after, bool brief)
        => Assert.Equal(brief, Look(25, Hours((25, 10), (46, hours), (after, 20))).Brief);

    [Fact]
    public void S21230_a_spell_the_hours_do_not_see_the_end_of_is_not_called_short()
        => Assert.False(Look(25, Hours((25, 10), (46, 3))).Brief);

    [Fact]
    public void S21230_no_change_is_all_week_only_with_three_days_of_hours()
    {
        var week = Look(25, Hours((25, 98)));
        Assert.True(week.Lasts);
        Assert.Equal("Fair all week", Said(AirText.Answer(week, named: false)));
        Assert.Equal("Air is fair all week", Said(AirText.Answer(week, named: true)));
        Assert.Empty(AirText.Ends(week));

        var day = Look(25, Hours((25, 24)));
        Assert.Equal((false, null), (day.Lasts, day.Until));
        Assert.Equal("Fair", Said(AirText.Answer(day, named: false)));
        Assert.Equal("Air is fair", Said(AirText.Answer(day, named: true)));
    }

    [Fact]
    public void S21230_without_hours_or_with_one_alone_only_the_reading_speaks()
    {
        foreach (var hours in new[] { null, new AirHours([]), Hours((25, 2)) })
        {
            var air = Look(25, hours);
            Assert.Empty(air.Hours);
            Assert.Empty(air.Days);
            Assert.Null(air.Highest);
            Assert.Null(air.Until);
        }

        var birch = Clean with { Uv = 1.1, Pollen = new Dictionary<PollenType, double> { [PollenType.Birch] = 140 } };
        Assert.Equal("Birch pollen high", Said(AirText.Follows(Look(25, null), birch)));
        Assert.Equal("UV Low, 1", Said(AirText.Follows(Look(25, null), Clean with { Uv = 1.1 })));
        Assert.Empty(AirText.Follows(Look(25, null), Clean));
    }

    [Fact]
    public void S21230_the_hour_under_way_is_the_readings_and_past_hours_say_nothing()
    {
        // The forecast had 55 for the hour under way and for those before it; the reading says 25.
        var air = Look(25, Hours((55, 2), (25, 90)));
        Assert.Null(air.Until);
        Assert.Equal((new DateTime(2026, 12, 23, 10, 0, 0), 25), (air.Hours[0].At, air.Hours[0].Index));

        // An old answer whose last hours are past holds nothing about the days ahead.
        Assert.Empty(Look(25, Hours((25, 40)), Now.AddDays(4)).Hours);
    }

    [Fact]
    public void S21230_an_hour_without_the_index_is_skipped()
    {
        var hours = Hours((25, 10), (46, 3), (25, 80)).Hours.Select((h, i) => i == 11 ? h with { EuropeanAqi = null } : h);
        Assert.True(Look(25, new AirHours([.. hours])).Brief);
    }

    [Fact]
    public void S21230_the_us_index_reads_its_own_hours_and_bands()
    {
        // 46 x 2.5 = 115: over the US index's 100.
        var air = Look(62, Hours((25, 57), (46, 4), (30, 40)), scale: AirQualityScale.Us);
        Assert.Equal((AirBand.Second, AirBand.Third), (air.Band, air.Next));
        Assert.Equal("Moderate until Friday evening | Moderate until Friday", Said(AirText.Answer(air, named: false)));
        Assert.Equal("Then unhealthy for sensitive groups for a few hours | Then unhealthy for sensitive groups", Said(AirText.Follows(air, Clean)));
    }

    [Theory]
    [InlineData("2026-12-23T10:42", "2026-12-23T15:00", "3:00 PM", "3:00 PM")]
    [InlineData("2026-12-23T10:42", "2026-12-23T17:00", "tonight", "tonight")]
    [InlineData("2026-12-23T10:42", "2026-12-24T02:00", "tonight", "tonight")]
    [InlineData("2026-12-23T20:10", "2026-12-23T22:00", "10:00 PM", "10:00 PM")]
    [InlineData("2026-12-24T01:10", "2026-12-24T04:00", "4:00 AM", "4:00 AM")]
    [InlineData("2026-12-23T10:42", "2026-12-24T05:00", "tomorrow morning", "tomorrow")]
    [InlineData("2026-12-23T10:42", "2026-12-24T13:00", "tomorrow afternoon", "tomorrow")]
    [InlineData("2026-12-23T10:42", "2026-12-25T01:00", "tomorrow night", "tomorrow")]
    [InlineData("2026-12-23T10:42", "2026-12-25T00:00", "tomorrow night", "tomorrow")]
    [InlineData("2026-12-23T10:42", "2026-12-26T12:00", "Saturday afternoon", "Saturday")]
    [InlineData("2026-12-23T10:42", "2026-12-26T23:00", "Saturday night", "Saturday")]
    public void S21231_a_moment_is_named_by_its_part_of_the_day_and_shorter_by_its_day(string now, string at, string full, string brief)
    {
        var moment = AirMoment.Of(DateTime.Parse(at, System.Globalization.CultureInfo.InvariantCulture), DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((full, brief), (AirText.When(moment), AirText.WhenShort(moment)));
    }

    [Fact]
    public void S21232_every_band_has_a_short_word_and_the_long_ones_a_shorter_one()
    {
        foreach (var scale in new[] { AirQualityScale.European, AirQualityScale.Us })
        {
            Assert.All(Enum.GetValues<AirBand>(), band => Assert.InRange(AirText.Short(scale, band).Length, 1, "Very poor".Length));
        }

        Assert.Equal("Air is extremely poor", Said(AirText.Bare(Look(130, null), named: true)));
        Assert.Equal("Extremely poor | Extreme", Said(AirText.Bare(Look(130, null), named: false)));
    }

    [Fact]
    public void S21234_the_peak_says_its_word_its_index_and_when()
    {
        var air = Look(25, Hours((25, 58), (46, 4), (30, 40)));
        Assert.Equal("Moderate, 46 on Friday, 7:00 PM | 46 on Friday, 7:00 PM | 46, Fri 7:00 PM | 46, Fri", Said(AirText.Highest(air, air.Highest!.Value)));

        var today = Look(25, Hours((25, 5), (30, 1), (25, 90)));
        Assert.Equal("Fair, 30 today, 2:00 PM | 30 today, 2:00 PM | 30, 2:00 PM", Said(AirText.Highest(today, today.Highest!.Value)));
    }

    [Fact]
    public void S21234_the_facts_stand_by_use_and_a_missing_one_lets_the_rest_move_up()
    {
        var hours = Hours((25, 58), (46, 4), (30, 40));
        var europe = Clean with { Uv = 1.1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 12, [PollenType.Mugwort] = 2, [PollenType.Olive] = 1 } };
        IEnumerable<string> Names(AirHours? held, AirReading reading) => AirFacts.Of(Look(25, held), reading).Columns(1)[0].Select(f => f.Name);
        Assert.Equal(["Grass pollen", "UV", "Highest index", "Mugwort pollen"], Names(hours, europe));
        Assert.Equal(["Grass pollen", "UV", "Mugwort pollen"], Names(null, europe));

        // Outside Europe no pollen at all; in Europe with none in the air the good news comes last.
        Assert.Equal(["UV", "Highest index"], Names(hours, Clean with { Uv = 1.1 }));
        var none = Clean with { Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 0 } };
        Assert.Equal(["Highest index", "Pollen"], Names(hours, none));
        Assert.Equal("None in the air", AirFacts.Of(Look(25, hours), none).Today[^1].Values[0]);
        Assert.Empty(Names(null, Clean));
    }

    [Fact]
    public void S21234_each_day_says_the_worst_of_the_hours_still_to_come()
    {
        var days = AirFacts.Of(Look(25, Hours((60, 1), (25, 57), (46, 4), (30, 40))), Clean).Days;
        Assert.Equal(["Today", "Tomorrow", "Friday", "Saturday"], days.Select(d => d.Name));
        Assert.Equal(["Fair, up to 25", "Fair, up to 25", "Moderate, up to 46", "Fair, up to 30"], days.Select(d => d.Values[0]));
    }

    [Fact]
    public void S21235_a_wider_or_a_taller_card_holds_every_fact_a_smaller_one_does()
    {
        var hours = Hours((25, 58), (46, 4), (30, 40));
        var grass = new Dictionary<PollenType, double> { [PollenType.Grass] = 12 };
        AirReading[] readings =
        [
            Clean, Clean with { Uv = 1 }, Clean with { Uv = 1, Pollen = grass }, Clean with { Pollen = grass },
            Clean with { Uv = 1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 12, [PollenType.Birch] = 20 } },
            Clean with { Uv = 1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 0 } },
        ];
        foreach (var reading in readings)
        {
            foreach (var held in new[] { hours, null })
            {
                var facts = AirFacts.Of(Look(25, held), reading);
                HashSet<string> At(int columns, int rows) => [.. facts.Columns(columns).SelectMany(c => c.Take(rows)).Select(f => f.Name)];
                for (var rows = 1; rows <= 6; rows++)
                {
                    Assert.Superset(At(1, rows), At(2, rows));
                    Assert.Superset(At(2, rows), At(3, rows));
                    Assert.All([1, 2, 3], columns => Assert.Superset(At(columns, rows), At(columns, rows + 1)));
                }
            }
        }
    }
}
