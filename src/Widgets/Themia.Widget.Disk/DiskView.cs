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
/// [S-17862] The disk meters (Disk, Disk read, Disk write): its own view (owner, 2026-12-09: "the metric view should be removed as it does not fit into our concept.
/// (the features of it should be moved into the individual widgets)"): its reading (<see cref="DiskPart"/>, watched through
/// the <see cref="MeterFeed"/>) as the item base's item (<see cref="ItemList"/>). It lays nothing out of its own.
/// </summary>
internal sealed partial class DiskView : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IMeterFace, IWidgetInset
{
    /// <summary>[S-20056] The item keeps its sides' inset.</summary>
    public ContentInset Inset => ContentInset.Rows;

    private readonly MeterFeed _feed;
    private readonly ItemList _list;

    public DiskView(IWidgetHost host, DiskPart source)
    {
        _feed = new MeterFeed(host, this, source, this);

        // [S-15745] The card lights as one (its click opens something): the list's own light is off.
        _list = new ItemList(host) { LightsItems = false, Alone = true };
        Children.Add(_list);
    }

    /// <inheritdoc />
    public CardOpen? Opens => _feed.Opens;

    /// <summary>[S-1167] The reading's commands on the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _feed.ContextActions;

    public void Bind(IWidgetSurface surface) => _feed.Bind(surface);

    public void Attach(Ticker ticker, WidgetConfig config) => _feed.Attach(config);

    public void ApplyConfig(WidgetConfig config) => _feed.ApplyConfig(config);

    /// <summary>[S-663] The box.</summary>
    public void ApplySize(WidgetArea area)
    {
        if (area.IsMeasured)
        {
            _list.Size(area);
        }
    }

    public void Detach() => _feed.Detach();

    /// <summary>[S-6330] A reading as the kind's items.</summary>
    public void Show(MeterReading reading, ColourRole role) => Draw(_feed.Source.Items(reading, role));

    /// <summary>[S-11912] [S-11914] The reading at a moment pointed at: its value then, its time as the item's detail.</summary>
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
