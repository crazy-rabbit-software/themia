using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.WeatherNow;

/// <summary>[S-21191] What the card is told: the reading, the hours where they are held, the scale, the moment and the clock it is read by.</summary>
public sealed record NowSky(CurrentWeather Reading, WeatherHours? Hours, TemperatureUnit Unit, DateTimeOffset Now, TimeZoneInfo Zone, Locale Locale)
{
    public DateTime Local => At(Now);

    public DateOnly Today => DateOnly.FromDateTime(Local);

    /// <summary>The place's clock at <paramref name="moment"/>.</summary>
    public DateTime At(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Zone).DateTime;

    /// <summary>The held day of <paramref name="ahead"/> days from today, or null; by its date, so an answer kept over midnight names no wrong day.</summary>
    public ForecastDay? Day(int ahead) => Reading.Days.FirstOrDefault(d => d.Day == Today.AddDays(ahead));

    /// <summary>The hours still running or to come, in order: one ends at its stamp.</summary>
    public IReadOnlyList<WeatherHour> Ahead { get; } = [.. (Hours?.Hours ?? []).Where(h => h.At > Now)];
}

/// <summary>What the coming hours bring, in the wordings of the card's forms; <paramref name="Wet"/>: it names rain or snow with its hour or its chance, which a small form says in the place of the sky, for its picture shows that.</summary>
public sealed record NowNews(string Full, string Short, string Pair, string Top, string Under, bool Wet)
{
    /// <summary>The hour it names, as it is said; empty: none. Its wordings keep the room of the widest one.</summary>
    public string Hour { get; init; } = string.Empty;

    /// <summary>What it tells that a row of facts would tell too: that row leaves it out ([S-21193]).</summary>
    public NowTopic Tells { get; init; }
}

/// <summary>What the news holds of the facts under it.</summary>
public enum NowTopic
{
    Nothing,

    /// <summary>The strongest gust.</summary>
    Gust,

    /// <summary>How tomorrow differs.</summary>
    Tomorrow,

    /// <summary>The chance of today's rain.</summary>
    Chance,
}

/// <summary>
/// [S-21191] The line's one rule, the first that holds: rain now and until when; rain on its way; a storm of wind; a jump of temperature
/// tomorrow; dry. Pure.
/// </summary>
public static class WeatherNowSay
{
    /// <summary>How far ahead rain is worth the line; rain later today is named too.</summary>
    public const int HoursAhead = 12;

    /// <summary>From here, km/h, a gust is worth the line.</summary>
    public const double Gusts = 50;

    /// <summary>From here, °C, tomorrow is another weather.</summary>
    public const double Jump = 5;

    /// <summary>At this and under it, °C, what falls is snow.</summary>
    public const double Freezing = 0;

    /// <summary>From this hour "today" is over: dry until <see cref="Morning"/>.</summary>
    public const int Evening = 18;

    /// <summary>The hour a night ends at, for a dry one.</summary>
    public const int Morning = 6;

    /// <summary>The news of the coming hours.</summary>
    public static NowNews News(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        var locale = sky.Locale;
        var falls = WeatherReport.Look(sky.Reading.Code) is WeatherLook.Drizzle or WeatherLook.Rain or WeatherLook.Snow or WeatherLook.Thunderstorm;
        var ahead = sky.Ahead;
        if (ahead.Count == 0)
        {
            return Unhoured(sky, falls);
        }

        if (falls && WeatherWords.IsWet(ahead[0]))
        {
            return Until(sky, ahead);
        }

        var window = sky.Now.AddHours(HoursAhead);
        var first = ahead.FirstOrDefault(WeatherWords.IsWet);
        if (first is not null && Start(first) is var start && (start < window || DateOnly.FromDateTime(sky.At(start)) == sky.Today))
        {
            return From(sky, first, start);
        }

        if (falls)
        {
            // It falls now though the hours say no more than a trace.
            var words = WeatherNowStr.WeatherNow_DrySoon.Text(locale);
            return new(words, words, WeatherWords.Brief(locale, sky.Reading.Code), WeatherWords.Brief(locale, sky.Reading.Code), Feels(sky), Wet: false);
        }

        return Gust(sky) ?? Change(sky) ?? Dry(sky);
    }

    /// <summary>The start of the hour that ends at its stamp.</summary>
    private static DateTimeOffset Start(WeatherHour hour) => hour.At.AddHours(-1);

    private static bool Snows(WeatherHour hour) => hour.Temperature <= Freezing;

    private static NowNews Until(NowSky sky, IReadOnlyList<WeatherHour> ahead)
    {
        var locale = sky.Locale;
        var snow = WeatherReport.Look(sky.Reading.Code) == WeatherLook.Snow;
        var run = ahead.TakeWhile(WeatherWords.IsWet).ToList();
        var kind = (snow ? WeatherNowStr.WeatherNow_Snow : WeatherNowStr.WeatherNow_Rain).Text(locale);
        if (run.Count == ahead.Count || run[^1].At - sky.Now > TimeSpan.FromDays(1))
        {
            var long_ = (snow ? WeatherNowStr.WeatherNow_SnowOn : WeatherNowStr.WeatherNow_RainOn).Text(locale);
            return new(long_, long_, kind, kind, Feels(sky), Wet: false);
        }

        var time = LocaleFormat.HourSaid(locale, sky.At(run[^1].At).Hour);
        var until = WeatherNowStr.WeatherNow_Until.Format(locale, ("time", time));
        return new(
            (snow ? WeatherNowStr.WeatherNow_SnowUntil : WeatherNowStr.WeatherNow_RainUntil).Format(locale, ("time", time)),
            until,
            until,
            WeatherNowStr.WeatherNow_UntilWord.Text(locale),
            time,
            Wet: true) { Hour = time };
    }

    private static NowNews From(NowSky sky, WeatherHour first, DateTimeOffset start)
    {
        var locale = sky.Locale;
        var snow = Snows(first);

        // An hour that is wet already though the sky says nothing yet begins now, not in the past.
        if (start < sky.Now)
        {
            var soon = (snow ? WeatherNowStr.WeatherNow_SnowSoon : WeatherNowStr.WeatherNow_RainSoon).Text(locale);
            var word = (snow ? WeatherNowStr.WeatherNow_Snow : WeatherNowStr.WeatherNow_Rain).Text(locale);
            return new(soon, soon, soon, word, Feels(sky), Wet: false);
        }

        var time = LocaleFormat.HourSaid(locale, sky.At(start).Hour);
        return new(
            (snow ? WeatherNowStr.WeatherNow_SnowFrom : WeatherNowStr.WeatherNow_RainFrom).Format(locale, ("time", time)),
            (snow ? WeatherNowStr.WeatherNow_SnowShort : WeatherNowStr.WeatherNow_RainShort).Format(locale, ("time", time)),
            (snow ? WeatherNowStr.WeatherNow_SnowAt : WeatherNowStr.WeatherNow_RainAt).Format(locale, ("time", time)),
            (snow ? WeatherNowStr.WeatherNow_Snow : WeatherNowStr.WeatherNow_Rain).Text(locale),
            time,
            Wet: true) { Hour = time };
    }

    /// <summary>The strongest hour of wind left today, from <see cref="Gusts"/>.</summary>
    private static NowNews? Gust(NowSky sky)
    {
        if (StrongestGust(sky) is not { Gusts: >= Gusts } hour)
        {
            return null;
        }

        var speed = WeatherReport.Wind(hour.Gusts);
        var time = LocaleFormat.HourSaid(sky.Locale, sky.At(hour.At).Hour);
        var full = WeatherNowStr.WeatherNow_GustsAt.Format(sky.Locale, ("speed", speed), ("time", time));
        return Quiet(sky, full, WeatherNowStr.WeatherNow_GustsShort.Format(sky.Locale, ("speed", speed))) with { Tells = NowTopic.Gust, Hour = time };
    }

    /// <summary>The hour of the strongest gust left today; null: none is held.</summary>
    public static WeatherHour? StrongestGust(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return Rest(sky).Where(h => h.Gusts is not null).MaxBy(h => h.Gusts);
    }

    /// <summary>The hours left today.</summary>
    public static IEnumerable<WeatherHour> Rest(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return sky.Ahead.Where(h => DateOnly.FromDateTime(sky.At(h.At)) == sky.Today);
    }

    private static NowNews? Change(NowSky sky)
        => Warmer(sky) is { } by && Math.Abs(by) >= (sky.Unit == TemperatureUnit.Fahrenheit ? Jump * 9 / 5 : Jump)
            ? Quiet(
                sky,
                (by < 0 ? WeatherNowStr.WeatherNow_ColderTomorrow : WeatherNowStr.WeatherNow_WarmerTomorrow).Format(sky.Locale, ("degrees", WeatherReport.Degrees(Math.Abs(by)))),
                (by < 0 ? WeatherNowStr.WeatherNow_ColderShort : WeatherNowStr.WeatherNow_WarmerShort).Text(sky.Locale)) with { Tells = NowTopic.Tomorrow }
            : null;

    /// <summary>How much warmer tomorrow's high is than today's, as both are written; null: one is missing.</summary>
    public static double? Warmer(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return sky.Day(0)?.High is { } today && sky.Day(1)?.High is { } next
            ? Math.Round(next, MidpointRounding.AwayFromZero) - Math.Round(today, MidpointRounding.AwayFromZero)
            : null;
    }

    private static NowNews Dry(NowSky sky)
    {
        var words = (sky.Local.Hour >= Evening ? WeatherNowStr.WeatherNow_DryNight : WeatherNowStr.WeatherNow_DryToday).Text(sky.Locale);
        return Quiet(sky, words, words);
    }

    /// <summary>With no hours the day speaks: "Rain today, 75%".</summary>
    private static NowNews Unhoured(NowSky sky, bool falls)
    {
        var locale = sky.Locale;
        if (sky.Day(0) is not { } today)
        {
            var sky_ = WeatherWords.Brief(locale, sky.Reading.Code);
            return new(string.Empty, string.Empty, sky_, sky_, string.Empty, Wet: false);
        }

        if (!falls && !WeatherWords.IsWet(today))
        {
            return Change(sky) ?? Dry(sky);
        }

        var snow = WeatherReport.Look(today.Code) == WeatherLook.Snow;
        var word = (snow ? WeatherNowStr.WeatherNow_Snow : WeatherNowStr.WeatherNow_Rain).Text(locale);
        var chance = WeatherReport.Chance(locale, today.PrecipitationChance);
        var plain = (snow ? WeatherNowStr.WeatherNow_SnowToday : WeatherNowStr.WeatherNow_RainToday).Text(locale);
        if (chance.Length == 0)
        {
            return new(plain, plain, WeatherWords.Brief(locale, sky.Reading.Code), word, chance, Wet: false);
        }

        var full = (snow ? WeatherNowStr.WeatherNow_SnowTodayChance : WeatherNowStr.WeatherNow_RainTodayChance).Format(locale, ("chance", chance));
        var brief = (snow ? WeatherNowStr.WeatherNow_SnowChance : WeatherNowStr.WeatherNow_RainChance).Format(locale, ("chance", chance));
        return new(full, brief, brief, word, chance, Wet: true) { Tells = NowTopic.Chance };
    }

    /// <summary>News with no hour of rain: a small form says the sky and how it feels in its place.</summary>
    private static NowNews Quiet(NowSky sky, string full, string brief)
        => new(full, brief, WeatherReport.Describe(sky.Locale, sky.Reading.Code), WeatherWords.Brief(sky.Locale, sky.Reading.Code), Feels(sky), Wet: false);

    /// <summary>"High 13°", or nothing where the day is not held.</summary>
    public static string High(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return sky.Day(0)?.High is { } high ? WeatherNowStr.WeatherNow_High.Format(sky.Locale, ("temperature", WeatherReport.Degrees(high))) : string.Empty;
    }

    public static string Low(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return sky.Day(0)?.Low is { } low ? WeatherNowStr.WeatherNow_Low.Format(sky.Locale, ("temperature", WeatherReport.Degrees(low))) : string.Empty;
    }

    public static string Feels(NowSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        return sky.Reading.FeelsLike is { } feels ? WeatherNowStr.WidgetsC_Weather_FeelsShort.Format(sky.Locale, ("temperature", WeatherReport.Degrees(feels))) : string.Empty;
    }
}
