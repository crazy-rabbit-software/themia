using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;
using Themia.Core.Geometry;

namespace Themia.Widget.DeviceBatteries;

/// <summary>
/// [S-10000] [S-16665] The peripherals' batteries as items (<see cref="ItemList"/>) over the host's one battery
/// source (<see cref="IWidgetHost.DeviceBatteries"/>, [S-4470]), folded and ordered by <see cref="DeviceBatteriesRules"/>,
/// each said by <see cref="DeviceBatteriesItems.Facts"/> and drawn as <see cref="BatteryItems"/> has it. A click opens Windows' Bluetooth &amp; devices page.
/// </summary>
internal sealed partial class DeviceBatteriesView : Grid, IWidgetView, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions, IWidgetKeys, IWidgetGrounds
{
    private const string Scope = "device-batteries";

    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20410] The head and the items beside it; a short list searches nothing.</summary>
    private readonly HeadFrame _frame = new();
    private DeviceBatteriesConfig _config = new();

    /// <summary>[S-22140] The devices shown, in words.</summary>
    private IReadOnlyList<BatteryFacts> _facts = [];

    /// <summary>[S-22124] What it says in a card too small for the title bar and an item.</summary>
    private readonly ListFaceView _small = new();
    private IDisposable? _watch;
    private bool _attached;

    /// <summary>[S-11850] A sample's or a render's snapshot held in place of the host's.</summary>
    private DeviceBatterySnapshot? _held;

    public DeviceBatteriesView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Opened = _ => OpenSettings(),
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,
            Menu = item => DeviceBatteriesItems.Menu(OpenSettings, Show(item), Refresh),
            Decorate = LinkItem,
            Redrawing = ForgetItems,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(static () => DeviceBatteriesStr.DeviceBatteries_Label.Text());
        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));

        // [S-22126] A count without its word says nothing: the phrase stands whole or not at all, and a narrow bar has the short title.
        _frame.Head.PhraseFigure = HeadPhrase.NoFigure;
        _frame.Head.ShortTitle = static said => said == DeviceBatteriesStr.DeviceBatteries_Label.Text() ? DeviceBatteriesStr.DeviceBatteries_Short.Text() : null;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Over(_list);
        Children.Add(_frame);
    }

    /// <summary>[S-21767] The line that shows the device as a desktop icon; null for a row that is no device.</summary>
    private ItemMenuEntry? Show(Item item)
        => DeskThings.Of(_host.DeviceBatteries.Last.Readings, item.Id) is { } thing ? DeskThingLines.Show(_host, thing) : null;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16666] While they stand apart, every device's box.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    /// <summary>[S-10005] The head's own and Refresh: read Windows again now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh)];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as DeviceBatteriesConfig ?? new DeviceBatteriesConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        if (_held is null)
        {
            _watch ??= _host.DeviceBatteries.Watch(ticker, Show);
        }

        _links.Join(_surface?.Links);
        Show();
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplySize(WidgetArea area) => _list.Size(_frame.Size(area));

    /// <summary>The threshold and the charging switch only redraw what is held: Windows is not asked again.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DeviceBatteriesConfig ?? new DeviceBatteriesConfig();
        _frame.Show(_config.Head);
        if (_attached)
        {
            Show();
        }
    }

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _frame.Detach();
        _attached = false;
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

    /// <summary>[S-10001] [S-17622] The last read folded and ordered as device items, the hidden ones left out, the user's order first; none: the face with why.</summary>
    private void Show()
    {
        var snapshot = _held ?? _host.DeviceBatteries.Last;
        var locale = Strings.Current;
        var rows = snapshot.Status == DeviceBatteryStatus.Ok
            ? DeviceBatteriesRules.Arrange(snapshot.Readings, _config.ShowCharging, _config)
            : [];
        _facts = [.. rows.Select(row => DeviceBatteriesItems.Facts(row, _config.EffectiveThreshold, locale))];

        // [S-20410] [S-22126] Rolled up, the head says what it says open: how many of them are low.
        var phrase = DeviceBatteriesItems.Phrase(_facts, locale);
        _frame.Head.Overview(BatteryItems.Rolled(phrase));
        _frame.Head.CountPhrase(phrase);
        _small.Show(DeviceBatteriesItems.Face(_facts, ((IItemList)_config).Arrangement, _config.HiddenParts, locale));
        _list.PartTitle = ItemMenuLines.DevicePartName;
        _list.Fields = BatteryItems.Fields(DeviceBatteriesStr.DeviceBatteries_Col_Device.Text(locale), locale);
        var shape = BatteryItems.Shape(_config.HiddenParts, ((IItemList)_config).Arrangement);
        if (rows.Count > 0)
        {
            _list.Cells = _config.Cells();
            _list.Show([.. _facts.Select(f => BatteryItems.Of(f, ((IItemList)_config).Arrangement, _config.HiddenParts, locale))], _config, DeviceItems.Parts, shape, stock: true);
        }
        else
        {
            // WR-46: why there is none, the message base in place of the items.
            _list.ShowState(DeviceBatteriesItems.State(snapshot.Status, locale, Refresh));
        }
    }

    /// <summary>[S-10005] Windows' Bluetooth &amp; devices page; a preview opens nothing.</summary>
    private void OpenSettings()
    {
        if (!_host.IsPreview)
        {
            var outcome = _host.Launcher.OpenWindowsSettings(DeviceBatteriesItems.SettingsPage);
            Log.Debug(Scope, $"open Bluetooth & devices: {outcome}");
        }
    }

    private void Refresh()
    {
        if (_held is null)
        {
            _host.DeviceBatteries.Refresh();
        }
    }

    /// <summary>[S-11850] A sample or a render: hold this snapshot as if the host had read it.</summary>
    private void Hold(DeviceBatterySnapshot snapshot)
    {
        _watch?.Dispose();
        _watch = null;
        _held = snapshot;
        Show();
    }
}
