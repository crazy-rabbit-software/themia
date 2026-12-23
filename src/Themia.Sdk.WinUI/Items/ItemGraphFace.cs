using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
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
/// [S-17601] [S-17602] [S-20740] One item with its graph, a reusable face of the item base (the readings', a quote's): the item as
/// a lone row (<see cref="List"/>, [S-20604]) and its history behind it, or under or beside it, as <see cref="GraphForms"/> shares
/// the card between the two. At the natural size the item is the very row it is without a graph (WR-18).
/// </summary>
public sealed partial class ItemGraphFace : Panel
{
    private readonly ItemGraphView _graph;
    private GraphFit? _fit;

    public ItemGraphFace(IWidgetHost host, ItemGraphAt at)
    {
        At = at;
        List = new ItemList(host) { Margin = default, Alone = true };
        _graph = new ItemGraphView(at);
        ListEdge.Apply(this);
        Background = Family.Brush(ColourRole.Clear);
        Children.Add(_graph);
        Children.Add(List);
    }

    /// <summary>Where its graph stands.</summary>
    public ItemGraphAt At { get; }

    /// <summary>The item's list: its lights, opening and menus are the list's.</summary>
    public ItemList List { get; }

    /// <summary>Show the one of <paramref name="items"/> as <paramref name="draw"/> says, and the first of <paramref name="graphs"/>.</summary>
    public void Show(IReadOnlyList<Item> items, ItemDraw draw, IReadOnlyList<ItemGraph> graphs)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(draw);
        ArgumentNullException.ThrowIfNull(graphs);
        List.Show(items, draw);
        _graph.Show(graphs.Count == 0 ? ItemGraph.Empty : graphs[0]);
        InvalidateMeasure();
    }

    /// <summary>The card's box (the face stands on its top edge).</summary>
    public void Size(WidgetArea area)
    {
        List.Size(area);
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0;
        if (Part(width, height) is null)
        {
            // Not drawn yet: its first measure draws it, and its parts can be read.
            List.Measure(new Size(width, height));
        }

        _fit = Part(width, height);
        var (item, plot) = Boxes(width, height);
        List.Measure(new Size(item.Width, item.Height));
        _graph.Visibility = plot.Width > 0 && plot.Height > 0 ? Visibility.Visible : Visibility.Collapsed;
        _graph.Measure(new Size(plot.Width, plot.Height));
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _fit = Part(finalSize.Width, finalSize.Height) ?? _fit;
        var (item, plot) = Boxes(finalSize.Width, finalSize.Height);
        List.Arrange(item);
        _graph.Arrange(plot);
        return finalSize;
    }

    /// <summary>[S-20056] What the item reaches past the card's sides (a transparent card, whose padding is outside it).</summary>
    private double Side => -List.Margin.Left;

    private GraphFit? Part(double width, double height)
    {
        if (List.Children.OfType<ItemView>().FirstOrDefault()?.LoneParts is not { } parts)
        {
            return null;
        }

        // The same texts in the same box stand the same: a reading that ticks every second is not fitted anew.
        width += 2 * Side;
        if (_held is not { } held || held.Width != width || held.Height != height || !Same(held.Parts, parts))
        {
            _held = held = (parts, width, height, GraphForms.Fit(parts, At, width, height));
        }

        return held.Fit;
    }

    private (RowParts Parts, double Width, double Height, GraphFit Fit)? _held;

    private static bool Same(RowParts a, RowParts b)
        => a with { Wrapped = null } == b with { Wrapped = null } && (a.Wrapped ?? []).SequenceEqual(b.Wrapped ?? []);

    /// <summary>The item's slot (its margin takes it past the card's sides) and the plot's box, in the face's DIPs.</summary>
    private (Rect Item, Rect Plot) Boxes(double width, double height)
    {
        if (_fit is not { } fit)
        {
            return (new Rect(0, 0, width, height), default);
        }

        // On whole device pixels: the layout rounds any other box to them, and an item fitted to the one box and arranged in the
        // other takes a new scale at every pass and never settles.
        var pixels = XamlRoot?.RasterizationScale ?? 1;
        double Snap(double length) => Math.Round(length * pixels) / pixels;
        var item = new Rect(fit.Item.X, Snap(fit.Item.Y), Snap(Math.Max(0, fit.Item.Width - (2 * Side))), Snap(fit.Item.Height));
        if (fit.Form == GraphForm.Alone)
        {
            return (item, default);
        }

        var top = Snap(fit.Plot.Y);
        var left = Snap(Math.Max(0, fit.Plot.X - Side));
        var right = Math.Min(width, fit.Plot.X + fit.Plot.Width - Side);
        return (item, new Rect(left, top, Math.Max(0, right - left), Math.Max(0, height - top)));
    }
}
