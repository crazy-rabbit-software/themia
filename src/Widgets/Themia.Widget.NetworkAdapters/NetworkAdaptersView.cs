using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-17472] Every counted adapter as a device item (<see cref="ItemList"/>) over the network reading's own hub feeds (the
/// throughput and the local addresses), the adapters shown and their order its config's (<see cref="NetworkAdaptersRules"/>).
/// A click opens Windows' network status page. Transparent, every adapter stands as a card of its own
/// (<see cref="IWidgetGrounds"/>). No adapter keeps the face: one item, the network glyph and "No connection" (WR-10).
/// </summary>
internal sealed partial class NetworkAdaptersView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetGrounds, IWidgetOpens
{
    private const string LogScope = "network-adapters";

    private readonly IWidgetHost _host;
    private readonly ItemList _list;
    private readonly WatchSlot<ThroughputSample?> _throughput = new();
    private readonly WatchSlot<IReadOnlyDictionary<string, string>> _addresses = new();
    private IWidgetSurface? _surface;
    private NetworkAdaptersConfig _config = new();
    private bool _attached;

    public NetworkAdaptersView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Opened = _ => Open(),
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        Children.Add(_list);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _list.Ground = ground;

    /// <summary>[S-16653] While they stand apart, every adapter's box (the list stands the inset over the view's top).</summary>
    public IReadOnlyList<DipRect>? Grounds => _list.ViewGrounds;

    /// <summary>[S-11021] A click beside the items opens the network status page too.</summary>
    public CardOpen? Opens => NetworkAdaptersModule.Opens;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        // [S-1881] The feeds are watched here, never in the constructor, so a parked view holds nothing.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _attached = true;
        _config = config as NetworkAdaptersConfig ?? new NetworkAdaptersConfig();
        if (_host.System is not { } hub)
        {
            // Only before the host has started: there is nothing to read from yet.
            Log.Warn(LogScope, "no system hub for the adapters' list");
            return;
        }

        _addresses.Hold(hub, Sources.LocalAddresses, _ => Show());
        _throughput.Hold(hub, Sources.Network, _ => Show());
        Show();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as NetworkAdaptersConfig ?? new NetworkAdaptersConfig();
        Show();
    }

    public void ApplySize(WidgetArea area) => _list.Size(area);

    public bool HandleKey(WidgetKey key) => _list.HandleKey(key);

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _attached = false;
        _throughput.Release();
        _addresses.Release();
    }

    private void OnLanguage(Locale locale) => Show();

    /// <summary>[S-17472] The adapters the config shows as device items, once the hub has read the throughput.</summary>
    private void Show()
    {
        if (!_attached || !_throughput.HasValue)
        {
            return;
        }

        var locale = Strings.Current;
        var addresses = _addresses.HasValue ? _addresses.Value : new Dictionary<string, string>();
        IReadOnlyList<Item> items = _throughput.Value is { } sample
            ? NetworkAdaptersRules.Items(locale, sample, addresses, _config)
            : [NetworkAdaptersRules.Nothing(locale, _config.StandsIcons())];
        _list.Cells = _config.Cells();
        _list.Show(items, _config, DeviceItems.AdapterParts, DeviceItems.AdapterShape(_config.HiddenParts), stock: _host.IsPreview);
    }

    /// <summary>[S-11021] Windows' network status page, through the host's launcher.</summary>
    private void Open()
    {
        if (NetworkAdaptersModule.Opens is { } open)
        {
            _host.Launcher.OpenCard(open);
        }
    }
}
