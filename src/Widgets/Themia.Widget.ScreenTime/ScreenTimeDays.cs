using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-3331] [S-3333] [S-19241] The window's days as the item base's graph (Graph behind, Graph below; WR-86, WR-87: the
/// readings' one graph, as Disk's): one sample per day, oldest first, each its day's total (a focused app's seconds that day
/// while one is focused) against the busiest, in the chart type the config says. Pure.
/// </summary>
public static class ScreenTimeDays
{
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

    /// <summary>
    /// [S-19241] [S-15774] The days <paramref name="values"/> as the item's graph: a sample each, the window its slots (so a
    /// week's seven days span the plot), from nothing to the busiest day (an empty window lies at its baseline, WR-10), in
    /// <paramref name="type"/>, the accent's role (screen time has no pressure); [S-20747] disabled while nothing is
    /// <paramref name="recorded"/>.
    /// </summary>
    public static ItemGraph Graph(IReadOnlyList<long> values, ChartType type, bool recorded = true)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new ItemGraph([.. values.Select(v => (double)v)], Low: 0, High: 1, Scale: ItemGraphScale.Peak, Role: recorded ? ColourRole.Accent : ColourRole.TextDisabled, Slots: values.Count, Type: type);
    }
}
