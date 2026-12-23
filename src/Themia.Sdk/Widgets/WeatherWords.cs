using Themia.Core.Model;
using Themia.Core.Localization;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21189] The one rule file for what the weather widgets say in the same way: when a day and an hour are wet, how a high and a low, a day and
/// an hour of the clock are written. Pure.
/// </summary>
public static class WeatherWords
{
    /// <summary>A day is wet from this much rain or this chance of it.</summary>
    public const double WetDayMillimetres = 1, WetDayChance = 50;

    /// <summary>An hour is wet from this much rain with at least this chance of it.</summary>
    public const double WetHourMillimetres = 0.2, WetHourChance = 50;

    /// <summary>From this many days on a weekday alone would name two days: the date goes with it.</summary>
    public const int NamedDays = 7;

    public static bool IsWet(ForecastDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        return day.Precipitation >= WetDayMillimetres || day.PrecipitationChance >= WetDayChance;
    }

    /// <summary>Whether the hour ending at its stamp is wet; an hour that names no chance is judged by its rain.</summary>
    public static bool IsWet(WeatherHour hour)
    {
        ArgumentNullException.ThrowIfNull(hour);
        return hour.Precipitation >= WetHourMillimetres && (hour.PrecipitationChance ?? 100) >= WetHourChance;
    }

    /// <summary>A temperature the hours hold in °C, in <paramref name="unit"/>.</summary>
    public static double? In(TemperatureUnit unit, double? celsius)
        => celsius is { } value && double.IsFinite(value) ? unit == TemperatureUnit.Fahrenheit ? (value * 9 / 5) + 32 : value : null;

    /// <summary>The high strong, then the low quiet: "13° 6°".</summary>
    public static AnswerText HighLow(ForecastDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        return new(
            new AnswerRun(WeatherReport.Degrees(day.High), ColourRole.TextPrimary, true),
            new AnswerRun(" " + WeatherReport.Degrees(day.Low), ColourRole.TextSecondary, false));
    }

    /// <summary>The same as a fact's value, after <paramref name="said"/> where it is given ("Overcast  13° 6°").</summary>
    public static FactValue HighLowFact(ForecastDay day, string said = "")
    {
        ArgumentNullException.ThrowIfNull(day);
        var lead = string.IsNullOrEmpty(said) ? string.Empty : said + "\u2002";
        return new([new FactPiece(lead + WeatherReport.Degrees(day.High), false), new FactPiece(" " + WeatherReport.Degrees(day.Low), true)]);
    }

    /// <summary>"Today", "Tomorrow", then the weekday; from the seventh day on "Wed, Dec 30".</summary>
    public static string Day(Locale locale, DateOnly day, DateOnly today, NameWidth width = NameWidth.Wide)
        => (day.DayNumber - today.DayNumber) switch
        {
            0 => Strings.Get(locale, Str.Common_Today),
            1 when width == NameWidth.Wide => Strings.Get(locale, Str.Common_Tomorrow),
            >= NamedDays => LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort),
            _ => LocaleFormat.WeekdayName(locale, day.DayOfWeek, width),
        };

    /// <summary>A time by the app's clock, a full hour of the 12 hour clock without its minutes: "11 AM", "12:30 PM", "13:00".</summary>
    public static string Clock(Locale locale, TimeOnly time)
    {
        var text = LocaleFormat.Time(locale, time);
        if (time.Minute != 0 || RegionFormat.Uses24Hour(locale))
        {
            return text;
        }

        var zeros = LocaleFormat.Digits(locale, "00");
        var at = text.IndexOf(zeros, StringComparison.Ordinal);
        return at > 0 && !char.IsLetterOrDigit(text[at - 1]) ? text.Remove(at - 1, zeros.Length + 1) : text;
    }

    /// <summary>The same with no "AM" or "PM", for a form with no room for it.</summary>
    public static string BareClock(Locale locale, TimeOnly time)
    {
        var text = Clock(locale, time);
        return RegionFormat.Uses24Hour(locale)
            ? text
            : text.Replace(LocaleFormat.Am(locale), string.Empty, StringComparison.Ordinal).Replace(LocaleFormat.Pm(locale), string.Empty, StringComparison.Ordinal).Trim();
    }

    /// <summary>
    /// What the sky does, after a comma in a sentence: "overcast". German writes it as it stands, its nouns with a capital; a script without
    /// capitals has nothing to change.
    /// </summary>
    public static string Inside(Locale locale, string said)
    {
        ArgumentNullException.ThrowIfNull(said);
        return locale == Locale.De || said.Length < 2 || !char.IsUpper(said[0]) || char.IsUpper(said[1]) ? said
            : locale == Locale.Tr && said[0] == 'I' ? "ı" + said[1..]
            : locale == Locale.Tr && said[0] == 'İ' ? "i" + said[1..]
            : char.ToLowerInvariant(said[0]) + said[1..];
    }

    /// <summary>The sky in its shortest words: "Rain" for "Heavy freezing rain".</summary>
    public static string Brief(Locale locale, int? code) => WeatherReport.Look(code) switch
    {
        WeatherLook.Drizzle => WeatherReport.Describe(locale, 53),
        WeatherLook.Rain => WeatherReport.Describe(locale, 63),
        WeatherLook.Snow => WeatherReport.Describe(locale, 73),
        WeatherLook.Thunderstorm => WeatherReport.Describe(locale, 95),
        _ => WeatherReport.Describe(locale, code),
    };

    /// <summary>"2.6 mm", "0 mm"; a missing amount is "--".</summary>
    public static string Millimetres(Locale locale, double? amount)
        => amount is not { } value || !double.IsFinite(value) ? "--"
            : WeatherReport.Precipitation(locale, value) is { Length: > 0 } rain ? rain : LocaleFormat.Integer(locale, 0) + " mm";

    /// <summary>An amount and its chance, the longest way first: "2.6 mm, 75% chance", "2.6 mm, 75%", the amount alone.</summary>
    public static IReadOnlyList<string> AmountChance(Locale locale, double? amount, double? chance)
    {
        var rain = Millimetres(locale, amount);
        return WeatherReport.Chance(locale, chance) is { Length: > 0 } share
            ?
            [
                Strings.Format(locale, Str.WeatherWords_AmountChanceLong, ("amount", rain), ("chance", share)),
                Strings.Format(locale, Str.WeatherWords_AmountChance, ("amount", rain), ("chance", share)),
                rain,
            ]
            : [rain];
    }
}
