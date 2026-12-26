using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-6752] A graph widget's chart look, the same two settings on every graph kind (owner, 2026-11-19: "the widgets have
/// to much variance in themselves. they should reuse more of the same components"): its <see cref="Chart"/> type, one of
/// the <see cref="ChartTypes"/> its data has (the first the kind's own look until now, so a new widget looks as it did),
/// and its <see cref="Detail"/>, Simple by default. Shared settings ([S-11750]): several graphs selected set them once.
/// </summary>
public interface IChartLooks
{
    /// <summary>How the series is drawn; repaired to <see cref="DefaultChart"/> when it is not one of <see cref="ChartTypes"/>.</summary>
    ChartType Chart { get; set; }

    /// <summary>Simple, or Detailed: the grid and values, the times, the low, the high and the latest marked.</summary>
    ChartDetail Detail { get; set; }

    /// <summary>The types this kind offers, in the page's order.</summary>
    IReadOnlyList<ChartType> ChartTypes { get; }

    /// <summary>The kind's own type: what it drew before there was a choice.</summary>
    ChartType DefaultChart { get; }

    /// <summary>Whether the kind offers Detailed (a grid of small charts, the cores', does not: no room to write in).</summary>
    bool OffersDetail { get; }
}

/// <summary>
/// [S-22966] The graph every widget with a course over time has (WR-198): bars, an area or a line, bars on a new one. A config adds
/// <see cref="IChartLooks.Chart"/>, its copy and its repair, and says when it draws the graph at all.
/// </summary>
public interface IGraphLook : IChartLooks, IOffersShared
{
    /// <summary>Whether the graph is what it draws now: its type and, [S-24223], the time it is of are settings only then.</summary>
    bool DrawsGraph => true;

    /// <summary>Nothing is written in the graph (WR-187).</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    IReadOnlyList<ChartType> IChartLooks.ChartTypes => ChartLooks.Graphs;

    ChartType IChartLooks.DefaultChart => ChartType.Bars;

    bool IChartLooks.OffersDetail => false;

    bool IOffersShared.Offers(string key) => DrawsGraph || (key != SharedSettings.ChartType.Key && key != SharedSettings.TimeSpan.Key && key != SharedSettings.MetricSpan.Key);
}

/// <summary>[S-6752] The rules over <see cref="IChartLooks"/>: the type drawn and the repair of one a kind does not offer.</summary>
public static class ChartLooks
{
    /// <summary>[S-22966] A graph's types (WR-198), the page's order; candles come before them where there are periods with an open, a high, a low and a close.</summary>
    public static IReadOnlyList<ChartType> Graphs { get; } = [ChartType.Bars, ChartType.Area, ChartType.Line];

    /// <summary>[S-22966] What <paramref name="config"/>'s graph is drawn as; bars for one that has no choice.</summary>
    public static ChartType Drawn(WidgetConfig? config) => config is IGraphLook looks ? Effective(looks) : ChartType.Bars;

    /// <summary>The type drawn: the chosen one when the kind offers it, else the kind's own.</summary>
    public static ChartType Effective(IChartLooks looks)
    {
        ArgumentNullException.ThrowIfNull(looks);
        return looks.ChartTypes.Contains(looks.Chart) ? looks.Chart : looks.DefaultChart;
    }

    /// <summary>The detail drawn: Simple where the kind offers no other.</summary>
    public static ChartDetail EffectiveDetail(IChartLooks looks)
    {
        ArgumentNullException.ThrowIfNull(looks);
        return looks.OffersDetail && Enum.IsDefined(looks.Detail) ? looks.Detail : ChartDetail.Simple;
    }

    /// <summary>[S-6752] A type the kind does not offer (a hand-edited file) is its own type again, and a detail it has not Simple: said, never silent.</summary>
    public static IReadOnlyList<string> Repair(IChartLooks looks, string kind)
    {
        ArgumentNullException.ThrowIfNull(looks);
        var notes = new List<string>();
        if (Effective(looks) != looks.Chart)
        {
            notes.Add($"{kind}: chart type {looks.Chart} is not offered; {looks.DefaultChart}");
            looks.Chart = looks.DefaultChart;
        }

        if (EffectiveDetail(looks) != looks.Detail)
        {
            notes.Add($"{kind}: chart detail {looks.Detail} is not offered; {ChartDetail.Simple}");
            looks.Detail = ChartDetail.Simple;
        }

        return notes;
    }

    /// <summary>Copy the two settings onto <paramref name="to"/> (a Clone).</summary>
    public static void Copy(IChartLooks from, IChartLooks to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        to.Chart = from.Chart;
        to.Detail = from.Detail;
    }
}
