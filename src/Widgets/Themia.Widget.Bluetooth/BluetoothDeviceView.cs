using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Bluetooth;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16662] [S-21671] One paired Bluetooth device on the meters' card (<see cref="MeterFrame"/>): its icon, its name and its battery in the title bar, the
/// battery as the whole body. The device is the one the config names, else the first connected. Read-only, as the list ([S-1254]). No device keeps
/// its name over why ([S-16663], WR-10). A click opens Windows' Bluetooth &amp; devices page.
/// </summary>
internal sealed partial class BluetoothDeviceView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => BluetoothModule.Opens;

    private readonly IWidgetHost _host;
    private readonly MeterFrame _frame;
    private readonly WidgetLinks _links = new();
    private LinkCard? _card;
    private IWidgetSurface? _surface;
    private BluetoothDeviceConfig _config = new();
    private DeviceCard _shown = DeviceCard.From(BluetoothSnapshot.Of(BluetoothStatus.Loading), new BluetoothDeviceConfig(), Strings.Current);
    private string? _glyph;

    /// <summary>The device it shows now; null while there is none.</summary>
    private BluetoothDeviceEntry? _device;
    private IDisposable? _watch;
    private Ticker? _ticker;

    /// <summary>[S-11850] A sample's devices in place of the radio's.</summary>
    private BluetoothSnapshot? _held;

    public BluetoothDeviceView(IWidgetHost host)
    {
        _host = host;
        _frame = new MeterFrame(host, () => _shown.Titles, this);
        Children.Add(_frame);
    }

    private LinkCard Card => _card ??= new LinkCard(_links, this, fills: true, LinkTopics.HoveredDevice);

    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20164] [S-1259] The title bar's own commands, then Refresh: read the radios again now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        .. _frame.Actions,
        .. _device is { Id.Length: > 0 } device ? [DeskThingLines.Action(_host, DeskThings.Of(device))] : Array.Empty<WidgetAction>(),
        new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh),
    ];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>[S-20969] The plate under a low battery takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        Card.Publishes(this);
        _frame.Attach(_surface);
        ApplyConfig(config);
        _frame.Relabel();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as BluetoothDeviceConfig ?? new BluetoothDeviceConfig();
        _frame.Use(_config.Head, _config.Style);
        Watch();
        Show();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _watch?.Dispose();
        _watch = null;
        _frame.Detach();
        Card.Release();
        _links.Leave();
    }

    private void OnLanguage(Locale locale)
    {
        Show();
        _frame.Relabel();
    }

    /// <summary>[S-4474] Watch the radios; a sample watches nothing. The signal is never asked for: it needs a scan, and the card does not say it.</summary>
    private void Watch()
    {
        if (_held is null && _ticker is { } ticker)
        {
            _watch ??= _host.Bluetooth.Watch(ticker, false, Show);
        }
    }

    private void Refresh()
    {
        if (_held is null)
        {
            _host.Bluetooth.Refresh();
        }
    }

    /// <summary>[S-16662] The device the config names (else the first connected), or its name and why there is nothing to read of it.</summary>
    private void Show()
    {
        var snapshot = _held ?? (_watch is null ? BluetoothSnapshot.Of(BluetoothStatus.Loading) : _host.Bluetooth.Last);
        var locale = Strings.Current;
        var titles = _shown.Titles;
        _shown = DeviceCard.From(snapshot, _config, locale);
        _device = snapshot.Status == BluetoothStatus.Ok ? BluetoothItems.Pick(BluetoothRules.Arrange(snapshot.Devices, connectedOnly: false, locale), _config.Device) : null;
        Card.Is(LinkTie.It(LinkTopics.HoveredDevice, _device is { Id.Length: > 0 } read ? LinkKeys.DeviceOfEndpoint(read.Id) : null));
        if (_glyph != _shown.Glyph)
        {
            _glyph = _shown.Glyph;
            _frame.Lead = Family.Glyph(_glyph, FamilyShape.Icon, ColourRole.TextSecondary);
        }

        _frame.Show(_shown.Facts);
        if (!titles.SequenceEqual(_shown.Titles))
        {
            _frame.Relabel();
        }
    }

    /// <summary>Hold <paramref name="snapshot"/> in place of the radio's.</summary>
    internal void HoldSample(BluetoothSnapshot snapshot)
    {
        _watch?.Dispose();
        _watch = null;
        _held = snapshot;
        Show();
    }
}
