using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Bluetooth;
using Themia.Core.Geometry;

namespace Themia.App.Widgets;

/// <summary>
/// The paired Bluetooth devices as items (<see cref="ItemList"/>, [S-16660]) over the host's one pass over the
/// radios (<see cref="IWidgetHost.Bluetooth"/>, [S-4474]: every Bluetooth widget shares it, a connected device's battery the
/// host's one battery inventory's), each said by <see cref="BluetoothItems.Facts"/> and drawn as <see cref="BatteryItems"/> has it.
/// <para>
/// <b>Read-only.</b> Nothing here connects, disconnects or unpairs. A surface that sits under every other window, with
/// no confirmation and no undo, is the wrong place to drop a headset mid-call.
/// </para>
/// <para>
/// Every empty list keeps the face and says which empty list it is ([S-244], WR-10): no radio, the radio off, access
/// refused, a failed pass, nothing paired, reading.
/// </para>
/// </summary>
internal sealed partial class BluetoothView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetGrounds
{
    /// <inheritdoc />
    public CardOpen? Opens => BluetoothModule.Opens;

    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20302] The head and the devices beside it; a short list searches nothing.</summary>
    private readonly HeadFrame _frame = new();
    private BluetoothConfig _config = new();

    /// <summary>[S-22130] The devices shown, in words.</summary>
    private IReadOnlyList<BatteryFacts> _facts = [];

    /// <summary>[S-22124] What it says in a card too small for the title bar and an item.</summary>
    private readonly ListFaceView _small = new();
    private IDisposable? _watch;
    private Ticker? _ticker;
    private bool _signal;
    private bool _attached;

    /// <summary>[S-11850] [S-1917] A sample's or a preview's devices in place of the radio's.</summary>
    private BluetoothSnapshot? _held;

    public BluetoothView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Menu = item => BluetoothItems.Menu(Show(item), Refresh),
            // [S-16939] WR-92: a click on a device opens Windows' Bluetooth settings (the card's), so a device lights.
            CardOpens = () => Opens is not null,
            Decorate = LinkItem,
            Redrawing = ForgetItems,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(static () => BluetoothStr.Bluetooth_List_Label.Text());
        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));

        // [S-22126] A count without its word says nothing: the phrase stands whole or not at all, and a narrow bar has the short title.
        _frame.Head.PhraseFigure = HeadPhrase.NoFigure;
        _frame.Head.ShortTitle = static said => said == BluetoothStr.Bluetooth_List_Label.Text() ? BluetoothStr.Bluetooth_List_Short.Text() : null;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Over(_list);
        Children.Add(_frame);
    }

    /// <summary>[S-21767] The line that shows the device as a desktop icon; null for a row that is no device.</summary>
    private Themia.App.Widgets.ItemMenuEntry? Show(Item item)
        => _host.Bluetooth.Last is { Status: BluetoothStatus.Ok } pass
            && DeviceRules.Arrange(pass.Devices, connectedOnly: false, string.Empty).Find(d => string.Equals(d.Id, item.Id, StringComparison.OrdinalIgnoreCase)) is { Id: not null } device
                ? DeskThingLines.Show(_host, DeskThings.Of(device))
                : null;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16661] While they stand apart, every device's box.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    /// <summary>[S-1259] The head's own and Refresh: read the radios again now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as BluetoothConfig ?? new BluetoothConfig();
        _attached = true;
        _ticker = ticker;
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        Watch(_config.Shows.Signal);
        Show();
    }

    /// <summary>[S-13a] The signal switch changes what is read off the radio; every other line redraws what is in hand.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as BluetoothConfig ?? new BluetoothConfig();
        _frame.Show(_config.Head);
        if (_attached)
        {
            Watch(_config.Shows.Signal);
            Show();
        }
    }

    public void ApplySize(WidgetArea area) => _list.Size(_frame.Size(area));

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _attached = false;
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _watch?.Dispose();
        _watch = null;
        _links.Leave();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>[S-4474] Watch the radios (again where the signal wanted changed); a sample watches nothing.</summary>
    private void Watch(bool signal)
    {
        if (_held is not null || _ticker is null || (_watch is not null && signal == _signal))
        {
            return;
        }

        _watch?.Dispose();
        _signal = signal;
        _watch = _host.Bluetooth.Watch(_ticker, signal, Show);
    }

    private void Refresh()
    {
        if (_held is null)
        {
            _host.Bluetooth.Refresh();
        }
    }

    /// <summary>[S-16660] The devices arranged by the widget's rules as device items; none: the face with which empty list it is.</summary>
    private void Show()
    {
        var snapshot = _held ?? (_watch is null ? BluetoothSnapshot.Of(BluetoothStatus.Loading) : _host.Bluetooth.Last);
        var locale = Strings.Current;
        // [S-16661] The devices not hidden, the user's order first.
        var devices = snapshot.Status == BluetoothStatus.Ok
            ? BluetoothRules.Shown(snapshot.Devices, _config, locale)
            : [];
        _facts = [.. devices.Select(d => BluetoothItems.Facts(d, _config.Shows, locale))];

        // [S-22126] Rolled up, the head says what it says open.
        var phrase = BluetoothItems.Phrase(_facts, locale);
        _frame.Head.Overview(BatteryItems.Rolled(phrase));
        _frame.Head.CountPhrase(phrase);
        _small.Show(BluetoothItems.Face(_facts, ((IItemList)_config).Arrangement, _config.HiddenParts, locale));
        _list.PartTitle = ItemMenuLines.DevicePartName;
        _list.Fields = BatteryItems.Fields(BluetoothStr.Bluetooth_Device_Which.Text(locale), locale);
        var shape = BatteryItems.Shape(_config.HiddenParts, ((IItemList)_config).Arrangement);
        if (devices.Count > 0)
        {
            _list.Cells = _config.Cells();
            _list.Show([.. _facts.Select(f => BatteryItems.Of(f, ((IItemList)_config).Arrangement, _config.HiddenParts, locale))], _config, DeviceItems.Parts, shape, stock: true);
        }
        else
        {
            // WR-46: which empty list it is, the message base in place of the items.
            _list.ShowState(BluetoothItems.State(snapshot.Status, locale, Refresh));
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
