using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.AirFacts;

/// <summary>[S-22406] The phrases of the air facts, each a whole pattern and each value from the app's one formatter; the longest wording first.</summary>
public static class AirWords
{
    // ---- the widest values ([S-22410]) ------------------------------------------------------------------

    /// <summary>A phrase on the widest weekday, its name long, then short.</summary>
    private static FactWords WidestDay(Func<string, string> say) => new(say(HeldTime.Weekday(Strings.Current)), say(HeldTime.Weekday(Strings.Current, NameWidth.Short)));

    private static IEnumerable<AirBand> Bands => Enum.GetValues<AirBand>();

    // ---- names -----------------------------------------------------------------------------------------

    /// <summary>What a card calls itself, the longest first; the index by the scale its number is on where there is room for it.</summary>
    public static IReadOnlyList<string> Names(AirFactKind kind, AirQualityScale scale) => kind switch
    {
        AirFactKind.Index => [AirFactsStr.AirFacts_Name_IndexOn.Format(("index", Scale(scale))), Air(scale)],
        AirFactKind.Uv => [AirFactsStr.Online_Air_Uv.Text(), AirFactsStr.AirFacts_Tag_Uv.Text()],
        AirFactKind.Pm25 => [AirFactsStr.AirFacts_Name_Pm25.Text(), AirFactsStr.Online_Air_Pm25.Text()],
        AirFactKind.Pm10 => [AirFactsStr.AirFacts_Name_Pm10.Text(), AirFactsStr.Online_Air_Pm10.Text()],
        AirFactKind.Ozone => [AirFactsStr.Online_Air_Ozone.Text()],
        AirFactKind.Pollen => [AirFactsStr.Online_Air_Pollen.Text()],
        _ => [AirKinds.Of(kind.ToString()).Label.Text(), Pollen(AirFactRules.Pollen(kind)!.Value)],
    };

    /// <summary>The same in a word or two, for a card under 100 wide.</summary>
    public static IReadOnlyList<string> Tags(AirFactKind kind, AirQualityScale scale) => kind switch
    {
        AirFactKind.Index => [Air(scale), AirFactsStr.AirFacts_Tag_Index.Text()],
        AirFactKind.Uv => [AirFactsStr.AirFacts_Tag_Uv.Text()],
        AirFactKind.Ozone or AirFactKind.Pollen => Names(kind, scale),
        _ => [Names(kind, scale)[^1]],
    };

    /// <summary>A pollen in one word: "Grass".</summary>
    public static string Pollen(PollenType type) => (type switch
    {
        PollenType.Alder => AirFactsStr.Online_Air_PollenType_Alder,
        PollenType.Birch => AirFactsStr.Online_Air_PollenType_Birch,
        PollenType.Grass => AirFactsStr.Online_Air_PollenType_Grass,
        PollenType.Mugwort => AirFactsStr.Online_Air_PollenType_Mugwort,
        PollenType.Olive => AirFactsStr.Online_Air_PollenType_Olive,
        _ => AirFactsStr.Online_Air_PollenType_Ragweed,
    }).Text();

    /// <summary>The air by the scale it is told on: "EU air".</summary>
    private static string Air(AirQualityScale scale) => (scale == AirQualityScale.Us ? AirFactsStr.AirFacts_Tag_IndexUs : AirFactsStr.AirFacts_Tag_IndexEu).Text();

    /// <summary>What the index's number is, as the air card names it: "EU index", "US index".</summary>
    public static string Scale(AirQualityScale scale) => (scale == AirQualityScale.Us ? AirFactsStr.AirFacts_Say_IndexUs : AirFactsStr.AirFacts_Say_IndexEu).Text();

    // ---- days and hours --------------------------------------------------------------------------------

    /// <summary>An hour of the forecast in a sentence, as the weather says it: "7 PM", "19:00", "noon", "midnight"; its time where the clock is not on the hour.</summary>
    public static string Time(Locale locale, DateTimeOffset at)
        => at.Minute != 0 ? LocaleFormat.Time(locale, TimeOnly.FromDateTime(at.DateTime))
            : at.Hour switch
            {
                0 => AirFactsStr.AirFacts_Say_Midnight.Text(locale),
                12 => AirFactsStr.AirFacts_Say_Noon.Text(locale),
                _ => LocaleFormat.HourSaid(locale, at.Hour),
            };

    /// <summary>The widest <see cref="Time"/>s on the hour: the widest number, the widest word.</summary>
    public static IReadOnlyList<string> WidestHours
        => [HeldTime.HourSaid(Strings.Current), HeldTime.Widest([AirFactsStr.AirFacts_Say_Midnight.Text(), AirFactsStr.AirFacts_Say_Noon.Text()])];

    /// <summary>A coming day by name, as a row's: "Tomorrow", "Friday".</summary>
    public static string Day(DateOnly day, DateOnly today) => day.DayNumber - today.DayNumber == 1 ? Str.Common_Tomorrow.Text() : Weekday(day, NameWidth.Wide);

    /// <summary>"Fri".</summary>
    public static string Weekday(DateOnly day, NameWidth width = NameWidth.Short) => LocaleFormat.WeekdayName(Strings.Current, day.DayOfWeek, width);

    // [S-22403] The air card's words for how long and what follows, over the one rule they share (AirOutlook).

    /// <summary>How long the band holds, a piece of the context: "until Friday evening", "until Fri", "through Saturday", "all week"; none where nothing held says so.</summary>
    public static FactWords? Holds(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        if (HoldWays(air) is not { Count: > 0 } ways)
        {
            return null;
        }

        return new FactWords(ways)
        {
            Held = air.End is null
                ? [WidestDay(day => AirFactsStr.AirFacts_Say_Through.Format(("when", day)))]
                : [new FactWords([.. new[]
                {
                    HeldTime.Widest(new[] { AirFactsStr.AirFacts_When_DayMorning, AirFactsStr.AirFacts_When_DayAfternoon, AirFactsStr.AirFacts_When_DayEvening, AirFactsStr.AirFacts_When_DayNight }
                        .Select(part => part.Format(("day", HeldTime.Weekday(Strings.Current))))),
                    HeldTime.Weekday(Strings.Current),
                    HeldTime.Weekday(Strings.Current, NameWidth.Short),
                }.Select(when => AirFactsStr.AirFacts_Say_Until.Format(("when", when)))])],
        };
    }

    private static IReadOnlyList<string> HoldWays(AirOutlook air)
    {
        return air.End is { } end ? Distinct(new[] { When(end), WhenShort(end, NameWidth.Wide), WhenShort(end, NameWidth.Short) }.Select(when => AirFactsStr.AirFacts_Say_Until.Format(("when", when))))
            : air.Week ? [AirFactsStr.AirFacts_Say_Week.Text()]
            : air.Through is { } day ? Distinct(new[] { NameWidth.Wide, NameWidth.Short }.Select(width => AirFactsStr.AirFacts_Say_Through.Format(("when",
                day.DayNumber - DateOnly.FromDateTime(air.Now).DayNumber == 1 ? AirFactsStr.AirFacts_When_Tomorrow.Text() : Weekday(day, width)))))
            : [];
    }

    /// <summary>What follows it: "then moderate"; null without a change.</summary>
    public static FactWords? Follows(AirOutlook air)
    {
        ArgumentNullException.ThrowIfNull(air);
        string Say(AirBand band) => AirFactsStr.AirFacts_Say_ThenBand.Format(("band", Within(air.Scale, band)));
        return air.Until is null ? null : new FactWords(Say(air.Next)) { Held = [.. Bands.Select(b => new FactWords(Say(b)))] };
    }

    private static string When(AirMoment moment)
    {
        var day = Weekday(moment.Day, NameWidth.Wide);
        return (moment.Part, moment.DaysAway) switch
        {
            (AirDayPart.Time, _) => Time(Strings.Current, new DateTimeOffset(moment.At, TimeSpan.Zero)),
            (AirDayPart.Tonight, _) => AirFactsStr.AirFacts_When_Tonight.Text(),
            (AirDayPart.Morning, 1) => AirFactsStr.AirFacts_When_TomorrowMorning.Text(),
            (AirDayPart.Afternoon, 1) => AirFactsStr.AirFacts_When_TomorrowAfternoon.Text(),
            (AirDayPart.Evening, 1) => AirFactsStr.AirFacts_When_TomorrowEvening.Text(),
            (AirDayPart.Night, 1) => AirFactsStr.AirFacts_When_TomorrowNight.Text(),
            (AirDayPart.Morning, _) => AirFactsStr.AirFacts_When_DayMorning.Format(("day", day)),
            (AirDayPart.Afternoon, _) => AirFactsStr.AirFacts_When_DayAfternoon.Format(("day", day)),
            (AirDayPart.Evening, _) => AirFactsStr.AirFacts_When_DayEvening.Format(("day", day)),
            _ => AirFactsStr.AirFacts_When_DayNight.Format(("day", day)),
        };
    }

    private static string WhenShort(AirMoment moment, NameWidth width) => moment switch
    {
        { Part: AirDayPart.Time or AirDayPart.Tonight } => When(moment),
        { DaysAway: 1 } => AirFactsStr.AirFacts_When_Tomorrow.Text(),
        _ => Weekday(moment.Day, width),
    };

    /// <summary>A band's one short word as it stands inside a sentence.</summary>
    private static string Within(AirQualityScale scale, AirBand band) => (scale == AirQualityScale.Us
        ? band switch
        {
            AirBand.Best => AirFactsStr.AirFacts_In_Us0,
            AirBand.Second => AirFactsStr.AirFacts_In_Us1,
            AirBand.Third => AirFactsStr.AirFacts_In_Us2,
            AirBand.Fourth => AirFactsStr.AirFacts_In_Us3,
            AirBand.Fifth => AirFactsStr.AirFacts_In_Us4,
            _ => AirFactsStr.AirFacts_In_Us5,
        }
        : band switch
        {
            AirBand.Best => AirFactsStr.AirFacts_In_Eu0,
            AirBand.Second => AirFactsStr.AirFacts_In_Eu1,
            AirBand.Third => AirFactsStr.AirFacts_In_Eu2,
            AirBand.Fourth => AirFactsStr.AirFacts_In_Eu3,
            AirBand.Fifth => AirFactsStr.AirFacts_In_Eu4,
            _ => AirFactsStr.AirFacts_In_Eu5,
        }).Text();

    /// <summary>A value and when: "75 at 1 PM", "19 tomorrow", "19 on Friday", "19 on Fri"; <paramref name="down"/>: "Down to 8 on Friday".</summary>
    public static FactWords Peak(string value, string widest, DateTimeOffset at, DateOnly today, bool down)
        => new(PeakWays(value, at, today, down))
        {
            Held = [WidestDay(name => (down ? AirFactsStr.AirFacts_Say_DownOn : AirFactsStr.AirFacts_Say_PeakOn).Format(("value", widest), ("day", name)))],
        };

    private static IReadOnlyList<string> PeakWays(string value, DateTimeOffset at, DateOnly today, bool down)
    {
        var day = AirAhead.On(at);
        return Distinct((day.DayNumber - today.DayNumber) switch
        {
            0 => [(down ? AirFactsStr.AirFacts_Say_DownAt : AirFactsStr.AirFacts_Say_PeakAt).Format(("value", value), ("time", Time(Strings.Current, at)))],
            1 => [(down ? AirFactsStr.AirFacts_Say_DownTomorrow : AirFactsStr.AirFacts_Say_PeakTomorrow).Format(("value", value)), On(NameWidth.Short)],
            _ => [On(NameWidth.Wide), On(NameWidth.Short)],
        });

        string On(NameWidth width) => (down ? AirFactsStr.AirFacts_Say_DownOn : AirFactsStr.AirFacts_Say_PeakOn).Format(("value", value), ("day", Weekday(day, width)));
    }

    /// <summary>"Under it tomorrow", "Under it on Sunday": when a pollutant over its guide is back under it.</summary>
    public static FactWords Back(DateOnly day, DateOnly today)
        => new(BackWays(day, today)) { Held = [WidestDay(name => AirFactsStr.AirFacts_Say_Back.Format(("day", name)))] };

    private static IReadOnlyList<string> BackWays(DateOnly day, DateOnly today)
        => day.DayNumber - today.DayNumber == 1
            ? [AirFactsStr.AirFacts_Say_BackTomorrow.Text()]
            : Distinct([AirFactsStr.AirFacts_Say_Back.Format(("day", Weekday(day, NameWidth.Wide))), AirFactsStr.AirFacts_Say_Back.Format(("day", Weekday(day)))]);

    /// <summary>[S-21234] The highest index ahead and when, as the air card says it: "46 on Friday, 7 PM", "46, Fri 7 PM", "46, Fri".</summary>
    public static IReadOnlyList<string> Highest(string index, DateTimeOffset at, DateOnly today)
    {
        var day = AirAhead.On(at);
        var (brief, time) = (Weekday(day), Time(Strings.Current, at));
        string Short() => AirFactsStr.AirFacts_Say_HighestShort.Format(("index", index), ("day", brief), ("time", time));
        string Least() => AirFactsStr.AirFacts_Say_HighestLeast.Format(("index", index), ("day", brief));
        return (day.DayNumber - today.DayNumber) switch
        {
            0 => [AirFactsStr.AirFacts_Say_HighestToday.Format(("index", index), ("time", time)), AirFactsStr.AirFacts_Say_HighestTime.Format(("index", index), ("time", time))],
            1 => [AirFactsStr.AirFacts_Say_HighestTomorrow.Format(("index", index), ("time", time)), Short(), Least()],
            _ => [AirFactsStr.AirFacts_Say_HighestDay.Format(("index", index), ("day", Weekday(day, NameWidth.Wide)), ("time", time)), Short(), Least()],
        };
    }

    public static IReadOnlyList<string> Distinct(IEnumerable<string> wordings) => [.. wordings.Distinct(StringComparer.Ordinal)];
}
