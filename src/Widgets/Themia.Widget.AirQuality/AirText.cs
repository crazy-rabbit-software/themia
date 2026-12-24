using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Widget.AirQuality;

/// <summary>[S-5104] [S-21232] The words of the air card: the bands, the moments, the sentences, each a whole pattern of its own.</summary>
public static class AirText
{
    /// <summary>What stands for a reading that is not there.</summary>
    public const string Missing = "--";

    /// <summary>[S-21232] The word and its number together: "Fair 25".</summary>
    public static string Reading(string band, string index) => AirQualityStr.Online_Air_Say_Reading.Format(("band", band), ("index", index));

    /// <summary>[S-5104] A band's official name on its scale, for the tooltip; the card says <see cref="Short"/> everywhere.</summary>
    public static string Band(AirQualityScale scale, AirBand band) => (scale == AirQualityScale.Us
        ? band switch
        {
            AirBand.Best => AirQualityStr.Online_Air_Us_Band0,
            AirBand.Second => AirQualityStr.Online_Air_Us_Band1,
            AirBand.Third => AirQualityStr.Online_Air_Us_Band2,
            AirBand.Fourth => AirQualityStr.Online_Air_Us_Band3,
            AirBand.Fifth => AirQualityStr.Online_Air_Us_Band4,
            _ => AirQualityStr.Online_Air_Us_Band5,
        }
        : band switch
        {
            AirBand.Best => AirQualityStr.Online_Air_Eu_Band0,
            AirBand.Second => AirQualityStr.Online_Air_Eu_Band1,
            AirBand.Third => AirQualityStr.Online_Air_Eu_Band2,
            AirBand.Fourth => AirQualityStr.Online_Air_Eu_Band3,
            AirBand.Fifth => AirQualityStr.Online_Air_Eu_Band4,
            _ => AirQualityStr.Online_Air_Eu_Band5,
        }).Text();

    /// <summary>[S-21232] A band as the card names it: its official name, one short word where that is long.</summary>
    public static string Short(AirQualityScale scale, AirBand band) => (scale, band) switch
    {
        (AirQualityScale.Us, AirBand.Third) => AirQualityStr.Online_Air_Us_Short2.Text(),
        (AirQualityScale.Us, AirBand.Fifth) => AirQualityStr.Online_Air_Us_Short4.Text(),
        (not AirQualityScale.Us, AirBand.Worst) => AirQualityStr.Online_Air_Eu_Short5.Text(),
        _ => Band(scale, band),
    };

    /// <summary>[S-21232] The same word (<see cref="Short"/>) as it stands inside a sentence.</summary>
    public static string Within(AirQualityScale scale, AirBand band) => (scale == AirQualityScale.Us
        ? band switch
        {
            AirBand.Best => AirQualityStr.Online_Air_Us_In0,
            AirBand.Second => AirQualityStr.Online_Air_Us_In1,
            AirBand.Third => AirQualityStr.Online_Air_Us_In2,
            AirBand.Fourth => AirQualityStr.Online_Air_Us_In3,
            AirBand.Fifth => AirQualityStr.Online_Air_Us_In4,
            _ => AirQualityStr.Online_Air_Us_In5,
        }
        : band switch
        {
            AirBand.Best => AirQualityStr.Online_Air_Eu_In0,
            AirBand.Second => AirQualityStr.Online_Air_Eu_In1,
            AirBand.Third => AirQualityStr.Online_Air_Eu_In2,
            AirBand.Fourth => AirQualityStr.Online_Air_Eu_In3,
            AirBand.Fifth => AirQualityStr.Online_Air_Eu_In4,
            _ => AirQualityStr.Online_Air_Eu_In5,
        }).Text();

    /// <summary>[S-21233] What the number is: "EU index", "US index".</summary>
    public static string IndexName(AirQualityScale scale)
        => (scale == AirQualityScale.Us ? AirQualityStr.Online_Air_Index_Us : AirQualityStr.Online_Air_Index_Eu).Text();

    /// <summary>[S-21233] The same under its figure where the line beside it needs the room: "EU", "US".</summary>
    public static string IndexShort(AirQualityScale scale)
        => (scale == AirQualityScale.Us ? AirQualityStr.Online_Air_Index_UsShort : AirQualityStr.Online_Air_Index_EuShort).Text();

    /// <summary>An index as a whole number, as both agencies publish it.</summary>
    public static string Index(double value) => LocaleFormat.Integer((long)Math.Round(value, MidpointRounding.AwayFromZero));

    // ---- moments ---------------------------------------------------------------------------------------

    private static string Time(DateTime at) => Time(Strings.Current, at);

    /// <summary>[S-21231] An hour of the forecast as every widget writes a full hour ("7 PM"), its time where the place's clock is not on the hour.</summary>
    public static string Time(Locale locale, DateTime at)
        => at.Minute == 0 ? LocaleFormat.HourSaid(locale, at.Hour) : LocaleFormat.Time(locale, TimeOnly.FromDateTime(at));

    private static string Weekday(DateOnly day, NameWidth width = NameWidth.Wide) => LocaleFormat.WeekdayName(Strings.Current, day.DayOfWeek, width);

    /// <summary>[S-21231] A moment by its part of the day: "3 PM", "tonight", "tomorrow morning", "Friday evening".</summary>
    public static string When(AirMoment moment) => (moment.Part, moment.DaysAway) switch
    {
        (AirDayPart.Time, _) => Time(moment.At),
        (AirDayPart.Tonight, _) => AirQualityStr.Online_Air_When_Tonight.Text(),
        (AirDayPart.Morning, 1) => AirQualityStr.Online_Air_When_TomorrowMorning.Text(),
        (AirDayPart.Afternoon, 1) => AirQualityStr.Online_Air_When_TomorrowAfternoon.Text(),
        (AirDayPart.Evening, 1) => AirQualityStr.Online_Air_When_TomorrowEvening.Text(),
        (AirDayPart.Night, 1) => AirQualityStr.Online_Air_When_TomorrowNight.Text(),
        (AirDayPart.Morning, _) => AirQualityStr.Online_Air_When_DayMorning.Format(("day", Weekday(moment.Day))),
        (AirDayPart.Afternoon, _) => AirQualityStr.Online_Air_When_DayAfternoon.Format(("day", Weekday(moment.Day))),
        (AirDayPart.Evening, _) => AirQualityStr.Online_Air_When_DayEvening.Format(("day", Weekday(moment.Day))),
        _ => AirQualityStr.Online_Air_When_DayNight.Format(("day", Weekday(moment.Day))),
    };

    /// <summary>[S-21231] The same by its day alone: "tomorrow", "Friday"; today as <see cref="When"/>.</summary>
    public static string WhenShort(AirMoment moment, NameWidth width = NameWidth.Wide) => moment switch
    {
        { Part: AirDayPart.Time or AirDayPart.Tonight } => When(moment),
        { DaysAway: 1 } => AirQualityStr.Online_Air_When_Tomorrow.Text(),
        _ => Weekday(moment.Day, width),
    };

    /// <summary>
    /// [S-21232] What in the card's words changes with the day alone, each with the widest that could stand there, the longest part first: the
    /// moment for the longest part of the longest weekday, the weekday, its short name, an hour. The card's form is chosen by those
    /// (<see cref="Sdk.Kit.AnswerText.Held"/>), so it is the same on a Friday and on a Wednesday.
    /// </summary>
    public static IReadOnlyList<(string Part, string Widest)> Held(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        var locale = Strings.Current;
        if (air.End is { Part: AirDayPart.Time } hour)
        {
            return [(When(hour), HeldTime.HourSaid(locale))];
        }

        if ((air.End?.Day ?? air.Through) is not { } day || air.End is { Part: AirDayPart.Tonight })
        {
            return [];
        }

        AirDayPart[] parts = [AirDayPart.Morning, AirDayPart.Afternoon, AirDayPart.Evening, AirDayPart.Night];
        List<(string, string)> held = [];
        if (air.End is { } end)
        {
            var longest = end.DaysAway == 1 ? day : Enumerable.Range(0, 7).Select(day.AddDays).First(d => d.DayOfWeek == HeldTime.WeekdayOf(locale));
            held.Add((When(end), HeldTime.Widest(parts.Select(part => When(end with { Day = longest, Part = part })))));
        }

        if (day.DayNumber - DateOnly.FromDateTime(air.Now).DayNumber != 1)
        {
            held.Add((Weekday(day), HeldTime.Weekday(locale)));
            held.Add((Weekday(day, NameWidth.Short), HeldTime.Weekday(locale, NameWidth.Short)));
        }

        return held;
    }

    // ---- the sentence and its line ----------------------------------------------------------------------

    /// <summary>
    /// [S-21232] The answer: how the air is and to which day ("Fair until Friday", "Fair through Saturday"); the time of day is its line's
    /// (<see cref="Coming"/>). <paramref name="named"/>: no title bar says what it is about, so the sentence does ("Air is fair until Friday").
    /// </summary>
    public static string Answer(AirOutlook air, bool named)
    {
        ArgumentNullException.ThrowIfNull(air);
        var band = named ? Within(air.Scale, air.Band) : Short(air.Scale, air.Band);
        return air.End is { } end ? (named ? AirQualityStr.Online_Air_Say_AirUntil : AirQualityStr.Online_Air_Say_Until).Format(("band", band), ("when", WhenShort(end)))
            : air.Week ? (named ? AirQualityStr.Online_Air_Say_AirWeek : AirQualityStr.Online_Air_Say_Week).Format(("band", band))
            : air.Through is { } day ? (named ? AirQualityStr.Online_Air_Say_AirThrough : AirQualityStr.Online_Air_Say_Through).Format(("band", band), ("when", DayWithin(day, air.Now)))
            : Bare(air, named);
    }

    /// <summary>[S-21232] The answer without how long it holds: "Air is fair"; under a title bar "Fair".</summary>
    public static string Bare(AirOutlook air, bool named)
    {
        ArgumentNullException.ThrowIfNull(air);
        return named ? AirQualityStr.Online_Air_Say_Air.Format(("band", Within(air.Scale, air.Band))) : Short(air.Scale, air.Band);
    }

    /// <summary>[S-21232] The shortest sentence that names its subject, for a long band beside its figure: "Hazardous air".</summary>
    public static string Least(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        return AirQualityStr.Online_Air_Say_AirLeast.Format(("band", Short(air.Scale, air.Band)));
    }

    /// <summary>[S-21232] How long, as a line of its own: "Until Friday evening", "Until Friday", "Until Fri", "Through Saturday", "All week"; none where nothing says so.</summary>
    public static IReadOnlyList<string> Ends(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        return air.End is { } end ? Distinct(new[] { When(end), WhenShort(end), WhenShort(end, NameWidth.Short) }.Select(when => AirQualityStr.Online_Air_Say_UntilWhen.Format(("when", when))))
            : air.Week ? [AirQualityStr.Online_Air_Say_WeekLine.Text()]
            : air.Through is { } day ? Distinct(new[] { NameWidth.Wide, NameWidth.Short }.Select(width => AirQualityStr.Online_Air_Say_ThroughWhen.Format(("when", DayWithin(day, air.Now, width)))))
            : [];
    }

    /// <summary>[S-21232] The same on lines of its own in a card too narrow for one: "Until", "Friday"; "Through", "Sunday"; "All week".</summary>
    public static IReadOnlyList<IReadOnlyList<string>> EndsStacked(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        NameWidth[] widths = [NameWidth.Wide, NameWidth.Short];
        return air.End is { } end ? [[AirQualityStr.Online_Air_Say_UntilLabel.Text()], Distinct(widths.Select(width => WhenShort(end, width)))]
            : air.Week ? [Ends(air)]
            : air.Through is { } day ? [[AirQualityStr.Online_Air_Say_ThroughLabel.Text()], Distinct(widths.Select(width => DayWithin(day, air.Now, width)))]
            : [];
    }

    /// <summary>A coming day inside a sentence: "tomorrow", "Saturday".</summary>
    private static string DayWithin(DateOnly day, DateTime now, NameWidth width = NameWidth.Wide)
        => day.DayNumber - DateOnly.FromDateTime(now).DayNumber == 1 ? AirQualityStr.Online_Air_When_Tomorrow.Text() : Weekday(day, width);

    /// <summary>
    /// [S-21232] The sentence's line, one wording in every form: what comes and when ("Moderate on Friday evening"), only what where the
    /// sentence has said the whole moment ("until tonight") or no more fits ("Then moderate"); air that stays as it is how high its index
    /// goes ("Up to 30"), nothing where it goes no higher than now; with no hours to say either the worst pollen, else the UV.
    /// </summary>
    public static IReadOnlyList<string> Coming(AirOutlook air, AirReading reading)
    {
        ArgumentNullException.ThrowIfNull(air);
        if (air.End is not { } end)
        {
            // An index that never leaves the reading's is on the card already.
            return Stays(air) is not { } top ? Aside(reading)
                : Math.Round(top, MidpointRounding.AwayFromZero) > Math.Round(air.Index, MidpointRounding.AwayFromZero) ? [AirQualityStr.Online_Air_Say_UpTo.Format(("index", Index(top)))]
                : [];
        }

        var then = AirQualityStr.Online_Air_Say_Then.Format(("band", Within(air.Scale, air.Next)));
        return When(end) == WhenShort(end) ? [then] : [Turns(air, end, When(end)), then];
    }

    /// <summary>[S-21232] What comes on two lines, for a card too narrow for one: "Then", "moderate"; none where nothing changes.</summary>
    public static IReadOnlyList<string> ComingStacked(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        return air.End is null ? [] : [AirQualityStr.Online_Air_Say_ThenLabel.Text(), Within(air.Scale, air.Next)];
    }

    /// <summary>
    /// [S-21232] The line under a sentence too narrow for its end, which it says instead: with fine air what comes and when ("Moderate on
    /// Friday evening", "Moderate on Fri"; "Fair at 11 AM", "Fair, 11 AM"), so that no larger card drops what a strip says; with bad air how long ("Until tonight").
    /// </summary>
    public static IReadOnlyList<string> Narrow(AirOutlook air, AirReading reading)
    {
        ArgumentNullException.ThrowIfNull(air);
        return air.End is { } end && AirQualityRules.Tone(air.Band) == AirTone.Good
                ? Distinct([.. new[] { When(end), WhenShort(end), WhenShort(end, NameWidth.Short) }.Select(when => Turns(air, end, when)), .. end.Part == AirDayPart.Time ? [AirQualityStr.Online_Air_Say_AtTimeShort.Format(("band", Short(air.Scale, air.Next)), ("time", When(end)))] : Array.Empty<string>()])
            : Ends(air) is { Count: > 0 } ends ? ends
            : Coming(air, reading);
    }

    /// <summary>The highest index of hours that say the air stays as it is for days; null where it changes, or they reach no further than today.</summary>
    public static double? Stays(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        return air.End is null && (air.Week || air.Through is not null) ? air.Highest?.Index : null;
    }

    /// <summary>What comes and when, <paramref name="when"/> being how <paramref name="end"/> is said: "Fair at 3 PM", "Moderate tonight", "Moderate on Friday".</summary>
    private static string Turns(AirOutlook air, AirMoment end, string when)
    {
        var band = Short(air.Scale, air.Next);
        return end switch
        {
            { Part: AirDayPart.Time } => AirQualityStr.Online_Air_Say_AtTime.Format(("band", band), ("time", when)),
            { Part: AirDayPart.Tonight } or { DaysAway: 1 } => AirQualityStr.Online_Air_Say_Soon.Format(("band", band), ("when", when)),
            _ => AirQualityStr.Online_Air_Say_OnDay.Format(("band", band), ("when", when)),
        };
    }

    /// <summary>What the reading says beside the index: its worst pollen, else its UV; nothing where it holds neither.</summary>
    private static IReadOnlyList<string> Aside(AirReading reading) => Besides(reading).FirstOrDefault() ?? [];

    /// <summary>[S-21232] Everything the reading says beside the index, a line each: "Grass pollen moderate", "UV Low, 1".</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Besides(AirReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        List<IReadOnlyList<string>> lines = [];
        if (AirQualityRules.Pollen(reading) is [var worst, ..])
        {
            var says = worst.Level switch
            {
                PollenLevel.High => AirQualityStr.Online_Air_PollenSay_High,
                PollenLevel.Moderate => AirQualityStr.Online_Air_PollenSay_Moderate,
                _ => AirQualityStr.Online_Air_PollenSay_Low,
            };
            lines.Add([says.Format(("pollen", Pollen(worst.Type))), says.Format(("pollen", PollenShort(worst.Type)))]);
        }

        if (reading.Uv is { } uv)
        {
            lines.Add([AirQualityStr.Online_Air_Say_Uv.Format(("level", Uv(uv)))]);
        }

        return lines;
    }

    // ---- the facts --------------------------------------------------------------------------------------

    /// <summary>[S-5105] The UV's word and its number: "Low, 1".</summary>
    public static string Uv(double index) => AirQualityStr.Online_Air_Fact_UvValue.Format(("level", UvWord(index)), ("index", Index(index)));

    /// <summary>[S-5105] The UV's word alone: "Low".</summary>
    public static string UvWord(double index) => (AirQualityRules.Uv(index) switch
    {
        UvLevel.Low => AirQualityStr.Online_Air_UvLevel_Low,
        UvLevel.Moderate => AirQualityStr.Online_Air_UvLevel_Moderate,
        UvLevel.High => AirQualityStr.Online_Air_UvLevel_High,
        UvLevel.VeryHigh => AirQualityStr.Online_Air_UvLevel_VeryHigh,
        _ => AirQualityStr.Online_Air_UvLevel_Extreme,
    }).Text();

    /// <summary>[S-5106] A pollen by name: "Grass pollen".</summary>
    public static string Pollen(PollenType type) => (type switch
    {
        PollenType.Alder => AirQualityStr.Online_Air_PollenType_Alder,
        PollenType.Birch => AirQualityStr.Online_Air_PollenType_Birch,
        PollenType.Grass => AirQualityStr.Online_Air_PollenType_Grass,
        PollenType.Mugwort => AirQualityStr.Online_Air_PollenType_Mugwort,
        PollenType.Olive => AirQualityStr.Online_Air_PollenType_Olive,
        _ => AirQualityStr.Online_Air_PollenType_Ragweed,
    }).Text();

    /// <summary>[S-5106] The same in one word, for a row too narrow for it: "Grass".</summary>
    public static string PollenShort(PollenType type) => (type switch
    {
        PollenType.Alder => AirQualityStr.Online_Air_PollenName_Alder,
        PollenType.Birch => AirQualityStr.Online_Air_PollenName_Birch,
        PollenType.Grass => AirQualityStr.Online_Air_PollenName_Grass,
        PollenType.Mugwort => AirQualityStr.Online_Air_PollenName_Mugwort,
        PollenType.Olive => AirQualityStr.Online_Air_PollenName_Olive,
        _ => AirQualityStr.Online_Air_PollenName_Ragweed,
    }).Text();

    /// <summary>[S-5106] How much of it is in the air.</summary>
    public static string Level(PollenLevel level) => (level switch
    {
        PollenLevel.High => AirQualityStr.Online_Air_PollenLevel_High,
        PollenLevel.Moderate => AirQualityStr.Online_Air_PollenLevel_Moderate,
        PollenLevel.Low => AirQualityStr.Online_Air_PollenLevel_Low,
        _ => AirQualityStr.Online_Air_Fact_NoPollen,
    }).Text();

    /// <summary>[S-21234] The highest index ahead and when: "Moderate, 46 on Friday, 7 PM", then shorter: the day before the band, down to its number and day.</summary>
    public static IReadOnlyList<string> Highest(AirOutlook air, AirPoint top)
    {
        ArgumentNullException.ThrowIfNull(air);
        var day = DateOnly.FromDateTime(top.At);
        var away = day.DayNumber - DateOnly.FromDateTime(air.Now).DayNumber;
        var (band, index, time) = (Short(air.Scale, AirQualityRules.Band(air.Scale, top.Index)), Index(top.Index), Time(top.At));
        return away switch
        {
            0 =>
            [
                AirQualityStr.Online_Air_Fact_HighestLongToday.Format(("band", band), ("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestBandToday.Format(("band", band), ("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestToday.Format(("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestTime.Format(("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestLeastToday.Format(("index", index)),
            ],
            1 =>
            [
                AirQualityStr.Online_Air_Fact_HighestLongTomorrow.Format(("band", band), ("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestBand.Format(("band", band), ("index", index), ("day", Weekday(day, NameWidth.Short)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestTomorrow.Format(("index", index), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestShort.Format(("index", index), ("day", Weekday(day, NameWidth.Short)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestLeast.Format(("index", index), ("day", Weekday(day, NameWidth.Short))),
            ],
            _ =>
            [
                AirQualityStr.Online_Air_Fact_HighestLong.Format(("band", band), ("index", index), ("day", Weekday(day)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestBand.Format(("band", band), ("index", index), ("day", Weekday(day, NameWidth.Short)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestDay.Format(("index", index), ("day", Weekday(day)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestShort.Format(("index", index), ("day", Weekday(day, NameWidth.Short)), ("time", time)),
                AirQualityStr.Online_Air_Fact_HighestLeast.Format(("index", index), ("day", Weekday(day, NameWidth.Short))),
            ],
        };
    }

    /// <summary>[S-21234] A day by name: "Today", "Tomorrow", "Friday".</summary>
    public static string Day(DateOnly day, DateTime now) => (day.DayNumber - DateOnly.FromDateTime(now).DayNumber) switch
    {
        0 => Str.Common_Today.Text(),
        1 => Str.Common_Tomorrow.Text(),
        _ => Weekday(day),
    };

    /// <summary>[S-21234] The same shorter: "Fri"; today has no shorter word.</summary>
    public static string? DayShort(DateOnly day, DateTime now) => day == DateOnly.FromDateTime(now) ? null : Weekday(day, NameWidth.Short);

    /// <summary>[S-21234] A day's worst: "Moderate, up to 46", "Moderate, 46".</summary>
    public static IReadOnlyList<string> Worst(AirQualityScale scale, double index)
    {
        var band = AirQualityRules.Band(scale, index);
        return
        [
            AirQualityStr.Online_Air_Fact_DayWorst.Format(("band", Short(scale, band)), ("index", Index(index))),
            AirQualityStr.Online_Air_Fact_DayWorstShort.Format(("band", Short(scale, band)), ("index", Index(index))),
        ];
    }

    private static IReadOnlyList<string> Distinct(IEnumerable<string> wordings) => [.. wordings.Distinct(StringComparer.Ordinal)];
}
