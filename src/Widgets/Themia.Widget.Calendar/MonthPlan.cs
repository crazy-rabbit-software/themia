using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk;

namespace Themia.Widget.Calendar;

/// <summary>[S-11547] How a month chip is drawn: a span's bar (all-day, several days, a birthday) or a timed event's line.</summary>
public enum MonthChipLook
{
    /// <summary>On the chip fill, its calendar's colour as the bar at its start, across the days it covers.</summary>
    Bar,

    /// <summary>No fill: its calendar's dot, the start time where the column holds it, the title.</summary>
    Timed,
}

/// <summary>[S-11544] [S-21822] The weeks a month draws, and how a chip of the week's band looks. Pure: pinned by tests, never by eye.</summary>
public static class MonthPlan
{
    /// <summary>[S-11544] The first day of each of the six week rows the month of <paramref name="anchor"/> draws.</summary>
    public static IReadOnlyList<DateOnly> Weeks(DateOnly anchor, WeekStartDay start)
    {
        var cells = CalendarRules.MonthCells(anchor, start);
        return [.. Enumerable.Range(0, CalendarSizing.MonthWeeks).Select(r => cells[r * 7])];
    }

    /// <summary>[S-21822] The first day of each week the month of <paramref name="anchor"/> has a day in: four to six.</summary>
    public static IReadOnlyList<DateOnly> Shown(DateOnly anchor, WeekStartDay start)
        => [.. Weeks(anchor, start).Where(w => (w.Year, w.Month) == (anchor.Year, anchor.Month) || (w.AddDays(6).Year, w.AddDays(6).Month) == (anchor.Year, anchor.Month))];

    /// <summary>[S-11547] A chip's look: a bar for an all-day event, one over several days or a birthday; a timed line otherwise.</summary>
    public static MonthChipLook Look(LaneItem chip, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(chip);
        return chip.Item.Event is { AllDay: false } e && !CalendarFit.IsMultiDay(e, zone) ? MonthChipLook.Timed : MonthChipLook.Bar;
    }
}
