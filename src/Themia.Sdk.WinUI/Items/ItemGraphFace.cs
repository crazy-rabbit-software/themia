using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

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

    /// <summary>Draw <paramref name="graph"/> now (and again whenever the box changes).</summary>
    public void Show(ItemGraph graph)
    {
        _graph = graph ?? ItemGraph.Empty;
        _chart.Role(_graph.Role);
        _chart.Show(size => ItemGraphs.Model(_graph, size.Width));
    }
}

/// <summary>
/// [S-17601] [S-17602] Items with their graphs, a reusable face of the item base (the readings', a quote's): the items as the
/// one list draws them (<see cref="List"/>, standing on the card's top edge) and each its history behind it (one graph per
/// item, its row's box edge to edge, the last to the card's foot), or under them one plot from the rows' foot to the card's
/// foot and both edges (the first graph; a second series in it is drawn tertiary). The items are the same items, the same
/// size and in the same place as without a graph: nothing of them moves for it (WR-18).
/// </summary>
public sealed partial class ItemGraphFace : Panel
{
    private readonly List<ItemGraphView> _graphs = [];
    private WidgetArea _area;
    private ItemShape _shape = ItemShape.Device;
    private int _items = 1;

    public ItemGraphFace(IWidgetHost host, ItemGraphAt at)
    {
        At = at;
        List = new ItemList(host) { Margin = default };
        ListEdge.Apply(this);
        Background = Family.Brush(ColourRole.Clear);
        Children.Add(List);
    }

    /// <summary>Where its graphs stand.</summary>
    public ItemGraphAt At { get; }

    /// <summary>The items' list: its lights, opening and menus are the list's.</summary>
    public ItemList List { get; }

    /// <summary>
    /// Show <paramref name="items"/> as <paramref name="draw"/> says, and <paramref name="graphs"/>: behind, the graph of each
    /// item by its index (the last for items past them); under, the first.
    /// </summary>
    public void Show(IReadOnlyList<Item> items, ItemDraw draw, IReadOnlyList<ItemGraph> graphs)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(draw);
        ArgumentNullException.ThrowIfNull(graphs);
        List.Show(items, draw);
        var recount = Math.Max(1, items.Count) != _items || draw.Shape != _shape;
        (_items, _shape) = (Math.Max(1, items.Count), draw.Shape);

        var wanted = At == ItemGraphAt.Behind ? _items : 1;
        while (_graphs.Count > wanted)
        {
            Children.Remove(_graphs[^1]);
            _graphs.RemoveAt(_graphs.Count - 1);
        }

        while (_graphs.Count < wanted)
        {
            var graph = new ItemGraphView(At);

            // Behind the list: first in the panel's children.
            Children.Insert(0, graph);
            _graphs.Add(graph);
        }

        for (var i = 0; i < _graphs.Count; i++)
        {
            _graphs[i].Show(graphs.Count == 0 ? ItemGraph.Empty : graphs[Math.Min(i, graphs.Count - 1)]);
        }

        if (recount)
        {
            InvalidateArrange();
        }
    }

    /// <summary>The card's box (the face stands on its top edge).</summary>
    public void Size(WidgetArea area)
    {
        _area = area;
        List.Size(area);
        InvalidateMeasure();
    }

    /// <summary>One item row's height on the card's grid.</summary>
    private double Pitch => ItemLayout.Size(ItemStyle.List, _shape, ItemCells.Base, _area.Grid(XamlRoot?.RasterizationScale ?? 1)).Height;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0;
        var (top, plot) = ItemGraphs.Plot(At, 0, _items, Pitch, height);
        List.Measure(new Size(width, At == ItemGraphAt.Under ? top : height));
        foreach (var graph in _graphs)
        {
            graph.Measure(new Size(width, plot));
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var pitch = Pitch;
        var (rows, _) = ItemGraphs.Plot(ItemGraphAt.Under, 0, _items, pitch, finalSize.Height);
        List.Arrange(new Rect(0, 0, finalSize.Width, At == ItemGraphAt.Under ? rows : finalSize.Height));
        for (var i = 0; i < _graphs.Count; i++)
        {
            var (top, height) = ItemGraphs.Plot(At, i, _items, pitch, finalSize.Height);
            _graphs[i].Arrange(new Rect(0, top, finalSize.Width, Math.Max(0, height)));
        }

        return finalSize;
    }
}
