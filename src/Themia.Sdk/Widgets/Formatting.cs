using Themia.Core.Localization;

namespace Themia.Core.Widgets;

/// <summary>
/// Number and size formatting for the readout widgets.
/// <para>
/// Explicit rather than culture-driven, for the same reason as the clock: the app builds with
/// <c>InvariantGlobalization</c>, so culture format strings do not behave the way a display string
/// needs to.
/// </para>
/// </summary>
public static class Formatting
{
    private static readonly Str[] ByteUnits =
        [Str.WidgetsB_Units_Bytes, Str.WidgetsB_Units_Kilobytes, Str.WidgetsB_Units_Megabytes, Str.WidgetsB_Units_Gigabytes, Str.WidgetsB_Units_Terabytes, Str.WidgetsB_Units_Petabytes];

    /// <summary>
    /// A byte count as a short human string: <c>931 GB</c>, <c>1.4 GB</c>, <c>512 MB</c>.
    /// <para>
    /// Binary units (1024), because that is what Windows reports and what every other disk readout
    /// on the machine shows — a widget disagreeing with File Explorer about the size of the same
    /// drive reads as a bug.
    /// </para>
    /// </summary>
    public static string Bytes(double bytes) => Bytes(Strings.Current, bytes);

    /// <summary>
    /// <see cref="Bytes(double)"/> in <paramref name="locale"/>: its decimal separator, and its unit
    /// symbols where Windows uses its own (French says <c>Go</c>, not <c>GB</c>).
    /// </summary>
    public static string Bytes(Locale locale, double bytes)
    {
        if (!double.IsFinite(bytes) || bytes <= 0)
        {
            return Unit(locale, 0, "0");
        }

        var unit = 0;
        while (bytes >= 1024 && unit < ByteUnits.Length - 1)
        {
            bytes /= 1024;
            unit++;
        }

        // One decimal only while it still carries information: "1.4 GB" is useful, "931.0 GB" is noise.
        var digits = unit == 0 || bytes >= 100 ? 0 : bytes >= 10 ? 0 : 1;
        return Unit(locale, unit, LocaleFormat.Number(locale, bytes, digits));
    }

    /// <summary>[S-24470] The widest <see cref="Bytes(Locale, double)"/> is written, whatever the amount: "1,023 MB".</summary>
    public static string BytesWidest(Locale locale)
        => Themia.Core.Time.HeldTime.Widest(Enumerable.Range(0, ByteUnits.Length).SelectMany(u => new[] { 8.8, 888, 1023 }.Select(n => Bytes(locale, n * Math.Pow(1024, u)))));

    /// <summary>A per-second rate, e.g. <c>1.2 MB/s</c>.</summary>
    public static string Rate(double bytesPerSecond) => Rate(Strings.Current, bytesPerSecond);

    /// <summary><see cref="Rate(double)"/> in <paramref name="locale"/>.</summary>
    public static string Rate(Locale locale, double bytesPerSecond)
        => Strings.Format(locale, Str.WidgetsB_Units_PerSecond, ("value", Bytes(locale, bytesPerSecond)));

    /// <summary>
    /// [S-21385] A part of a whole in the whole's one unit, for a line that writes the unit once ("2.2 of 8 GB", "0.21 of 16 GB"):
    /// the part's figure alone and the whole with its unit. One decimal under 10, two under 0.95 of the unit, none from 10; the whole drops
    /// a decimal that says nothing ("8 GB"), the part keeps it, so a live figure does not change its length as it passes a round one.
    /// A part that is something never reads "0": under 0.005 it is "0.0".
    /// </summary>
    public static (string Part, string Whole) BytesOf(Locale locale, double part, double whole)
    {
        var unit = 0;
        var size = double.IsFinite(whole) && whole > 0 ? whole : 0;
        var scale = 1.0;
        while (size / scale >= 1024 && unit < ByteUnits.Length - 1)
        {
            scale *= 1024;
            unit++;
        }

        var all = Math.Round(size / scale, 1, MidpointRounding.AwayFromZero);
        var share = double.IsFinite(part) && part > 0 ? part / scale : 0;
        var tenths = Math.Round(share, 1, MidpointRounding.AwayFromZero);
        var some = share switch
        {
            0 => LocaleFormat.Number(locale, 0, 0),
            < 0.005 => LocaleFormat.Number(locale, 0, 1),
            < 0.95 => LocaleFormat.Number(locale, Math.Round(share, 2, MidpointRounding.AwayFromZero), 2),
            _ => LocaleFormat.Number(locale, tenths, tenths >= 10 ? 0 : 1),
        };
        return (some, Unit(locale, unit, LocaleFormat.Number(locale, all, all >= 10 || all == Math.Floor(all) ? 0 : 1)));
    }

    private static string Unit(Locale locale, int unit, string value)
        => Strings.Format(locale, ByteUnits[unit], ("value", value));

    /// <summary>
    /// A 0..1 fraction as a whole percentage, clamped. Never rounds a non-zero load to "0%" or an
    /// incomplete one to "100%", because both read as "nothing is happening" when something is.
    /// </summary>
    public static string Percent(double fraction) => Percent(Strings.Current, fraction);

    /// <summary><see cref="Percent(double)"/> in <paramref name="locale"/> (<c>42%</c>, <c>42 %</c>, <c>%42</c>).</summary>
    public static string Percent(Locale locale, double fraction)
    {
        if (!double.IsFinite(fraction))
        {
            return "--";
        }

        var clamped = Math.Clamp(fraction, 0, 1) * 100;
        var rounded = Math.Round(clamped);

        if (rounded <= 0 && clamped > 0)
        {
            rounded = 1;
        }

        if (rounded >= 100 && clamped < 100)
        {
            rounded = 99;
        }

        return LocaleFormat.Percent(locale, rounded);
    }

    /// <summary>
    /// A round-trip time: <c>18 ms</c> below a second, <c>1.4 s</c> at or above one.
    /// <para>
    /// Milliseconds stop carrying information once a link is that slow — nobody reads "1438 ms" as
    /// faster than "1502 ms", they read both as "broken" — so past a second this switches unit
    /// rather than printing four digits.
    /// </para>
    /// </summary>
    public static string Latency(double milliseconds) => Latency(Strings.Current, milliseconds);

    /// <summary><see cref="Latency(double)"/> in <paramref name="locale"/>.</summary>
    public static string Latency(Locale locale, double milliseconds)
    {
        if (!double.IsFinite(milliseconds) || milliseconds < 0)
        {
            return "--";
        }

        if (milliseconds < 1000)
        {
            return Strings.Format(locale, Str.WidgetsB_Units_Milliseconds, ("value", LocaleFormat.Number(locale, Math.Round(milliseconds), 0)));
        }

        return Strings.Format(locale, Str.WidgetsB_Units_Seconds, ("value", LocaleFormat.Number(locale, milliseconds / 1000, 1)));
    }

    private static readonly Str[] SpanUnits =
        [Str.WidgetsB_Units_Days, Str.WidgetsB_Units_Hours, Str.WidgetsB_Units_Minutes, Str.WidgetsB_Units_SecondsWhole];

    private static readonly string[] SpanNames = ["days", "hours", "minutes", "seconds"];

    /// <summary><see cref="Duration(Locale, TimeSpan)"/> in the language in use.</summary>
    public static string Duration(TimeSpan span) => Duration(Strings.Current, span);

    /// <summary>
    /// [S-22030] A length of time in hours and minutes, one of none left out: <c>4h 20m</c>, <c>3h</c>, <c>35m</c>; never in days
    /// (<c>27h 15m</c>), <c>&lt;1m</c> for some of less than a minute, <c>--</c> for none. What is under the last minute is cut, not
    /// rounded: a caller that counts a begun minute whole rounds its span itself.
    /// </summary>
    public static string Duration(Locale locale, TimeSpan span)
        => span <= TimeSpan.Zero ? "--"
            : span < TimeSpan.FromMinutes(1) ? Strings.Format(locale, Str.WidgetsB_Units_UnderMinute, ("minutes", 1))
            : Units(locale, [0, (long)span.TotalHours, span.Minutes], 2, zeros: false);

    /// <summary>
    /// [S-22030] A length of time from days to seconds: at most <paramref name="parts"/> units that follow one another, from the
    /// largest it has, one of none left out: <c>3d 5h</c>, <c>3d</c>, <c>1h 5m</c>, <c>12m 5s</c>, <c>42s</c> in two;
    /// <c>0s</c> at none, <c>--</c> below it. What is under the last unit is cut, not rounded: a caller that counts a begun minute
    /// whole rounds its span itself.
    /// </summary>
    /// <param name="zeros">A figure that ticks says every one of its units, so that none comes and goes (<c>12m 0s</c>, <c>3d 0h 18m</c>).</param>
    public static string Duration(Locale locale, TimeSpan span, int parts, bool zeros = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(parts, 1);
        return span < TimeSpan.Zero ? "--" : Units(locale, [span.Days, span.Hours, span.Minutes, span.Seconds], parts, zeros);
    }

    /// <summary>The units of <paramref name="counts"/> (days first) in one text; the last alone where every one is none.</summary>
    private static string Units(Locale locale, ReadOnlySpan<long> counts, int parts, bool zeros)
    {
        var first = 0;
        while (first < counts.Length - 1 && counts[first] == 0)
        {
            first++;
        }

        var text = Unit(first, counts[first]);
        for (var i = first + 1; i < counts.Length && i - first < parts; i++)
        {
            if (zeros || counts[i] > 0)
            {
                text = Strings.Format(locale, Str.WidgetsB_Units_Join, ("larger", text), ("smaller", Unit(i, counts[i])));
            }
        }

        return text;

        string Unit(int unit, long count) => Strings.Format(locale, SpanUnits[unit], (SpanNames[unit], count));
    }

    /// <summary>
    /// How long ago an instant was, in the terms a mail list uses: <c>now</c>, <c>4m</c>,
    /// <c>3h</c>, <c>Tue</c>, then a date.
    /// </summary>
    public static string Ago(DateTimeOffset when, DateTimeOffset now) => Ago(Strings.Current, when, now);

    /// <summary><see cref="Ago(DateTimeOffset, DateTimeOffset)"/> in <paramref name="locale"/>.</summary>
    public static string Ago(Locale locale, DateTimeOffset when, DateTimeOffset now)
    {
        var delta = now - when;

        // A negative age is clock skew between the provider and this machine: "now", not "in 5m".
        if (delta < TimeSpan.FromMinutes(1))
        {
            return LocaleFormat.Relative(locale, TimeSpan.Zero);
        }

        if (delta < TimeSpan.FromHours(1))
        {
            return Strings.Format(locale, Str.WidgetsB_Time_MinutesCompact, ("count", (long)delta.TotalMinutes));
        }

        if (delta < TimeSpan.FromDays(1))
        {
            return Strings.Format(locale, Str.WidgetsB_Time_HoursCompact, ("count", (long)delta.TotalHours));
        }

        if (delta < TimeSpan.FromDays(7))
        {
            return LocaleFormat.WeekdayName(locale, when.DayOfWeek, NameWidth.Short);
        }

        return ShortDate(locale, DateOnly.FromDateTime(when.DateTime));
    }

    /// <summary>A day and month, as a list column shows it: <c>Sep 22</c> · <c>22. Sept.</c></summary>
    public static string ShortDate(DateOnly day) => ShortDate(Strings.Current, day);

    /// <summary><see cref="ShortDate(DateOnly)"/> in <paramref name="locale"/>.</summary>
    public static string ShortDate(Locale locale, DateOnly day) => LocaleFormat.Date(locale, day, DateStyle.MonthDayShort);

    /// <summary>
    /// A heading over a day's rows: <c>Today</c>, <c>Tomorrow</c>, or the weekday and date.
    /// <para>
    /// Named days rather than dates for the two the reader is actually planning around; past that,
    /// a date is more use than counting forward from "in 3 days".
    /// </para>
    /// </summary>
    public static string DayHeading(DateOnly day, DateOnly today) => DayHeading(Strings.Current, day, today);

    /// <summary><see cref="DayHeading(DateOnly, DateOnly)"/> in <paramref name="locale"/>.</summary>
    public static string DayHeading(Locale locale, DateOnly day, DateOnly today)
    {
        if (day == today)
        {
            return Strings.Get(locale, Str.Common_Today);
        }

        if (day == today.AddDays(1))
        {
            return Strings.Get(locale, Str.Common_Tomorrow);
        }

        return LocaleFormat.Date(locale, day, DateStyle.WeekdayMonthDayShort);
    }

    /// <summary>
    /// A due date in the terms a task list reads in.
    /// <para>
    /// Overdue is said in <b>words</b> as well as carried by colour, because a state a reader can
    /// only get from a colour is a state some readers do not get at all.
    /// </para>
    /// </summary>
    public static string DueDate(DateOnly due, DateOnly today, bool overdue) => DueDate(Strings.Current, due, today, overdue);

    /// <summary><see cref="DueDate(DateOnly, DateOnly, bool)"/> in <paramref name="locale"/>.</summary>
    public static string DueDate(Locale locale, DateOnly due, DateOnly today, bool overdue)
        => overdue
            ? Strings.Format(locale, Str.WidgetsB_Time_OverdueOn, ("date", ShortDate(locale, due)))
            : DayHeading(locale, due, today);

    /// <summary>
    /// The time of day on a 24-hour clock, with the language's separator.
    /// <para>
    /// Always 24-hour: callers that want the language's own clock use
    /// <see cref="LocaleFormat.Time(Locale, TimeOnly, HourCycle, bool)"/> with <see cref="HourCycle.Locale"/>.
    /// </para>
    /// </summary>
    public static string Clock24(DateTimeOffset moment) => Clock24(Strings.Current, moment);

    /// <summary><see cref="Clock24(DateTimeOffset)"/> in <paramref name="locale"/>.</summary>
    public static string Clock24(Locale locale, DateTimeOffset moment)
        => LocaleFormat.Time(locale, moment.ToLocalTime().DateTime, HourCycle.H24);

    /// <summary>
    /// One or two initials for an avatar: the first and last word of the name, which is what every
    /// address book on Windows does. A name with nothing to take an initial from gets a placeholder
    /// rather than an empty circle.
    /// </summary>
    public static string Monogram(string? who)
    {
        var words = (who ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (words.Length == 0)
        {
            return "?";
        }

        var first = char.ToUpperInvariant(words[0][0]);

        return words.Length == 1
            ? first.ToString()
            : string.Concat(first.ToString(), char.ToUpperInvariant(words[^1][0]).ToString());
    }
}
