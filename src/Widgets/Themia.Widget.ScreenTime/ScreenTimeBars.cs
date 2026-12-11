using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-3331] [S-11505] The Bars face on the one chart (WR-25, owner 2026-12-11: the screen-time widgets "cleaned up with the
/// rules i already gave you"): one column per day of the window, oldest left, each its day's total (a focused app's seconds
/// that day while one is focused, [S-3333]) against the busiest, in its track from the card's top inset to its foot; the
/// window's two ends under the columns. Pure.
/// </summary>
public static class ScreenTimeBars
{
    public const double Narrowest = 200;

    public const double NaturalWidth = 300;

    public const double Widest = 520;

    /// <summary>[S-11505] The columns' own height at the natural card.</summary>
    public const double Columns = 72;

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
    /// (why it is empty; none else), the window's <paramref name="ends"/> at its foot.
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
            Over = FamilySpace.Inset,
            Ends = ends,
            Tracks = true,
            Caption = caption,
            Series = [.. values.Select((seconds, i) => new ChartSample(HourGraphRules.X(i, values.Count, width), seconds))],
        };
    }

    /// <summary>
    /// [S-11505] Its card: the inset over the columns, the columns and the ends' line under them; 200..520 wide (a new one 300),
    /// its least the ends' line over a plot (the inset, the line, the inset, in whole cells). A graph: relaxed.
    /// </summary>
    public static WidgetSizing Sizing()
    {
        var (_, foot) = ChartPlot.Keeps(Chart([], new ChartEnds(string.Empty, string.Empty), string.Empty, 0));
        var height = FamilySpace.Inset + Columns + foot;
        var least = Math.Min(height, ItemGrid.Default().Whole(FamilySpace.Inset + foot + FamilySpace.Inset));
        return WidgetSizing.Range(new(Narrowest, least), new(NaturalWidth, height), new(Widest, height));
    }
}
