using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Bluetooth;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16662] [S-21671] One paired Bluetooth device: how full it is and whether it is connected, drawn as <see cref="DeviceFace"/> says for the card's
/// box, under a title bar with its name from 130 high. The device is the one the config names, else the first connected. Read-only, as the list
/// ([S-1254]). No device keeps its name over why ([S-16663], WR-10). A click opens Windows' Bluetooth &amp; devices page.
/// </summary>
internal sealed partial class BluetoothDeviceView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetInset, IWidgetTopEdge, IWidgetCorners, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => BluetoothModule.Opens;

    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new(ownsTopEdge: true);
    private readonly CardFaceView _face = new();
    private readonly OpensLight _opensLight;
    private readonly WidgetLinks _links = new();
    private LinkCard<DeviceLink>? _card;
    private IWidgetSurface? _surface;
    private BluetoothDeviceConfig _config = new();
    private DeviceFacts _facts = DeviceFacts.From(BluetoothSnapshot.Of(BluetoothStatus.Loading), new BluetoothDeviceConfig(), Strings.Current);

    /// <summary>The device it shows now; null while there is none.</summary>
    private BluetoothDeviceEntry? _device;
    private WidgetArea _area;
    private double _bar;
    private bool _bare;

    /// <summary>Whether it stands on no ground at all: none of the card's, none of its own.</summary>
    private bool _edgeless;

    /// <summary>[S-21675] What a low battery lies on where the card has no ground: the whole card's, its title bar's too.</summary>
    private readonly Border _plate = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private IDisposable? _watch;
    private Ticker? _ticker;
    private bool _signal;

    /// <summary>[S-11850] A sample's devices in place of the radio's.</summary>
    private BluetoothSnapshot? _held;

    public BluetoothDeviceView(IWidgetHost host)
    {
        _host = host;
        _frame.Head.Searchable = false;
        _frame.Titled(() => _facts.Name);
        _frame.Least(static () => new HeadItem(DeviceFace.BarWidth, DeviceFace.BarBody, Own: true), host);
        _frame.BodySized = Stand;
        _frame.Add(_face);
        Children.Add(_plate);
        Children.Add(_frame);
        Draw();
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true);
    }

    private LinkCard<DeviceLink> Card => _card ??= new LinkCard<DeviceLink>(_links, LinkTopics.HoveredDevice, this);

    /// <summary>[S-20056] The face keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>The title bar and the face pad all four sides themselves.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>[S-20164] [S-1259] The title bar's own commands, then Refresh: read the radios again now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        .. _frame.Actions,
        .. _device is { Id.Length: > 0 } device ? [DeskThingLines.Action(_host, DeskThings.Of(device))] : Array.Empty<WidgetAction>(),
        new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh),
    ];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>[S-21675] The plate fills the card, so it takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _plate.CornerRadius = corners;

    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        Draw();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        Card.Publishes(this);
        _opensLight.Attach();
        _frame.Attach(_surface);
        Use(config);
    }

    public void ApplyConfig(WidgetConfig config) => Use(config);

    private void Use(WidgetConfig config)
    {
        _config = config as BluetoothDeviceConfig ?? new BluetoothDeviceConfig();
        _frame.Show(_config.Head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

        Watch();
        Show();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    /// <summary>The body's slot: what the title bar takes of the card says which form the face is in.</summary>
    private void Stand(WidgetArea slot)
    {
        _bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        Draw();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _watch?.Dispose();
        _watch = null;
        _frame.Detach();
        Card.Release();
        _links.Leave();
        _opensLight.Detach();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>[S-4474] Watch the radios (again where the signal wanted changed); a sample watches nothing.</summary>
    private void Watch()
    {
        if (_held is not null || _ticker is null || (_watch is not null && _config.Shows.Signal == _signal))
        {
            return;
        }

        _watch?.Dispose();
        _signal = _config.Shows.Signal;
        _watch = _host.Bluetooth.Watch(_ticker, _signal, Show);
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
        _facts = DeviceFacts.From(snapshot, _config, locale);
        var device = snapshot.Status == BluetoothStatus.Ok ? BluetoothItems.Pick(BluetoothRules.Arrange(snapshot.Devices, connectedOnly: false, locale), _config.Device) : null;
        ToolTipService.SetToolTip(this, _facts.Tooltip);
        _device = device;
        Card.Key = device is { Id.Length: > 0 } read ? LinkKeys.DeviceOfEndpoint(read.Id) : null;
        _frame.Retitle();
        _frame.Head.Overview(_facts.Glyph, _facts.Percent, static percent => Formatting.Percent(Strings.Current, percent / 100.0));
        Draw();
    }

    /// <summary>The face; on its plate everything stands as on a card.</summary>
    private void Draw()
    {
        var plate = _bare ? _facts.Plate : null;
        _plate.Visibility = plate is null ? Visibility.Collapsed : Visibility.Visible;
        if (plate is { } role)
        {
            _plate.Background = Family.Brush(role);
        }

        var edgeless = _bare && plate is null;
        if (edgeless != _edgeless)
        {
            _edgeless = edgeless;
            _frame.Apart = edgeless;
            _frame.Ground = edgeless ? WidgetGround.Transparent : WidgetGround.Card;
            if (_area.IsMeasured)
            {
                Stand(_frame.Size(_area));
                return;
            }
        }

        _face.Show((width, height, wide) => DeviceFace.Fit(_facts, new DeviceRoom(width, height, _bar, _edgeless), wide));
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
