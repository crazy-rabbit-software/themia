using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Timers;
using Themia.Widget.Countdown;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21530] What a countdown says on the timers' frame ([S-21510]): the time left in the units that matter by how much is left, the day and
/// the time it counts to, the whole wait as a strip from the day it was set, and how much of it is over. Past its moment it says how long ago
/// that was, with no strip. Pure.
/// </summary>
public static class CountdownShown
{
    /// <summary>From this many days on the smallest cards say days alone.</summary>
    public const int DaysAlone = 100;

    /// <summary>The panel from which the days in its last line are written out.</summary>
    private const double LongDays = 364;

    /// <summary>[S-21530] Its card before anyone resizes it: the time left with its two facts, and the wait under it.</summary>
    public static WidgetSizing Sizing(HeadConfig head) => HeadLayout.Over(WidgetSizing.Of(300, 130 - HeadLayout.NaturalBand), head);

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

        // In another year the weekday joins where the card is wide.
        TimeFact On(string label) => new(label, date)
        {
            LongValue = day.Year == today.Year ? null : Strings.Format(locale, Str.Timers_WeekdayDate, ("weekday", LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)), ("date", date)),
        };
        var time = LocaleFormat.Time(locale, there.DateTime);
        var name = Name(config, locale);
        var tip = $"{name}, {CountdownFormatter.FullTargetLabel(target, zone, locale)}";
        string[] context = [CountdownStr.WidgetsA_Countdown_DateTime.Format(locale, ("date", date), ("time", time)), date];
        var at = new TimeFact(CountdownStr.Countdown_At.Text(locale), time);
        if (target <= now)
        {
            var gone = now - target;
            var length = Ago(locale, gone);
            var little = new TimeWord("\u2212" + Little(locale, gone, both: false));
            var ago = new TimeWord(gone < TimeSpan.FromMinutes(1) ? length : CountdownStr.WidgetsA_Countdown_Ago.Format(locale, ("duration", Formatting.Duration(locale, gone, 1))));
            return new TimeShown
            {
                Name = name,
                Figure = length,
                Tiny = little,
                Short = little,
                Line = new TimePair(new TimeWord(name), little),
                Mini = new TimePair(new TimeWord(name), ago),
                Context = context,
                Facts = [On(CountdownStr.Countdown_WasOn.Text(locale)), at],
                Tooltip = $"{tip}, {length}",
            };
        }

        var left = target - now;
        var figure = Left(locale, left, config.Format);
        var progress = Progress(config, now);
        var largest = Little(locale, left, both: false);
        var both = new TimeWord(Little(locale, left, both: config.Format != CountdownFormat.Days));
        return new TimeShown
        {
            Name = name,
            Figure = figure,
            Widest = Left(locale, Widest(left), config.Format),
            LongFigure = config.Format == CountdownFormat.Auto && left.TotalDays >= 1 ? Left(locale, left, CountdownFormat.DaysHoursMinutes) : null,
            Tiny = new TimeWord(left.TotalDays >= DaysAlone ? LocaleFormat.Integer(locale, (long)left.TotalDays) : largest),
            Short = both,
            Line = new TimePair(new TimeWord(name), new TimeWord(largest)),
            Mini = new TimePair(new TimeWord(name), both),
            Context = context,
            Facts = [On(CountdownStr.Countdown_On.Text(locale)), at],
            Strip = progress is null ? null : room => CountdownSpan.Strip(locale, config.Created, target, now, zone, every: room.CardHeight >= CountdownSpan.EveryFrom),
            Foot = progress is { } share ? [new TimeSegment(1, TimeTone.Now, share)] : [],
            Tail = progress is { } over ? room => (Set(locale, config.Created, now, zone, room.CardWidth >= LongDays), CountdownStr.Countdown_WaitOver.Format(locale, ("percent", LocaleFormat.Percent(locale, Math.Floor(over * 100))))) : null,
            Tooltip = $"{tip}, {figure}",
        };
    }

    /// <summary>"Sat, Dec 26", in another year "Jul 3, 2027".</summary>
    private static string Date(Locale locale, DateOnly day, DateOnly today)
        => LocaleFormat.Date(locale, day, day.Year == today.Year ? DateStyle.WeekdayMonthDayShort : DateStyle.Medium);

    private static string Set(Locale locale, DateTimeOffset created, DateTimeOffset now, TimeZoneInfo zone, bool whole)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(created, zone).DateTime);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return CountdownStr.Countdown_Set.Format(locale, ("day", whole && day.Year == today.Year ? TimeWords.LongDay(locale, day, DateStyle.MonthDay) : Date(locale, day, today)));
    }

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

    /// <summary>The same units with two figures each, the days with those they have: hours that go from 9 to 23 move no step.</summary>
    private static TimeSpan Widest(TimeSpan left)
    {
        var days = left.TotalDays >= 1 ? long.Parse(new string('8', ((long)left.TotalDays).ToString(System.Globalization.CultureInfo.InvariantCulture).Length), System.Globalization.CultureInfo.InvariantCulture) : 0;
        return new TimeSpan((int)days, left.TotalHours >= 1 ? 20 : 0, left.TotalMinutes >= 1 ? 48 : 0, 48);
    }

    /// <summary>"3d 5h", "5:18h", "18:20": the smallest cards'; <paramref name="both"/> false: the largest unit alone.</summary>
    private static string Little(Locale locale, TimeSpan span, bool both)
    {
        var days = (long)span.TotalDays;
        return days == 0 ? both ? ShortSpan.Two(locale, span) : ShortSpan.One(locale, span)
            : Formatting.Duration(locale, span, both && days < DaysAlone ? 2 : 1);
    }

    /// <summary>[S-140] "2 days ago", "5 hours ago", "just now".</summary>
    public static string Ago(Locale locale, TimeSpan gone)
        => gone.TotalDays >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Day, -(long)gone.TotalDays)
            : gone.TotalHours >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Hour, -gone.Hours)
            : gone.TotalMinutes >= 1 ? LocaleFormat.Relative(locale, RelativeUnit.Minute, -gone.Minutes)
            : CountdownStr.WidgetsA_Countdown_JustNow.Text(locale);
}
