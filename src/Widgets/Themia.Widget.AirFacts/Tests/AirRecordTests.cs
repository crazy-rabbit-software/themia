using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.AirFacts.Tests;

/// <summary>[S-22401]..[S-22409] What each kind says, at its levels' edges, with and without the coming hours, in every box.</summary>
public sealed class AirRecordTests
{
    // A Wednesday, 10:42.
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Hour = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    private static AirReading Reading(double? index = 25, double? uv = 1.1, double? pm25 = 7.7, double? pm10 = 11.9, double? ozone = 41, params (PollenType Type, double Grains)[] pollen) => new(Hour)
    {
        EuropeanAqi = index, UsAqi = index, Uv = uv, Pm25 = pm25, Pm10 = pm10, Ozone = ozone, Pollen = pollen.ToDictionary(p => p.Type, p => p.Grains),
    };

    private static readonly (PollenType, double)[] Grass =
        [(PollenType.Alder, 0), (PollenType.Birch, 0), (PollenType.Grass, 12), (PollenType.Mugwort, 0.2), (PollenType.Olive, 0), (PollenType.Ragweed, 0)];

    /// <summary>The hour before the one under way, that one and <paramref name="count"/> more, each <paramref name="value"/> of its place after now.</summary>
    private static AirHours Hours(int count, Func<int, double> value) => new([.. Enumerable.Range(-1, count + 2).Select(i => new AirHour(Hour.AddHours(i))
    {
        EuropeanAqi = value(i), UsAqi = value(i), Pm25 = value(i), Pm10 = value(i), Ozone = value(i),
    })]);

    private static FactCard Card(AirFactKind kind, AirReading air, AirHours? hours = null, AirQualityScale scale = AirQualityScale.European)
        => new AirRecord(kind, air, hours, scale, Now, TimeZoneInfo.Utc).Card();

    private static string Said(IEnumerable<FactWords> words) => string.Join(" / ", words.Select(w => w.Ways[0]));

    private static IEnumerable<string> Rows(FactCard card) => card.Rows.Select(r => $"{r.Row.Name}: {r.Row.Values[0].Text}");

    [Theory]
    [InlineData(20, "20", null)]
    [InlineData(20.4, "20", null)]
    [InlineData(21, "21", null)]
    [InlineData(41, "41", ColourRole.Caution)]
    [InlineData(81, "81", ColourRole.Critical)]
    public void S22402_the_index_is_its_word_and_its_whole_number_coloured_past_a_level(double index, string figure, ColourRole? colour)
    {
        var card = Card(AirFactKind.Index, Reading(index));
        Assert.Equal((figure, colour), (card.Figures[0].Text, card.Level!.Colour));
        Assert.Equal(card.Level.Word, ((FactSteps)card.SmallPicture!).Words[((FactSteps)card.SmallPicture).Now]);
        Assert.Equal(["Air quality, EU index", "EU air"], card.Names);
        Assert.Equal(["US air", "Air"], Card(AirFactKind.Index, Reading(index), scale: AirQualityScale.Us).Tags);
    }

    [Fact]
    public void S22402_the_least_box_says_the_number_as_the_larger_ones_do()
    {
        var card = Card(AirFactKind.Pm25, Reading());
        foreach (var (width, height) in new[] { (20.0, 20.0), (60, 60), (110, 100), (300, 60) })
        {
            Assert.Contains(FactPlans.Texts(FactPlans.Of(card, width, height)), t => t.StartsWith("7.7", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void S22411_a_band_has_one_name_in_every_box()
    {
        var card = Card(AirFactKind.Index, Reading(118), Hours(96, i => i == 30 ? 210 : 118), AirQualityScale.Us);
        var said = new HashSet<string>(StringComparer.Ordinal);
        for (var width = 20; width <= 800; width += 20)
        {
            for (var height = 20; height <= 800; height += 20)
            {
                said.UnionWith(FactPlans.Texts(FactPlans.Of(card, width, height)));
            }
        }

        Assert.Contains(said, t => t.StartsWith("Risky", StringComparison.Ordinal));
        Assert.DoesNotContain(said, t => t.Contains("nhealthy", StringComparison.Ordinal));
        Assert.Equal("Risky", ((FactCourse)card.Graph!).Limit!.Value.Label);
        Assert.Equal(card.Level!.Word, ((FactSteps)card.SmallPicture!).Words[((FactSteps)card.SmallPicture).Now]);
        Assert.Contains("Tomorrow: Very bad, 210", Rows(card));
    }

    /// <summary>Every kind but the UV, which is the weather's card (<see cref="AirUvTests"/>).</summary>
    public static TheoryData<AirFactKind> Kinds() => [.. AirFactRules.All.Where(k => k != AirFactKind.Uv)];

    /// <summary>A kind's card with the hours ahead, kept without them, on the worst day there is, and with nothing in the air.</summary>
    internal static FactCard State(AirFactKind kind, string state) => state switch
    {
        "usual" => Card(kind, Reading(pollen: Grass), Hours(96, i => 25 + (20 * Math.Sin(i / 9.0)))),
        "stale" => Card(kind, Reading(pollen: Grass)) with { Stale = new TimeOnly(11, 45) },
        "worst" => Card(kind, Reading(310, 11.4, 620, 620, 620, [.. Enum.GetValues<PollenType>().Select(t => (t, 230.0))]), Hours(96, i => i < 30 ? 300 : 20), AirQualityScale.Us),
        _ => Card(kind, Reading(0, 0, 0, 0, 0, [.. Enum.GetValues<PollenType>().Select(t => (t, 0.0))]), Hours(5, _ => 0)),
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S22401_every_record_holds_in_every_box(AirFactKind kind)
        => Assert.All(["usual", "stale", "worst", "clean"], state => MeterWalk.Holds(State(kind, state)));

    [Fact]
    public void S22402_the_index_without_its_hours_draws_its_bands_in_a_large_card()
    {
        Assert.Equal(1, Assert.IsType<FactSteps>(Card(AirFactKind.Index, Reading()).Picture).Now);
        Assert.Null(Card(AirFactKind.Index, Reading(), Hours(96, _ => 22)).Picture);
        MeterWalk.Holds(Card(AirFactKind.Index, Reading()));
    }

    [Fact]
    public void S22403_the_index_says_how_long_its_band_holds_and_what_follows()
    {
        string Context(double index, Func<int, double> ahead, int count = 96) => Said(Card(AirFactKind.Index, Reading(index), Hours(count, ahead)).Context);
        Assert.Equal("until Friday evening / then moderate", Context(25, i => i >= 57 ? 46 : 22));
        Assert.Equal("until 2 PM / then moderate", Context(25, i => i >= 4 ? 46 : 22));
        Assert.Equal("until tomorrow morning / then fair", Context(72, i => i >= 20 ? 30 : 70));

        // No change: no further than the hours reach, and all week only over a whole one.
        Assert.Equal("through Saturday", Context(25, _ => 22, 90));
        Assert.Equal("all week", Context(25, _ => 22, 170));
        Assert.Equal("", Context(25, _ => 22, 5));
        Assert.Equal(["until Friday evening", "until Friday", "until Fri"], Card(AirFactKind.Index, Reading(25), Hours(96, i => i >= 57 ? 46 : 22)).Context[0].Ways);
    }

    [Fact]
    public void S22404_the_index_s_rows_are_its_highest_ahead_then_the_days_and_its_course_starts_at_the_reading()
    {
        // 46 on Friday at 7 PM, 57 hours on; 30 each noon.
        var card = (new AirRecord(AirFactKind.Index, Reading(25), Hours(96, i => i == 57 ? 46 : i % 24 == 2 ? 30 : 22), AirQualityScale.European, Now, TimeZoneInfo.Utc) { Span = 96 }).Card();
        Assert.Equal(["Highest index: 46 on Friday, 7 PM", "Tomorrow: Fair, 30", "Friday: Moderate, 46", "Saturday: Fair, 30"], Rows(card));
        Assert.Equal(["46, Fri 7 PM", "46, Fri"], card.Rows[0].Row.Values.Skip(1).Select(v => v.Text));
        var course = Assert.IsType<FactCourse>(card.Graph);
        Assert.Equal((25.0, 0.0, 60.0), (course.Values[1], course.Low, course.High));
        Assert.Equal((40.0, "Moderate", true), (course.Limit!.Value.At, course.Limit.Value.Label, course.Limit.Value.Warns));
        Assert.Equal("46", Assert.Single(course.Peaks).Label);
        Assert.Equal(46, course.Values[course.Peaks[0].At]);
        Assert.Null(Card(AirFactKind.Index, Reading(25)).Graph);
        Assert.Empty(Card(AirFactKind.Index, Reading(25)).Rows);
    }

    [Fact]
    public void S22404_steady_air_is_said_once_and_has_no_rows()
    {
        var index = Card(AirFactKind.Index, Reading(25), Hours(90, _ => 25));
        Assert.Equal("through Saturday", index.Context[^1].Ways[0]);
        Assert.Empty(index.Rows);
        Assert.NotNull(index.Graph);
        Assert.Empty(Card(AirFactKind.Pm25, Reading(pm25: 8), Hours(90, _ => 8)).Rows);
    }

    [Fact]
    public void S22405_a_pollutant_is_held_against_its_guide_over_the_guide_s_own_time()
    {
        // One hour of 40 is no day over 15; a day of 16 is.
        Assert.Equal("under the WHO guide of 15", Said(Card(AirFactKind.Pm25, Reading(pm25: 40), Hours(96, _ => 10)).Context));
        Assert.Equal("over the WHO guide of 15", Said(Card(AirFactKind.Pm25, Reading(pm25: 10), Hours(96, _ => 16)).Context));

        // Exactly the guide is not over it.
        Assert.Equal("under the WHO guide of 45", Said(Card(AirFactKind.Pm10, Reading(pm10: 45), Hours(96, _ => 45)).Context));

        // Ozone over eight hours in a row, not over the day.
        Assert.Equal("over the WHO guide of 100", Said(Card(AirFactKind.Ozone, Reading(ozone: 20), Hours(96, i => i is >= 2 and < 10 ? 110 : 20)).Context));
        Assert.Equal("under the WHO guide of 100", Said(Card(AirFactKind.Ozone, Reading(ozone: 20), Hours(96, i => i is >= 2 and < 6 ? 110 : 20)).Context));

        // Too few hours, or none: the guide alone, no judgement.
        Assert.Equal("guide 15", Said(Card(AirFactKind.Pm25, Reading(), Hours(5, _ => 40)).Context));
        Assert.Equal("guide 15", Said(Card(AirFactKind.Pm25, Reading()).Context));
        Assert.All(new[] { AirFactKind.Pm25, AirFactKind.Pm10, AirFactKind.Ozone }, k => Assert.Null(Card(k, Reading(pm25: 90, pm10: 90, ozone: 200)).Level));
    }

    [Fact]
    public void S22404_the_note_is_the_highest_ahead_or_how_low_it_goes_or_when_it_is_under_its_guide_again()
    {
        FactCard Pm(double now, Func<int, double> ahead) => Card(AirFactKind.Pm25, Reading(pm25: now), Hours(96, ahead));
        Assert.Equal(["19 on Friday", "19 on Fri"], Pm(7.7, i => i == 57 ? 19 : 8).Note!.Ways);
        Assert.Equal("9.8 tomorrow", Pm(7.7, i => i == 20 ? 9.8 : 8).Note!.Ways[0]);
        Assert.Equal("9.8 at 7 PM", Pm(7.7, i => i == 9 ? 9.8 : 8).Note!.Ways[0]);
        Assert.Equal("Down to 5.0 tomorrow", Pm(7.7, i => i == 20 ? 5 : 6).Note!.Ways[0]);

        // The hours end first: which way, never how far.
        Assert.Equal("rising", Pm(7.7, i => 8 + i).Note!.Ways[0]);
        Assert.Equal("falling", Pm(7.7, i => 7 - (i / 100.0)).Note!.Ways[0]);
        Assert.DoesNotContain(Rows(Card(AirFactKind.Index, Reading(25), Hours(96, i => 26 + i))), r => r.StartsWith("Highest", StringComparison.Ordinal));

        // Already at its highest and flat to the decimal it is written in: nothing to say.
        Assert.Null(Pm(7.7, _ => 7.7).Note);
        Assert.Null(Pm(7.7, _ => 7.72).Note);
        Assert.Equal(["under it on Friday", "under it on Fri"], Pm(40, i => i < 38 ? 40 : 8).Note!.Ways);
        Assert.Equal("under it tomorrow", Pm(40, i => i < 14 ? 40 : 8).Note!.Ways[0]);

        // Over it as far as the hours go: the highest again.
        Assert.Equal("60 on Friday", Pm(40, i => i == 57 ? 60 : 40).Note!.Ways[0]);
        Assert.Null(Card(AirFactKind.Pm25, Reading()).Note);
    }

    [Fact]
    public void S22404_today_s_row_never_repeats_the_hour_the_note_names()
    {
        var ozone = Card(AirFactKind.Ozone, Reading(ozone: 41), Hours(96, i => i == 3 ? 75 : i is > 8 and < 14 ? 30 : 50));
        Assert.Equal("75 at 1 PM", ozone.Note!.Ways[0]);
        Assert.Equal(["Later today: Down to 30 at 7 PM", "Tomorrow: Up to 50 at midnight"], Rows(ozone).Take(2));
        Assert.Equal("Later today: Up to 9.8 at 7 PM", Rows(Card(AirFactKind.Pm25, Reading(), Hours(96, i => i == 57 ? 19 : i == 9 ? 9.8 : 8))).First());

        // An hour of a day not begun, and none left of today.
        var late = new AirRecord(AirFactKind.Pm25, Reading(), Hours(96, _ => 12), AirQualityScale.European, new DateTimeOffset(2026, 12, 23, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc).Card();
        Assert.Equal(["Tomorrow", "Friday", "Saturday"], late.Rows.Select(r => r.Row.Name));
    }

    [Fact]
    public void S22408_a_pollen_says_its_level_its_count_and_where_high_begins()
    {
        var grass = Card(AirFactKind.Grass, Reading(pollen: Grass));
        Assert.Equal("12/m³", grass.Figures[0].Text);
        Assert.Equal("high from 50", grass.Context[^1].Ways[0]);
        Assert.Equal(["Other pollen: None in the air"], Rows(grass));

        // Under one grain is none, and lights nothing.
        var mugwort = Card(AirFactKind.Mugwort, Reading(pollen: Grass));
        Assert.Equal(("0/m³", "0", true), (mugwort.Figures[0].Text, mugwort.Dot!.Text, ((FactSteps)mugwort.Picture!).Quiet));
        Assert.Equal("moderate from 10", Assert.Single(mugwort.Context).Ways[0]);
        Assert.Equal(["Other pollen: Grass, moderate", "Counts as high: From 50"], Rows(mugwort));
        Assert.Equal("Counts as high: From 20", Rows(Card(AirFactKind.Ragweed, Reading(pollen: Grass))).Last());

        var high = Card(AirFactKind.Birch, Reading(pollen: [(PollenType.Birch, 140), (PollenType.Grass, 22)]));
        Assert.Equal(((ColourRole?)ColourRole.Caution, "Other pollen: Grass, moderate"), (high.Level!.Colour, Rows(high).First()));
    }

    [Fact]
    public void S22408_all_pollen_names_the_worst_then_the_next()
    {
        var one = Card(AirFactKind.Pollen, Reading(pollen: Grass));
        Assert.Equal(("12/m³", "only grass"), (one.Figures[0].Text, one.Context[0].Ways[0]));
        Assert.Equal(["Grass: High from 50/m³", "All other pollen: None"], Rows(one));

        var two = Card(AirFactKind.Pollen, Reading(pollen: [(PollenType.Birch, 140), (PollenType.Grass, 22), (PollenType.Olive, 0)]));
        Assert.Equal(("140/m³", "birch, then grass"), (two.Figures[0].Text, two.Context[0].Ways[0]));
        Assert.Equal(["Grass: Moderate, 22/m³", "All other pollen: None"], Rows(two));

        var none = Card(AirFactKind.Pollen, Reading(pollen: [(PollenType.Birch, 0)]));
        Assert.Equal("0/m³", none.Figures[0].Text);

        // [S-22411] It is said once.
        Assert.Empty(none.Context);
        Assert.Empty(none.Rows);
    }

    private static readonly string[] Weekdays = [.. new[] { NameWidth.Wide, NameWidth.Short }
        .SelectMany(width => Enum.GetValues<DayOfWeek>().Select(d => LocaleFormat.WeekdayName(Strings.Current, d, width))).OrderByDescending(n => n.Length)];

    /// <summary>A text without its numbers and its weekday.</summary>
    private static string Plain(string text)
        => System.Text.RegularExpressions.Regex.Replace(Weekdays.Aggregate(text, (t, day) => t.Replace(day, "day", StringComparison.Ordinal)), "[0-9]+([.,][0-9]+)*", "0");

    [Fact]
    public void S22410_a_card_stands_the_same_with_one_digit_and_with_three()
    {
        // Every hour ahead is higher than both readings and the highest is on Friday: only the readings differ.
        var ahead = Hours(96, i => i == 57 ? 300 : 200);
        foreach (var kind in new[] { AirFactKind.Pm25, AirFactKind.Pm10, AirFactKind.Ozone })
        {
            FactPlans.Same(Card(kind, Reading(pm25: 12, pm10: 12, ozone: 12), ahead), Card(kind, Reading(pm25: 188, pm10: 188, ozone: 188), ahead), Plain);
        }

        FactPlans.Same(Card(AirFactKind.Index, Reading(102)), Card(AirFactKind.Index, Reading(204)), Plain);
        FactPlans.Same(Card(AirFactKind.Birch, Reading(pollen: [(PollenType.Birch, 12)])), Card(AirFactKind.Birch, Reading(pollen: [(PollenType.Birch, 88)])), Plain);
    }

    [Fact]
    public void S22410_a_card_stands_the_same_on_every_day_of_the_week()
    {
        FactCard On(AirFactKind kind, int days)
        {
            var (now, hours) = (Now.AddDays(days), Hours(96, i => i >= 57 ? 46 : 22));
            var later = new AirHours([.. hours.Hours.Select(h => new AirHour(h.At.AddDays(days)) { EuropeanAqi = h.EuropeanAqi, UsAqi = h.UsAqi, Pm25 = h.Pm25, Pm10 = h.Pm10, Ozone = h.Ozone })]);
            return new AirRecord(kind, Reading(), later, AirQualityScale.European, now, TimeZoneInfo.Utc).Card();
        }

        foreach (var kind in AirFactRules.All.Where(AirFactRules.HasHours))
        {
            for (var day = 1; day < 7; day++)
            {
                FactPlans.Same(On(kind, 0), On(kind, day), Plain);
            }
        }
    }

    [Fact]
    public void S22409_a_reading_the_service_does_not_send_says_why()
    {
        var air = Reading(null, null, null, null, null);
        foreach (var kind in AirFactRules.All.Where(k => k != AirFactKind.Uv))
        {
            var card = Card(kind, air);
            var pollen = kind == AirFactKind.Pollen || AirFactRules.Pollen(kind) is not null;
            Assert.Equal(("--", pollen ? "Europe only" : "No value for this place"), (card.Figures[0].Text, Said(card.Off!)));
        }

        Assert.Equal("No connection", Said(AirRecord.Unread(AirFactKind.Uv, AirQualityScale.European, "No connection").Off!));
        Assert.Empty(AirRecord.Unread(AirFactKind.Uv, AirQualityScale.European, string.Empty).Off!);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22406_a_number_and_an_hour_are_the_app_s_formatter_s(Locale locale)
    {
        Assert.Equal(LocaleFormat.Number(locale, 7.7, 1), AirFactRules.Number(locale, AirFactKind.Pm25, 7.71));
        Assert.Equal(LocaleFormat.Integer(locale, 10), AirFactRules.Number(locale, AirFactKind.Pm25, 9.96));
        Assert.Equal(LocaleFormat.Integer(locale, 1234), AirFactRules.Number(locale, AirFactKind.Pm10, 1234.4));
        Assert.Equal(LocaleFormat.HourSaid(locale, 19), AirWords.Time(locale, new DateTimeOffset(2026, 12, 23, 19, 0, 0, TimeSpan.Zero)));
        Assert.Equal(AirFactsStr.AirFacts_Say_Midnight.Text(locale), AirWords.Time(locale, new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero)));
        Assert.Equal(AirFactsStr.AirFacts_Say_Noon.Text(locale), AirWords.Time(locale, new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero)));
        Assert.Equal(LocaleFormat.Time(locale, new TimeOnly(19, 30)), AirWords.Time(locale, new DateTimeOffset(2026, 12, 23, 19, 30, 0, TimeSpan.Zero)));
    }
}
