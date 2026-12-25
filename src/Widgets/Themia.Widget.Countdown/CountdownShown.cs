using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Timers;
using Themia.Widget.Countdown;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21530] What a countdown says on the timers' card ([S-21510]): the time left in the units that matter in its title bar, and how much of the wait is
/// over as the bar; the day it counts to where no title bar stands. Past its moment it says how long ago that was, its bar full. Pure.
/// </summary>
public static class CountdownShown
{
    /// <summary>The name it reads: its own, or "Untitled".</summary>
    public static string Name(CountdownConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return string.IsNullOrWhiteSpace(config.Label) ? CountdownFormatter.Untitled(locale) : config.Label.Trim();
    }

    /// <summary>[S-142] How often it is worded again: every second where seconds are said, else twice a minute.</summary>
    public static TimeSpan Tick(CountdownConfig config, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Target is not { } target ? TimeSpan.Zero
            : TimeSpan.FromSeconds(target > now && (config.Format == CountdownFormat.DaysHoursMinutesSeconds || target - now < (config.Format == CountdownFormat.DaysHoursMinutes ? TimeSpan.FromMinutes(2) : TimeSpan.FromHours(1))) ? 1 : 30);
    }

    /// <summary>
    /// [S-1448] How much of the wait is over, 0 to 1, from when its target was set to the target; null where that cannot be said (no
    /// target, no creation time, or one at or after the target).
    /// </summary>
    public static double? Progress(CountdownConfig config, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Target is not { } target || config.Created == default || config.Created >= target
            ? null
            : Math.Clamp((now - config.Created).TotalSeconds / (target - config.Created).TotalSeconds, 0, 1);
    }

    /// <summary>What it says at <paramref name="now"/>; null without a target (the card asks to be set up, [S-1862]).</summary>
    public static TimeShown? Of(CountdownConfig config, DateTimeOffset now, TimeZoneInfo zone, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(zone);
        if (config.Target is not { } target)
        {
            return null;
        }

        var there = TimeZoneInfo.ConvertTime(target, zone);
        var day = DateOnly.FromDateTime(there.DateTime);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var date = Date(locale, day, today);

        var time = LocaleFormat.Time(locale, there.DateTime);
        var name = Name(config, locale);
        var gone = target <= now;
        var left = (target - now).Duration();
        var figure = gone ? Ago(locale, left) : Left(locale, left, config.Format);
        var largest = Formatting.Duration(locale, left, 1);
        return new TimeShown
        {
            Names = [name],
            Figure = figure,
            Widest = gone ? null : Left(locale, Widest(left), config.Format),
            Short = gone ? ["\u2212" + largest] : [Formatting.Duration(locale, left, 2), largest],
            Line = [CountdownStr.WidgetsA_Countdown_DateTime.Format(locale, ("date", date), ("time", time)), date],

            // Under the title bar the bar is alone; one whose wait has no known start has none, and says its day.
            LineUntitled = true,
            Bar = Progress(config, now) is { } share ? TimeBar.Of(share) : null,
            Tooltip = $"{name}, {CountdownFormatter.FullTargetLabel(target, zone, locale)}, {figure}",
        };
    }

    /// <summary>"Sat, Dec 26", in another year "Jul 3, 2027".</summary>
    private static string Date(Locale locale, DateOnly day, DateOnly today)
        => LocaleFormat.Date(locale, day, day.Year == today.Year ? DateStyle.WeekdayMonthDayShort : DateStyle.Medium);

    // ---- the lengths ------------------------------------------------------------------------------------

    /// <summary>
    /// [S-141] [S-21531] The time left: days and hours, within a day hours and minutes, within an hour minutes and seconds. A format of its own says its units; days alone say the hours on the last day, never "0d".
    /// </summary>
    public static string Left(Locale locale, TimeSpan left, CountdownFormat format)
    {
        var days = (long)left.TotalDays;
        return format switch
        {
            CountdownFormat.DaysHoursMinutes => left < TimeSpan.FromMinutes(1) ? Formatting.Duration(locale, left, 1) : Formatting.Duration(locale, TimeSpan.FromMinutes(Math.Floor(left.TotalMinutes)), 3, zeros: true),
            CountdownFormat.DaysHoursMinutesSeconds => Formatting.Duration(locale, left, 4, zeros: true),
            CountdownFormat.Days when days > 0 => Formatting.Duration(locale, left, 1),
            _ => Formatting.Duration(locale, left, 2, zeros: days == 0),
        };
    }

    /// <summary>The same units, minutes and seconds with two figures each; days and hours with those they have, as they lose one once in the wait.</summary>
    private static TimeSpan Widest(TimeSpan left)
    {
        var days = left.TotalDays >= 1 ? long.Parse(new string('8', ((long)left.TotalDays).ToString(System.Globalization.CultureInfo.InvariantCulture).Length), System.Globalization.CultureInfo.InvariantCulture) : 0;
        return new TimeSpan((int)days, left.TotalHours < 1 ? 0 : left.Hours < 10 ? 8 : 20, left.TotalMinutes >= 1 ? 48 : 0, 48);
    }

    /// <summary>[S-140] "2 days ago", "5 hours ago", "just now".</summary>
    public static string Ago(Locale locale, TimeSpan gone)
        => gone.TotalDays >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Day, -(long)gone.TotalDays)
            : gone.TotalHours >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Hour, -gone.Hours)
            : gone.TotalMinutes >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Minute, -gone.Minutes)
            : CountdownStr.WidgetsA_Countdown_JustNow.Text(locale);
}
