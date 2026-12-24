using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>[S-21142] The days a screen-time chart shows, oldest first, and which of them is the chosen one.</summary>
/// <param name="Hot">The chosen day's place in <paramref name="Days"/>.</param>
public sealed record ScreenTimeWindow(IReadOnlyList<ScreenTimeDay> Days, int Hot);

/// <summary>What a day or a window is set against: what is usual for it, what came before it.</summary>
public static partial class ScreenTimeRules
{
    /// <summary>[S-21140] The same weekday this many weeks back is what is usual for a day.</summary>
    public const int UsualWeeks = 4;

    /// <summary>[S-21140] Fewer recorded weekdays than this are no habit: every finished day counts then.</summary>
    public const int UsualLeast = 2;

    /// <summary>[S-21140] The days of history a day <paramref name="back"/> days before today is compared over: today and four weeks before the day.</summary>
    public static int UsualRange(int back) => Math.Max(0, back) + (UsualWeeks * 7) + 1;

    /// <summary>Whether anything was recorded on <paramref name="day"/>: a day without a record is not a day of no use.</summary>
    public static bool Recorded(ScreenTimeDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        return day.TotalSeconds > 0 || day.Apps.Count > 0;
    }

    /// <summary>The seconds shown of <paramref name="day"/>: all its apps but the hidden ones, or <paramref name="app"/>'s alone.</summary>
    public static long Seconds(ScreenTimeDay day, IReadOnlySet<string> hidden, string? app = null)
    {
        ArgumentNullException.ThrowIfNull(day);
        return Sum(Visible(day.Apps, hidden).Where(a => app is null || a.App == app));
    }

    /// <summary>
    /// [S-21140] What is usual on <paramref name="date"/>: the average of the same weekday in the four weeks before it, over the
    /// weeks with a record; with fewer than two of those, the average of every finished recorded day of
    /// <paramref name="range"/> but the day itself; null with none. <paramref name="range"/> is oldest first and ends today,
    /// which is not finished and never counts. <paramref name="app"/>: that app's time alone, a recorded day without it as none.
    /// </summary>
    public static double? Usual(IReadOnlyList<ScreenTimeDay> range, LocalDay date, IReadOnlySet<string> hidden, string? app = null)
    {
        ArgumentNullException.ThrowIfNull(range);
        if (range.Count == 0)
        {
            return null;
        }

        var finished = range.Take(range.Count - 1).Where(d => d.Date != date.Key && Recorded(d)).ToList();
        var weekdays = Enumerable.Range(1, UsualWeeks).Select(week => date.AddDays(-7 * week).Key).ToHashSet(StringComparer.Ordinal);
        var same = finished.Where(d => weekdays.Contains(d.Date)).ToList();
        var counted = same.Count >= UsualLeast ? same : finished;
        return counted.Count > 0 ? counted.Average(d => (double)Seconds(d, hidden, app)) : null;
    }

    /// <summary>
    /// [S-21142] The <paramref name="length"/> days a chart shows for the day <paramref name="back"/> days before today: they end
    /// today while they hold the day, else with the day.
    /// </summary>
    public static ScreenTimeWindow Window(IReadOnlyList<ScreenTimeDay> range, int length, int back)
    {
        ArgumentNullException.ThrowIfNull(range);
        var past = Math.Max(0, back);
        var end = past < length ? range.Count : Math.Max(0, range.Count - past);
        var days = range.Take(end).TakeLast(Math.Max(0, length)).ToList();
        return new ScreenTimeWindow(days, days.Count - 1 - (past < length ? Math.Min(past, Math.Max(0, days.Count - 1)) : 0));
    }

    /// <summary>
    /// [S-21141] The seconds of the <paramref name="length"/> days before the last <paramref name="length"/> of
    /// <paramref name="range"/> (the week before, the 30 days before); null where none of them has a record.
    /// </summary>
    public static long? Before(IReadOnlyList<ScreenTimeDay> range, int length, IReadOnlySet<string> hidden, string? app = null)
    {
        ArgumentNullException.ThrowIfNull(range);
        var before = range.Take(Math.Max(0, range.Count - length)).TakeLast(Math.Max(0, length)).Where(Recorded).ToList();
        return before.Count > 0 ? before.Sum(d => Seconds(d, hidden, app)) : null;
    }
}
