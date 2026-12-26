using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-17472] Every counted adapter as an item (<see cref="ItemList"/>, <see cref="AdapterRows"/>) over the network reading's own hub feeds (the
/// throughput and the local addresses), the adapters shown and their order its config's (<see cref="NetworkAdaptersRules"/>), each with its last minute
/// where its list type draws it ([S-22174]).
/// A click opens Windows' network status page. Transparent, every adapter stands as a card of its own
/// (<see cref="IWidgetGrounds"/>). No adapter: the message "No connection" (WR-46).
/// </summary>
internal sealed partial class NetworkAdaptersView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetGrounds, IWidgetOpens
{
    private const string LogScope = "network-adapters";

    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20412] The head and the items beside it; a short list searches nothing.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the card says too small for its title bar and items.</summary>
    private readonly ListFaceView _small = new();
    private readonly WatchSlot<ThroughputSample?> _throughput = new();
    private readonly WatchSlot<IReadOnlyDictionary<string, string>> _addresses = new();
    private IWidgetSurface? _surface;
    private NetworkAdaptersConfig _config = new();
    private bool _attached;

    /// <summary>A render's state in place of the hub's reads: held, the throughput and the addresses.</summary>
    private (bool Held, ThroughputSample? Sample, IReadOnlyDictionary<string, string> Addresses) _held;

    /// <summary>[S-22172] Who holds the first place.</summary>
    private readonly FirstPlace _place = new();

    /// <summary>[S-22174] The history of each adapter whose graph is drawn.</summary>
    private readonly Dictionary<string, ISeriesWatch> _courses = new(StringComparer.Ordinal);

    /// <summary>The list's width, which the items' wordings follow ([S-22170], [S-22171]).</summary>
    private double _width = ItemLayout.ColumnLeast;

    public NetworkAdaptersView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Opened = _ => Open(),
            Menu = item => Show(item) is { } line ? [line] : [],
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(static () => NetworkAdaptersStr.NetworkAdapters_Label.Text());

        // [S-22179] A narrow bar says "Network" whole rather than the title in small letters.
        _frame.Head.ShortTitle = static said => said == NetworkAdaptersStr.NetworkAdapters_Label.Text() ? Str.WidgetsC_Location_Network.Text() : null;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();

        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));
        _small.Show(new ListFace { Glyph = Glyphs.Network });
        _frame.Over(_list);
        Children.Add(_frame);
    }

    /// <summary>[S-23223] The line that shows the adapter as a desktop icon; null for a row that is none now.</summary>
    private Themia.App.Widgets.ItemMenuEntry? Show(Item item)
        => NetworkAdapterRules.Find(AdapterList.Now(), item.Id) is { } adapter ? DeskThingLines.Show(_host, Themia.Sdk.Devices.DeskThings.Of(adapter)) : null;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16653] While they stand apart, every adapter's box.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    /// <summary>The head's own: Rename, and Roll up or Unroll.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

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
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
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
        _frame.Show(_config.Head);
        Show();
    }

    public void ApplySize(WidgetArea area)
    {
        var body = _frame.Size(area);
        var width = body.IsMeasured ? body.Width : ItemLayout.ColumnLeast;
        var changed = (width >= ItemRows.Roomy, width >= ItemRows.Narrow, width >= ItemRows.Slim, width >= AdapterRows.UnitFrom)
            != (_width >= ItemRows.Roomy, _width >= ItemRows.Narrow, _width >= ItemRows.Slim, _width >= AdapterRows.UnitFrom);
        _width = width;
        _list.Size(body);
        if (changed)
        {
            Show();
        }
    }

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _attached = false;
        _throughput.Release();
        _addresses.Release();
        KeepCourses([]);
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>[S-17472] The adapters the config shows as items, once the hub has read the throughput.</summary>
    private void Show()
    {
        if (!_attached || (!_held.Held && !_throughput.HasValue))
        {
            return;
        }

        var locale = Strings.Current;
        var read = _held.Held ? _held.Sample : _throughput.Value;
        var addresses = _held.Held ? _held.Addresses : _addresses.HasValue ? _addresses.Value : new Dictionary<string, string>();
        IReadOnlyList<InterfaceRate> adapters = read is { } sample
            ? NetworkAdaptersRules.Arrange(sample, addresses, _config, ranked => _place.Hold(ranked, TimeSpan.FromMilliseconds(Environment.TickCount64)))
            : [];

        // [S-20412] [S-22178] Rolled up, the head says what the connected one downloads now.
        var rolled = AdapterRows.Rolled(locale, adapters, addresses);
        _frame.Head.Overview(rolled.Words, held: rolled.Held);
        if (adapters.Count == 0)
        {
            KeepCourses([]);
            _small.Show(new ListFace { Glyph = Glyphs.Network });

            // No titles over a message: there is no table.
            _list.Fields = [];
            _list.ShowState(new ItemListState(StatusKind.Empty, Strings.Get(locale, Str.Details_Network_NoConnection)) { Picture = Glyphs.Network });
            return;
        }

        var style = ((IItemList)_config).Arrangement;
        KeepCourses(_config.Charts ? adapters.Select(a => a.Id) : []);
        _list.Fields = AdapterRows.Fields(locale);
        _list.PartTitle = ItemMenuLines.DevicePartName;
        _list.Cells = _config.Cells();
        _list.Show([.. adapters.Select(a => AdapterRows.Of(locale, a, addresses.GetValueOrDefault(a.Id), style, _width, _config.HiddenParts) with { Course = CourseOf(a) })],
            _config, AdapterRows.Parts, AdapterRows.Shape(_config.HiddenParts, style), stock: _host.IsPreview);
        _small.Show(AdapterFace.Of(locale, adapters, style));
    }

    /// <summary>[S-22174] An adapter's newest updates, its downloads and its uploads on them in the second shade; null while its list type draws none.</summary>
    private ItemGraph? CourseOf(InterfaceRate adapter)
    {
        if (!_config.Charts || _host.System is not { } hub)
        {
            return null;
        }

        if (!_courses.TryGetValue(adapter.Id, out var watch))
        {
            // The snapshot's own watch draws: the series has its point by then.
            _courses[adapter.Id] = watch = hub.WatchSeries(new SeriesInterest(FeedKey.Create(SystemSource.Network), adapter.Id), static _ => { });
        }

        var slots = 60 / SystemCadence.PeriodSeconds(SystemSource.Network);
        var (total, up) = AdapterCourse.Of(watch.History(slots));
        return new ItemGraph(total, up, High: Sources.NetworkChartFloor, Scale: ItemGraphScale.Peak, Slots: slots, Added: watch.Added, Type: ChartLooks.Drawn(_config)) { Flush = true };
    }

    /// <summary>Let go of the history of every adapter but <paramref name="shown"/>.</summary>
    private void KeepCourses(IEnumerable<string> shown)
    {
        foreach (var gone in _courses.Keys.Except(shown).ToList())
        {
            _courses[gone].Dispose();
            _courses.Remove(gone);
        }
    }

    /// <summary>[S-11021] Windows' network status page, through the host's launcher.</summary>
    private void Open()
    {
        if (NetworkAdaptersModule.Opens is { } open)
        {
            _host.Launcher.OpenCard(open);
        }
    }

    /// <summary>Hold <paramref name="sample"/> and <paramref name="addresses"/> in place of the hub's reads, as a render's state does; nothing held: the hub's again.</summary>
    internal void Hold((ThroughputSample Sample, IReadOnlyDictionary<string, string> Addresses)? held)
    {
        _held = held is { } state ? (true, state.Sample, state.Addresses) : default;
        Show();
    }
}
