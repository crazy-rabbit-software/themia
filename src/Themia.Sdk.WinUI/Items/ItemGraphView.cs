using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-17601] One item's graph on the one chart ([S-6750]): its <see cref="ItemGraph"/> as <see cref="ItemGraphs.Model"/>
/// lays it for the box's width, in the graph's role; behind an item it stays faint (<see cref="ItemGraphs.BehindStrength"/>
/// on the whole chart, its line and its wash). Its box is the plot, edge to edge; time runs left to right in every language.
/// </summary>
public sealed partial class ItemGraphView : Grid
{
    private readonly Chart _chart = new() { FlowDirection = FlowDirection.LeftToRight };
    private ItemGraph _graph = ItemGraph.Empty;

    public ItemGraphView(ItemGraphAt at)
    {
        At = at;
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Opacity = at == ItemGraphAt.Behind ? ItemGraphs.BehindStrength : 1;
        Children.Add(_chart);
        _chart.Show(size => ItemGraphs.Model(_graph, size.Width));
    }

    /// <summary>Where it stands.</summary>
    public ItemGraphAt At { get; }

    /// <summary>[S-24021] How strong the fill under its line is; a chart's own wash unless it says another.</summary>
    public double Wash
    {
        get => _chart.Wash;
        init => _chart.Wash = value;
    }

    /// <summary>Draw <paramref name="graph"/> now (and again whenever the box changes).</summary>
    public void Show(ItemGraph graph)
    {
        _graph = graph ?? ItemGraph.Empty;
        _chart.Role(_graph.Role);
        _chart.Show(size => ItemGraphs.Model(_graph, size.Width));
    }
}
