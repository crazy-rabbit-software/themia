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
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17862] The GPU meter: its own view (owner, 2026-12-09: "the metric view should be removed as it does not fit into our concept.
/// (the features of it should be moved into the individual widgets)"): its reading (<see cref="GpuMeter"/>, watched through
/// the <see cref="MeterFeed"/>) on the bases its style draws: the item base's item (<see cref="ItemList"/>), the same item over
/// its graph or with its graph under it (<see cref="ItemGraphFace"/>, [S-17603]), or the gauge base (<see cref="GaugeView"/>, [S-17860]; with its graph behind, [S-18910]). It lays nothing out of its own.
/// </summary>
internal sealed partial class GpuView : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IMeterFace, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The item keeps its sides' inset.</summary>
    public ContentInset Inset => ContentInset.Rows;

    private WidgetGround _ground;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        Lay();
    }

    private readonly IWidgetHost _host;
    private readonly MeterFeed _feed;

    // [S-15745] The card lights as one (its click opens something): the list's own light is off.
    private readonly ItemList _list;
    private WidgetArea _area;

    public GpuView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(_host) { LightsItems = false, Alone = true };
        Children.Add(_list);
        _feed = new MeterFeed(host, this, new GpuMeter(), this);
    }

    /// <inheritdoc />
    public CardOpen? Opens => _feed.Opens;

    /// <summary>[S-1167] The reading's commands on the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _feed.ContextActions;

    public void Bind(IWidgetSurface surface) => _feed.Bind(surface);

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _feed.Attach(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _feed.ApplyConfig(config);
    }

    /// <summary>[S-663] The box: the item's one size, its graph's length; the gauge scales itself.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    public void Detach() => _feed.Detach();

    private void Lay()
    {
        if (_area.IsMeasured)
        {
            _list.Size(_area);
        }
    }

    /// <summary>[S-6330] A reading on the base: the gauge's fill, or the reading's items (with their graph).</summary>
    public void Show(MeterReading reading, ColourRole role)
    {
        Draw(_feed.Source.Items(reading, role));
    }

    /// <summary>[S-11912] [S-11914] The reading at a moment pointed at: its value then, its time beside it or as the item's detail.</summary>
    public void Moment(string value, string caption)
    {
        if (_feed.Items(value, caption) is { } items)
        {
            Draw(items);
        }
    }

    /// <summary>[S-12814] An item has one size: nothing to hold.</summary>
    public void Hold(bool held)
    {
    }

    private void Draw(IReadOnlyList<Item> items) => _list.Show(items, MeterFeed.Draw(items));
}
