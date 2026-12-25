using Themia.Core.Model;

namespace Themia.Core.Settings;

/// <summary>[S-23312] What the date picker shows: a month's days, a year's months, or a decade's years.</summary>
public enum CalendarLevel
{
    Days,
    Months,
    Years,
}

/// <summary>[S-23312] The date picker's months and years, as Windows' calendar goes up to them from its title.</summary>
public static class MomentCalendar
{
    /// <summary>The months and the years stand four to a line, three lines.</summary>
    public const int Across = 4;

    public const int Cells = 12;

    /// <summary>What a click on the title goes up to; the years are the top.</summary>
    public static CalendarLevel Up(CalendarLevel level) => level == CalendarLevel.Days ? CalendarLevel.Months : CalendarLevel.Years;

    /// <summary>What picking a month or a year goes down to.</summary>
    public static CalendarLevel Down(CalendarLevel level) => level == CalendarLevel.Years ? CalendarLevel.Months : CalendarLevel.Days;

    /// <summary>The first year of the decade <paramref name="year"/> is in.</summary>
    public static int Decade(int year) => year / 10 * 10;

    /// <summary>
    /// The first of the month each cell of <paramref name="level"/> goes to: the year's twelve months, or the decade's ten years with the one before and
    /// the one after it, in the month shown. Null for a year the calendar does not have.
    /// </summary>
    public static IReadOnlyList<DateOnly?> Of(CalendarLevel level, DateOnly shown) => [.. Enumerable.Range(0, Cells).Select(i => level == CalendarLevel.Months
        ? new DateOnly(shown.Year, i + 1, 1)
        : Decade(shown.Year) - 1 + i is var year and >= 1 and <= 9999 ? new DateOnly(year, shown.Month, 1) : (DateOnly?)null)];

    /// <summary>
    /// The month a key goes to from <paramref name="from"/>'s among the months or the years: Left and Right one (<paramref name="mirrored"/>: the other
    /// way), Up and Down a line, Page Up and Page Down a year or a decade, Home and End its first and last. Null off the calendar.
    /// </summary>
    public static DateOnly? Move(CalendarLevel level, DateOnly from, MomentKey key, bool mirrored = false)
    {
        var years = level == CalendarLevel.Years;
        var at = years ? from.Year - Decade(from.Year) : from.Month - 1;
        var by = key switch
        {
            MomentKey.Left => mirrored ? 1 : -1,
            MomentKey.Right => mirrored ? -1 : 1,
            MomentKey.Up => -Across,
            MomentKey.Down => Across,
            MomentKey.PageUp => years ? -10 : -12,
            MomentKey.PageDown => years ? 10 : 12,
            MomentKey.Home => -at,
            MomentKey.End => (years ? 9 : 11) - at,
            _ => 0,
        };

        var month = (from.Year * 12) + from.Month - 1 + (years ? 12 * by : by);
        return month is >= 12 and < 12 * 10000 ? new DateOnly(month / 12, (month % 12) + 1, 1) : null;
    }
}
