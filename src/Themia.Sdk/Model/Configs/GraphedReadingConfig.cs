using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-17720] A reading whose item can draw its history (the item base's graph, behind it or under it): what every such
/// reading's config shares, the graph's type (owner, 2026-12-08: "there should also be different graph types for the graph
/// versions of the base widget. like bar graph, candlestick, filled area and the line one."). One of
/// <see cref="ChartLooks.Graphs"/>, the filled area a new widget's; no Detailed (an item's graph writes nothing on itself).
/// The shared chart setting ([S-6752], [S-11750]): several graphed readings selected set it once.
/// </summary>
public abstract class GraphedReadingConfig : ReadingConfig, IChartLooks, IOffersShared
{
    /// <summary>[S-17720] Whether the current style draws the graph (Graph behind, Graph below): the type is its setting only then.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DrawsGraph => GraphStyle;

    /// <summary>The kind's word on its own style enum (protected: never a stored key).</summary>
    protected abstract bool GraphStyle { get; }

    /// <summary>[S-17720] The graph's type is the config's while its style draws the graph: a page shows its line, and a group's page sets it, only then.</summary>
    bool IOffersShared.Offers(string key) => key != SharedSettings.ChartType.Key || DrawsGraph;

    /// <summary>[S-17720] How the item's graph draws its series.</summary>
    public ChartType Chart { get; set; } = ChartType.Area;

    /// <summary>An item's graph is Simple: it writes no grid, values or times.</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    IReadOnlyList<ChartType> IChartLooks.ChartTypes => ChartLooks.Graphs;

    ChartType IChartLooks.DefaultChart => ChartType.Area;

    bool IChartLooks.OffersDetail => false;

    /// <summary>[S-17720] A type that is none of the graph's (a hand-edited file) is the filled area again, said.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.ToString())];
}
