using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-3331] [S-11505] [S-17410] The window's days on the one chart under the total's item (the Graph below look, WR-85): one
/// column per day, oldest left, each its day's total (a focused app's seconds that day while one is focused, [S-3333])
/// against the busiest, in its track from the item's foot to the card's; the window's two ends under the columns. Pure.
/// </summary>
public static class ScreenTimeBars
{
    /// <summary>[S-11505] The columns' own height at the natural card.</summary>
    public const double Columns = 60;

    /// <summary>
    /// [S-3333] Each day's seconds: the day's total, or <paramref name="app"/>'s on it (null: the total), hidden apps left out.
    /// </summary>
    public static IReadOnlyList<long> Values(IReadOnlyList<ScreenTimeDay> days, IReadOnlySet<string> hidden, string? app)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(hidden);
        return [.. days.Select(day => day.Apps
            .Where(a => !hidden.Contains(a.App) && (app is null || a.App == app))
            .Sum(a => Math.Max(0, a.Seconds)))];
    }

    /// <summary>[S-3331] An end's words: a week's weekday ("Fri"), a month's date ("Sep 30").</summary>
    public static string End(Locale locale, string date, int days)
        => LocalDay.TryParse(date, out var day)
            ? days <= 7 ? LocaleFormat.WeekdayName(locale, day.Date.DayOfWeek, NameWidth.Short) : LocaleFormat.Date(locale, day.Date, DateStyle.MonthDayShort)
            : date;

    /// <summary>
    /// [S-11505] [S-15774] What the one chart draws across a plot <paramref name="width"/> wide: a column per day in equal cells,
    /// each its share of the busiest (an empty window: every column its track alone), <paramref name="caption"/> over the plot
    /// (why it is empty; none else), the window's <paramref name="ends"/> at its foot. It stands under the item: nothing over it.
    /// </summary>
    public static ChartModel Chart(IReadOnlyList<long> values, ChartEnds ends, string caption, double width)
    {
        ArgumentNullException.ThrowIfNull(values);
        var busiest = values.Count == 0 ? 0 : values.Max();
        return new ChartModel
        {
            Type = ChartType.Bars,
            Low = 0,
            High = Math.Max(1, busiest),
            Ends = ends,
            Tracks = true,
            Caption = caption,
            Series = [.. values.Select((seconds, i) => new ChartSample(HourGraphRules.X(i, values.Count, width), seconds))],
        };
    }

    /// <summary>
    /// [S-11505] [S-17410] The card of <paramref name="item"/> (the total's row item) with the days under it: the item's widths,
    /// its height and under it the columns and the ends' line (whole cells; a new card's), its least the ends' line over a plot
    /// of an inset. A graph: relaxed in height ([S-12410]).
    /// </summary>
    public static WidgetSizing Sizing(WidgetSizing item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var (_, foot) = ChartPlot.Keeps(Chart([], new ChartEnds(string.Empty, string.Empty), string.Empty, 0));
        var grid = ItemGrid.Default();
        var rows = item.Natural.Height;
        return WidgetSizing.Range(
            new(item.Min.Width, rows + grid.Whole(foot + FamilySpace.Inset)),
            new(item.Natural.Width, rows + grid.Whole(Columns + foot)),
            new(item.Max.Width, rows + grid.Whole((3 * Columns) + foot))) with { Room = StretchRoom.Picture };
    }
}
