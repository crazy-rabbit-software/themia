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
        Assert.Equal((AirBand.Third, true, false), (air.Next, air.Brief, air.Week));
        Assert.Equal("Fair until Friday", AirText.Answer(air, named: false));
        Assert.Equal("Air is fair until Friday", AirText.Answer(air, named: true));
        Assert.Equal("Moderate on Friday evening | Then moderate", Said(AirText.Coming(air, Clean)));
        Assert.Equal("Moderate on Friday evening | Moderate on Friday | Moderate on Fri", Said(AirText.Narrow(air, Clean)));
        Assert.Equal("Until Friday evening | Until Friday | Until Fri", Said(AirText.Ends(air)));
        Assert.Equal((new DateTime(2026, 12, 25, 18, 0, 0), 46), (air.Highest!.Value.At, air.Highest.Value.Index));
    }

    [Fact]
    public void S21230_bad_air_holds_until_the_first_better_hour_a_worse_one_does_not_end_it()
    {
        var air = Look(72, Hours((72, 4), (90, 4), (50, 30), (72, 20)));

        Assert.Equal(new DateTime(2026, 12, 23, 17, 0, 0), air.Until);
        Assert.Equal("Poor until tonight", AirText.Answer(air, named: false));
        Assert.Equal("Until tonight", Said(AirText.Narrow(air, Clean)));
        Assert.Equal("Then moderate", Said(AirText.Coming(air, Clean with { Pollen = new Dictionary<PollenType, double> { [PollenType.Birch] = 140 } })));
    }

    [Theory]
    [InlineData(7, null)]            // to 15:00 today
    [InlineData(16, null)]           // to midnight: today, and that is no news
    [InlineData(37, null)]           // to 21:00 tomorrow: not its night
    [InlineData(38, "tomorrow")]
    [InlineData(64, "Friday")]
    [InlineData(98, "Saturday")]     // to 10:00 on Sunday
    [InlineData(168, "Tuesday")]     // one hour short of a week
    [InlineData(170, "all week")]
    public void S21230_with_no_change_the_card_claims_no_day_the_hours_do_not_reach(int count, string? day)
    {
        var air = Look(25, Hours((25, count)));
        Assert.Null(air.Until);
        var how = day is null ? "" : day == "all week" ? " all week" : " through " + day;
        Assert.Equal("Fair" + how, AirText.Answer(air, named: false));
        Assert.Equal("Air is fair" + how, AirText.Answer(air, named: true));
        Assert.Equal(day is null ? "" : day == "all week" ? "All week" : "Through " + day, AirText.Ends(air).FirstOrDefault() ?? "");
        Assert.Empty(AirText.Coming(air, Clean));
    }

    [Fact]
    public void S21232_steady_air_says_how_high_it_goes_only_where_that_is_over_the_reading()
    {
        Assert.Equal("Up to 30", Said(AirText.Coming(Look(25, Hours((25, 40), (30, 58))), Clean)));
        Assert.Empty(AirText.Coming(Look(25, Hours((25, 40), (25.4, 58))), Clean));
        Assert.Empty(AirText.Coming(Look(25, Hours((20, 98))), Clean));
    }

    [Fact]
    public void S21232_a_moment_the_sentence_has_said_whole_is_not_said_again()
    {
        // Until tonight, until 3 PM: the line says only what follows; tomorrow morning is more than the sentence's tomorrow.
        Assert.Equal("Then moderate", Said(AirText.Coming(Look(25, Hours((25, 9), (46, 60))), Clean)));
        Assert.Equal("Then moderate", Said(AirText.Coming(Look(25, Hours((25, 6), (46, 60))), Clean)));
        Assert.Equal("Moderate tomorrow morning | Then moderate", Said(AirText.Coming(Look(25, Hours((25, 22), (46, 60))), Clean)));
        Assert.Equal("Moderate on Friday evening | Then moderate", Said(AirText.Coming(Look(72, Hours((72, 57), (46, 40))), Clean)));
    }

    [Fact]
    public void S21234_days_that_all_say_one_thing_and_a_peak_the_line_says_are_no_facts()
    {
        var flat = AirFacts.Of(Look(25, Hours((25, 98))), Clean with { Uv = 1 });
        Assert.Null(flat.Peak);
        Assert.Empty(flat.Days);

        var moving = AirFacts.Of(Look(25, Hours((25, 40), (32, 58))), Clean);
        Assert.Null(moving.Peak);
        Assert.Equal(4, moving.Days.Count);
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
        Assert.Equal("Birch pollen high | Birch high", Said(AirText.Coming(Look(25, null), birch)));
        Assert.Equal("UV Low, 1", Said(AirText.Coming(Look(25, null), Clean with { Uv = 1.1 })));
        Assert.Empty(AirText.Coming(Look(25, null), Clean));
    }

    [Fact]
    public void S21230_the_us_index_reads_its_own_hours_and_bands()
    {
        // 46 x 2.5 = 115: over the US index's 100.
        var air = Look(62, Hours((25, 57), (46, 4), (30, 40)), scale: AirQualityScale.Us);
        Assert.Equal((AirBand.Second, AirBand.Third), (air.Band, air.Next));
        Assert.Equal("Moderate until Friday", AirText.Answer(air, named: false));
        Assert.Equal("Risky on Friday evening | Then risky", Said(AirText.Coming(air, Clean)));
    }

    [Theory]
    [InlineData("2026-12-23T10:42", "2026-12-23T15:00", "3 PM", "3 PM")]
    [InlineData("2026-12-23T10:42", "2026-12-23T17:00", "tonight", "tonight")]
    [InlineData("2026-12-23T10:42", "2026-12-24T02:00", "tonight", "tonight")]
    [InlineData("2026-12-23T20:10", "2026-12-23T22:00", "10 PM", "10 PM")]
    [InlineData("2026-12-24T01:10", "2026-12-24T04:00", "4 AM", "4 AM")]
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
    public void S21231_an_hour_is_the_apps_own_full_hour_and_a_time_off_the_hour_keeps_its_minutes()
    {
        var at = new DateTime(2026, 12, 25, 19, 0, 0);
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.Equal(LocaleFormat.HourSaid(locale, 19), AirText.Time(locale, at));
            Assert.Equal(LocaleFormat.Time(locale, new TimeOnly(19, 30)), AirText.Time(locale, at.AddMinutes(30)));
        }
    }

    [Fact]
    public void S21232_the_card_has_one_short_name_for_a_band_in_every_sentence_and_row()
    {
        foreach (var scale in new[] { AirQualityScale.European, AirQualityScale.Us })
        {
            foreach (var band in Enum.GetValues<AirBand>())
            {
                var word = AirText.Short(scale, band);
                Assert.InRange(word.Length, 1, "Very poor".Length);
                var air = new AirOutlook(scale, 0, band, Now.DateTime);
                Assert.Equal(word, AirText.Bare(air, named: false));
                Assert.Equal("Air is " + word.ToLowerInvariant(), AirText.Bare(air, named: true));
                Assert.Equal(word + " air", AirText.Least(air));
            }
        }

        Assert.All(AirText.Worst(AirQualityScale.Us, 118), said => Assert.StartsWith("Risky, ", said, StringComparison.Ordinal));
        Assert.Equal("Unhealthy for sensitive groups", AirText.Band(AirQualityScale.Us, AirBand.Third));
    }

    [Fact]
    public void S21234_the_peak_says_its_word_its_index_and_when()
    {
        var air = Look(25, Hours((25, 58), (46, 4), (30, 40)));
        Assert.Equal("Moderate, 46 on Friday, 7 PM | Moderate, 46, Fri 7 PM | 46 on Friday, 7 PM | 46, Fri 7 PM | 46, Fri", Said(AirText.Highest(air, air.Highest!.Value)));

        var today = Look(25, Hours((25, 5), (30, 1), (25, 90)));
        Assert.Equal("Fair, 30 today, 2 PM | Fair, 30, 2 PM | 30 today, 2 PM | 30, 2 PM | 30 today", Said(AirText.Highest(today, today.Highest!.Value)));
    }

    [Fact]
    public void S21234_the_facts_stand_by_use_and_a_missing_one_lets_the_rest_move_up()
    {
        var hours = Hours((25, 58), (46, 4), (30, 40));
        var europe = Clean with { Uv = 1.1, Pollen = new Dictionary<PollenType, double> { [PollenType.Grass] = 12, [PollenType.Mugwort] = 2, [PollenType.Olive] = 1 } };
        IEnumerable<string> Names(AirHours? held, AirReading reading) => AirFacts.Of(Look(25, held), reading).Columns(2)[0].Select(f => f.Name);
        Assert.Equal(["Grass pollen", "UV", "Highest index", "Mugwort pollen"], Names(hours, europe));
        Assert.Equal(["Grass pollen", "Mugwort pollen", "UV"], Names(null, europe).Concat(AirFacts.Of(Look(25, null), europe).Columns(2)[1].Select(f => f.Name)).Order());

        // One column holds the days too, after what is known of now.
        Assert.Equal(["Grass pollen", "UV", "Highest index", "Mugwort pollen", "Today", "Tomorrow", "Friday", "Saturday"], AirFacts.Of(Look(25, hours), europe).Columns(1)[0].Select(f => f.Name));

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
        Assert.Equal([null, "Thu", "Fri", "Sat"], days.Select(d => d.Short));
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
