using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Widget.Countdown;

namespace Themia.Core.Widgets;

/// <summary>
/// A target instant as the menu and the tooltip say it, and back from what is picked; the time left is <see cref="CountdownShown"/>'s.
/// <para>
/// Every entry point takes <c>now</c> and a <see cref="TimeZoneInfo"/> explicitly. Reading
/// <c>DateTimeOffset.Now</c> or <c>TimeZoneInfo.Local</c> in here would make
/// them only reachable by waiting for them.
/// </para>
/// <para>
/// Worded through the string tables and <see cref="LocaleFormat"/> rather than culture patterns, for
/// the same reason as <see cref="ClockFormatter"/>: the app builds with <c>InvariantGlobalization</c>.
/// The language is passed in, so a test pins it ([S-1106]).
/// </para>
/// </summary>
public static class CountdownFormatter
{
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    /// <summary>The name shown for a timer with no label of its own. [C-03]</summary>
    public static string Untitled(Locale locale) => CountdownStr.WidgetsA_Countdown_Untitled.Text(locale);

    /// <summary>The full local date and time, for the row's tooltip. [C-05]</summary>
    public static string FullTargetLabel(DateTimeOffset target, TimeZoneInfo zone, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var local = TimeZoneInfo.ConvertTime(target, zone);
        return CountdownStr.WidgetsA_Countdown_FullDateTime.Format(locale,
            ("date", LocaleFormat.Date(locale, DateOnly.FromDateTime(local.DateTime), DateStyle.Full)),
            ("time", LocaleFormat.Time(locale, TimeOnly.FromDateTime(local.DateTime))));
    }

    /// <summary>The local calendar day of a target, for seeding the settings date picker. [C-53]</summary>
    public static DateTimeOffset LocalDate(DateTimeOffset target, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var local = TimeZoneInfo.ConvertTime(target, zone);
        return new DateTimeOffset(local.Date, local.Offset);
    }

    /// <summary>The local time of day of a target, for seeding the settings time picker. [C-53]</summary>
    public static TimeSpan LocalTimeOfDay(DateTimeOffset target, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return TimeZoneInfo.ConvertTime(target, zone).TimeOfDay;
    }

    /// <summary>
    /// [C-55] Build a UTC target from a picked local day and time of day, or <c>null</c> when there
    /// is nothing usable to build from.
    /// <para>
    /// Null, never "now". The original had a bug here: clearing the date field wrote
    /// <c>new Date()</c> back to the timer, silently retargeting it to the current instant and
    /// refilling the field the user had just cleared. A caller that gets <c>null</c> keeps the
    /// target it already had, which is the only safe reading of "the user cleared the field".
    /// </para>
    /// <para>
    /// A local time that does not exist — the hour a DST jump skips — is also <c>null</c> rather than
    /// a guess, for the same reason.
    /// </para>
    /// </summary>
    public static DateTimeOffset? CombineLocal(DateTimeOffset? date, TimeSpan? timeOfDay, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        if (date is not { } day || timeOfDay is not { } time)
        {
            return null;
        }

        if (time < TimeSpan.Zero || time >= Day)
        {
            return null;
        }

        var midnight = day.DateTime.Date;

        // A picker cannot reach this, but a persisted target can, and DateTime.Add throws on overflow.
        if (midnight > DateTime.MaxValue - time)
        {
            return null;
        }

        var local = DateTime.SpecifyKind(midnight + time, DateTimeKind.Unspecified);

        if (zone.IsInvalidTime(local))
        {
            return null;
        }

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }

    /// <summary>The name for a format in the settings picker. [C-11]</summary>
    public static string FormatLabel(CountdownFormat format, Locale locale) => (format switch
    {
        CountdownFormat.Days => CountdownStr.WidgetsA_Countdown_Format_Days,
        CountdownFormat.DaysHoursMinutes => CountdownStr.WidgetsA_Countdown_Format_Dhm,
        CountdownFormat.DaysHoursMinutesSeconds => CountdownStr.WidgetsA_Countdown_Format_Dhms,
        _ => CountdownStr.WidgetsA_Countdown_Format_Auto,
    }).Text(locale);
}
