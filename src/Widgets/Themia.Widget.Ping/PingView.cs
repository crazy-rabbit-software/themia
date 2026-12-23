using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Gauge;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17862] The ping meter: its own view (owner, 2026-12-09: "the metric view should be removed as it does not fit into our concept.
/// (the features of it should be moved into the individual widgets)"): its reading (<see cref="PingPart"/>, watched through
/// the <see cref="MeterFeed"/>) on the bases its style draws: the item base's item (<see cref="ItemList"/>), the same item over
/// its graph or with its graph under it (<see cref="ItemGraphFace"/>, [S-17603]). It lays nothing out of its own.
/// </summary>
internal sealed partial class PingView : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IMeterFace, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The item keeps its sides' inset; a graph and the gauge keep the card's box and move their words out themselves.</summary>
    public ContentInset Inset => _list is null ? ContentInset.None : ContentInset.Rows;

    private WidgetGround _ground;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        Lay();
    }

    private readonly IWidgetHost _host;
    private readonly MeterFeed _feed;

    // [S-1170] [S-12481] The problem glyph over the content's top end: the caution warning while the host does not answer,
    // nothing while it does or while the first probe is out (no success green, [S-6706]).
    private readonly FontIcon _problem = ToolLine.Problem(string.Empty);

    private MeterLook? _look;
    private FrameworkElement? _shown;
    private ItemList? _list;
    private ItemGraphFace? _graph;
    private GaugeView? _gauge;
    private WidgetArea _area;

    public PingView(IWidgetHost host)
    {
        _host = host;
        _feed = new MeterFeed(host, this, new PingMeter(), this);
        _problem.Visibility = Visibility.Collapsed;
        _problem.HorizontalAlignment = HorizontalAlignment.Right;
        _problem.VerticalAlignment = VerticalAlignment.Top;
        _problem.Margin = new Thickness(0, FamilySpace.S1, FamilySpace.Inset, 0);
        Canvas.SetZIndex(_problem, 1);
        Children.Add(_problem);
    }

    /// <inheritdoc />
    public CardOpen? Opens => _feed.Opens;

    /// <summary>[S-1167] The reading's commands on the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _feed.ContextActions;

    public void Bind(IWidgetSurface surface) => _feed.Bind(surface);

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Use(config);
        _feed.Attach(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Use(config);
        _feed.ApplyConfig(config);
    }

    /// <summary>[S-663] The box: the item's one size, its graph's length; the gauge scales itself.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    public void Detach() => _feed.Detach();

    /// <summary>[S-6300] The base the config's style draws on, built once a style; the last one let go ([S-6005]).</summary>
    private void Use(WidgetConfig config)
    {
        var look = _feed.Source.Look(config);
        if (look == _look)
        {
            return;
        }

        _look = look;
        if (_shown is not null)
        {
            Children.Remove(_shown);
        }

        _list = null;
        _graph = null;
        _gauge = null;
        if (look == MeterLook.Gauge)
        {
            _gauge = new GaugeView();
            _gauge.Use(new GaugeSpec(MeterSizing.Identified(look, _feed.Source.Reading)));
            _shown = _gauge;
        }
        else if (MeterSizing.GraphAt(look) is { } at)
        {
            _graph = new ItemGraphFace(_host, at);
            _graph.List.LightsItems = false;
            _shown = _graph;
        }
        else
        {
            // [S-15745] The card lights as one (its click opens something): the list's own light is off.
            _list = new ItemList(_host) { LightsItems = false, Alone = true };
            _shown = _list;
        }

        Children.Insert(0, _shown);
        Lay();
    }

    private void Lay()
    {
        _gauge?.ApplyGround(_ground);
        if (!_area.IsMeasured)
        {
            return;
        }

        _list?.Size(_area);
        if (_graph is not null)
        {
            GraphEdges.Size(_graph, _area, _ground);
        }
    }

    /// <summary>[S-6330] A reading on the base: the gauge's fill, or the reading's items (with their graph).</summary>
    public void Show(MeterReading reading, ColourRole role)
    {
        // [S-1170] The problem glyph while the host does not answer, its status on hover; nothing otherwise.
        var offline = PingPart.StatusOf(reading) == PingStatus.Offline;
        _problem.Visibility = offline ? Visibility.Visible : Visibility.Collapsed;
        ToolTipService.SetToolTip(_problem, offline ? PingStats.StatusText(PingStatus.Offline) : null);

        if (_gauge is { } gauge)
        {
            gauge.Show(_feed.Gauge(reading, role));
            ToolTipService.SetToolTip(gauge, _feed.Tip(reading));
            return;
        }

        Draw(_feed.Source.Items(reading, role), role);
    }

    /// <summary>[S-11912] [S-11914] The reading at a moment pointed at: its value then, its time beside it or as the item's detail.</summary>
    public void Moment(string value, string caption)
    {
        if (_gauge is { } gauge)
        {
            gauge.Show(_feed.Gauge(value, caption));
        }
        else if (_feed.Items(value, caption) is { } items)
        {
            Draw(items, ColourRole.Accent);
        }
    }

    /// <summary>[S-12814] The gauge keeps its scale while it stands at a moment; an item has one size.</summary>
    public void Hold(bool held)
    {
        if (_gauge is { } gauge)
        {
            gauge.Hold = held;
        }
    }

    private void Draw(IReadOnlyList<Item> items, ColourRole role)
    {
        var draw = MeterFeed.Draw(items);
        if (_graph is { } graph)
        {
            graph.Show(items, draw, [_feed.Graph(role)]);
        }
        else
        {
            _list?.Show(items, draw);
        }
    }
}
