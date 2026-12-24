using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-22361] What a fact's record is made from: the reading, the hours where they are held, the scale, the moment, the clock it is read by, and
/// the widget's own day and span.
/// </summary>
public sealed record WeatherFactSky(CurrentWeather Reading, WeatherHours? Hours, TemperatureUnit Unit, DateTimeOffset Now, TimeZoneInfo Zone, Locale Locale)
{
    /// <summary>When the reading was taken: its first day was that moment's today.</summary>
    public DateTimeOffset ReadAt { get; init; } = Now;

    /// <summary>[S-15513] The day from today it shows.</summary>
    public int Day { get; init; }

    /// <summary>[S-21973] The hours its graph spans, on a card and on one from 560 wide.</summary>
    public (int Card, int Wide) Span { get; init; } = (MetricHours.Weather.Automatic, MetricHours.Weather.Wide);

    /// <summary>Since when an old reading holds; null: it is a new one.</summary>
    public TimeOnly? Stale { get; init; }

    public string? Place { get; init; }

    /// <summary>Where the place is; null: not known, so the sky there cannot be worked out.</summary>
    public (double Latitude, double Longitude)? Spot { get; init; }

    /// <summary>[S-22373] The widest wording every time takes, while a record is written for its room.</summary>
    public WeatherWide Wide { get; init; }

    /// <summary>The clock at <paramref name="moment"/>.</summary>
    public DateTime At(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Zone).DateTime;

    public DateTime Local => At(Now);

    public DateOnly Today => DateOnly.FromDateTime(Local);

    /// <summary>The held days from today on: an answer kept over midnight has lost its first ones.</summary>
    public IReadOnlyList<ForecastDay> Days
        => [.. Reading.Days.Skip(Math.Max(0, Today.DayNumber - DateOnly.FromDateTime(At(ReadAt)).DayNumber))];

    /// <summary>The day it shows; null: past what is held.</summary>
    public ForecastDay? Shown => On(Day);

    public ForecastDay? On(int day) => Days is var days && day >= 0 && day < days.Count ? days[day] : null;

    /// <summary>A clock time, or the widest there is.</summary>
    public string Time(TimeOnly time) => Wide == WeatherWide.None ? LocaleFormat.Time(Locale, time) : WeatherFactHeld.Keep(WeatherFactHeld.Time(Locale));

    /// <summary>A weekday, or the widest of the language.</summary>
    public string Weekday(DayOfWeek day, NameWidth width) => Wide == WeatherWide.None ? LocaleFormat.WeekdayName(Locale, day, width) : WeatherFactHeld.Weekday(Locale, width);

    /// <summary>The held hours on <see cref="Zone"/>'s clock.</summary>
    public IReadOnlyList<WeatherHour> Clocked => [.. (Hours?.Hours ?? []).Select(h => h with { At = TimeZoneInfo.ConvertTime(h.At, Zone) })];

    /// <summary>A figure of the hours to come, in order.</summary>
    public IReadOnlyList<HourValue> Ahead(Func<WeatherHour, double?> value)
        => [.. Clocked.Where(h => h.At > Now).Select(h => new HourValue(h.At, value(h) ?? double.NaN))];

    /// <summary>The same for the next day and night only; none where they are not nearly held: the strongest of three hours is not the day's.</summary>
    public IReadOnlyList<HourValue> Soon(Func<WeatherHour, double?> value)
    {
        List<HourValue> hours = [.. Ahead(value).Where(h => h.At - Now <= TimeSpan.FromDays(1))];
        return hours.Count >= 20 ? hours : [];
    }

    /// <summary>The figures of tomorrow's hours; none where not nearly all of them are held.</summary>
    public IReadOnlyList<HourValue> Tomorrow(Func<WeatherHour, double?> value)
    {
        var tomorrow = Today.AddDays(1);
        List<HourValue> hours = [.. Ahead(value).Where(h => DateOnly.FromDateTime(h.At.DateTime) == tomorrow && double.IsFinite(h.Value))];
        return hours.Count >= 20 ? hours : [];
    }

    /// <summary>The figures of the coming night, or of the one under way: 6 PM to 8 AM; none where not nearly all of them are held.</summary>
    public IReadOnlyList<HourValue> Night(Func<WeatherHour, double?> value)
    {
        const int Dusk = 18, Dawn = 8;
        var today = Today.ToDateTime(TimeOnly.MinValue);
        var early = Local.Hour < Dawn;
        var (from, to) = early ? (Local, today.AddHours(Dawn)) : (today.AddHours(Dusk), today.AddHours(24 + Dawn));
        List<HourValue> hours = [.. Ahead(value).Where(h => h.At.DateTime >= from && h.At.DateTime <= to && double.IsFinite(h.Value))];
        return hours.Count > 0 && hours[^1].At.DateTime >= to.AddHours(-2) ? hours : [];
    }

    /// <summary>A temperature of the hours (°C) in the reading's scale.</summary>
    public double? Degrees(double? celsius) => WeatherWords.In(Unit, celsius);

    /// <summary>
    /// A full hour in a sentence: "3 PM", "noon", "midnight"; the weekday where it is more than a day away, for an hour alone would be today's.
    /// </summary>
    /// <param name="moment">The hour.</param>
    /// <param name="near">Said of a day that is named or within the next one, so never a weekday.</param>
    public string Hour(DateTimeOffset moment, bool near = false)
    {
        if (Wide != WeatherWide.None)
        {
            return Wide == WeatherWide.Weekday && !near ? WeatherFactHeld.Weekday(Locale, NameWidth.Wide)
                : Wide == WeatherWide.Midnight
                    ? HeldTime.Widest([WeatherFactsStr.WeatherFacts_Say_Midnight.Text(Locale), WeatherFactsStr.WeatherFacts_Say_Noon.Text(Locale)])
                    : WeatherFactHeld.Hour(Locale);
        }

        var at = At(moment);
        return !near && moment - Now > TimeSpan.FromDays(1) ? LocaleFormat.WeekdayName(Locale, at.DayOfWeek, NameWidth.Wide)
            : at.Minute != 0 ? LocaleFormat.Time(Locale, TimeOnly.FromDateTime(at))
            : at.Hour switch
            {
                0 => WeatherFactsStr.WeatherFacts_Say_Midnight.Text(Locale),
                12 => WeatherFactsStr.WeatherFacts_Say_Noon.Text(Locale),
                _ => LocaleFormat.HourSaid(Locale, at.Hour),
            };
    }
}
