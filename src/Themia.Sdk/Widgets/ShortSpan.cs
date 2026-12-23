using System.Globalization;
using Themia.Core.Localization;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21550] A timer's time where its card is too small for the clock: the minutes alone in the smallest box, hours and
/// minutes in the next. The largest unit stays and the finer ones leave first, so a run past an hour is never read as minutes.
/// </summary>
public static class ShortSpan
{
    /// <summary>[S-21550] The one figure of a box 20 wide: <c>1h</c> from an hour, <c>5′</c> from a minute, <c>42″</c> under it; whole units begun, not rounded.</summary>
    public static string One(Locale locale, TimeSpan span)
    {
        var at = Held(span);
        var (id, name, value) = at switch
        {
            _ when at >= TimeSpan.FromHours(1) => (Str.Timers_Short_Hours, "hours", (long)at.TotalHours),
            _ when at >= TimeSpan.FromMinutes(1) => (Str.Timers_Short_Minutes, "minutes", (long)at.TotalMinutes),
            _ => (Str.Timers_Short_Seconds, "seconds", (long)at.TotalSeconds),
        };
        return Strings.Format(locale, id, (name, LocaleFormat.Integer(locale, value)));
    }

    /// <summary>[S-21550] The figure of a box 40 wide: <c>5:47</c> under an hour; from there the seconds leave, <c>1:02h</c>.</summary>
    public static string Two(Locale locale, TimeSpan span)
    {
        var at = Held(span);
        var culture = CultureInfo.InvariantCulture;
        return at >= TimeSpan.FromHours(1)
            ? Strings.Format(locale, Str.Timers_Short_HoursMinutes,
                ("hours", LocaleFormat.Integer(locale, (long)at.TotalHours)),
                ("minutes", LocaleFormat.Digits(locale, at.Minutes.ToString("00", culture))))
            : LocaleFormat.Digits(locale, string.Create(culture, $"{at.Minutes}:{at.Seconds:00}"));
    }

    private static TimeSpan Held(TimeSpan span) => span < TimeSpan.Zero ? TimeSpan.Zero : span;
}
