using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Drives;
using Themia.Core.Geometry;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16650] [S-16657] Every drive of its kind (<see cref="DriveListKind"/>) as an item (<see cref="ItemList"/>) over
/// the host's one walk (<see cref="IDrives"/>, walked again on <c>WM_DEVICECHANGE</c>: a stick plugged in or out comes and
/// goes at once), the drives shown and their order its config's (<see cref="DrivesRules.Arrange"/>). A click opens a drive in File Explorer; its menu has Open, Eject (a
/// removable drive) and Refresh; Delete ejects the one under the keyboard cursor. Transparent, every drive stands
/// as a card of its own (<see cref="IWidgetGrounds"/>). Nothing to show keeps the face: why as the first item, placeholders under it (WR-10, [S-16959]).
/// </summary>
internal sealed partial class DrivesView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetGrounds
{
    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20411] The head and the items beside it; a short list searches nothing.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the card says too small for its title bar and items.</summary>
    private readonly ListFaceView _small = new();

    /// <summary>[S-22161] What every drive reads and writes now, from the hub's one read.</summary>
    private readonly WatchSlot<DiskSnapshot> _rates = new();
    private IDisposable? _watch;
    private bool _attached;
    private IWidgetSurface? _surface;
    private DrivesConfig _config = new();

    /// <summary>The list's width, and whether its items have room for more beside their space ([S-22187]).</summary>
    private double _width = ItemLayout.ColumnLeast;
    private bool _roomy;

    /// <summary>[S-17423] What the config lists: its kinds of drive, why none, its glyph.</summary>
    private DriveListKind Kind => DriveListKinds.Of(_config.Shows);

    /// <summary>[S-11850] A sample's or a render's drives in place of the walk, or null.</summary>
    private IReadOnlyList<DriveEntry>? _held;

    public DrivesView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Opened = Open,
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,
            Menu = item => DriveItemMenu.Of(DriveOf(item), () => Open(item), () => Eject(item), () => Show(item), _host.Drives.Refresh),
            Deleted = item => _ = Eject(item),
            Decorate = LinkItem,
            Redrawing = ForgetItems,
            CursorMoved = PointCursor,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(() => Kind.Label.Text());
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();

        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));
        _small.Show(new ListFace { Glyph = Kind.Glyph });
        _frame.Over(_list);
        Children.Add(_frame);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16653] While they stand apart, every drive's box.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    /// <summary>[S-16657] The head's own and Refresh: walk the drives again now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), _host.Drives.Refresh)];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _config = config as DrivesConfig ?? new DrivesConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _watch?.Dispose();
        _watch = _host.Drives.Watch(ticker, Show);
        _attached = true;
        ReadRates();
        _links.Join(_surface?.Links);
        Show();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DrivesConfig ?? new DrivesConfig();
        _frame.Show(_config.Head);
        ReadRates();
        Show();
    }

    public void ApplySize(WidgetArea area)
    {
        var body = _frame.Size(area);
        _width = body.IsMeasured ? body.Width : ItemLayout.ColumnLeast;
        _list.Size(body);
        if (Listed() is { Count: > 0 } drives && Roomy(drives) != _roomy)
        {
            Show();
        }
    }

    /// <summary>Watch the rates where the config wants them and the host has a hub (none before it has started).</summary>
    private void ReadRates()
    {
        if (_attached && _config.Shows != Themia.Core.Model.DrivesShows.NetworkDrives && _host.System is { } hub)
        {
            _rates.Hold(hub, Sources.DiskActivity, _ => Show());
        }
        else
        {
            _rates.Release();
        }
    }

    private DiskRates? RatesOf(DriveEntry drive)
        => _rates.HasValue && _rates.Value.Activity?.Rates is { } rates ? DiskRules.RatesFor(drive.Root, rates) : null;

    /// <summary>[S-22187] Whether the items of a list of <paramref name="drives"/> have room for more beside their space.</summary>
    private bool Roomy(IReadOnlyList<DriveEntry> drives)
    {
        var style = ((IItemList)_config).Arrangement;
        return DriveRows.Roomy(Strings.Current, drives, style, DriveRows.ItemWidth(_width, DriveRows.Shape(_config.HiddenParts, style)), ItemRuler.Measure, _config.HiddenParts);
    }

    /// <summary>The drives the config shows, in its order; none before the first walk.</summary>
    private IReadOnlyList<DriveEntry> Listed() => _held is null && !_host.Drives.HasValue ? [] : DrivesRules.Arrange(_held ?? _host.Drives.Drives, Kind, _config);

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _watch?.Dispose();
        _watch = null;
        _attached = false;
        _rates.Release();
        _links.Leave();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>[S-16650] The drives the config shows, in its order, as device items; none: the face with why.</summary>
    private void Show()
    {
        if (_held is null && !_host.Drives.HasValue)
        {
            return;
        }

        var locale = Strings.Current;
        var drives = Listed();

        // [S-20411] [S-22188] Rolled up, the head says what is wrong, else how the first drive stands.
        var rolled = DriveRows.Rolled(locale, drives);
        _frame.Head.Overview(rolled.Words, held: rolled.Held);
        _frame.Head.Phrase = DriveRows.Phrase(locale, drives);
        _frame.Head.PhraseFigure = DriveRows.PhraseBrief(locale, drives);
        _list.PartTitle = ItemMenuLines.DevicePartName;

        // No titles over a message: there is no table.
        _list.Fields = drives.Count > 0 ? DriveRows.Fields(locale, _config.Shows != DrivesShows.NetworkDrives) : [];
        var shape = DriveRows.Shape(_config.HiddenParts, ((IItemList)_config).Arrangement);
        var stock = _held is not null || _host.IsPreview;
        if (drives.Count > 0)
        {
            _list.Cells = _config.Cells();
            var style = ((IItemList)_config).Arrangement;
            _small.Show(DriveFace.Of(locale, drives, style, Kind.Glyph));
            _roomy = Roomy(drives);
            _list.Show([.. drives.Select(d => DriveRows.Of(locale, d, style, RatesOf(d), _config.HiddenParts, _roomy))], _config, DriveRows.Parts, shape, stock);
        }
        else
        {
            _small.Show(new ListFace { Glyph = Kind.Glyph });

            // [S-16657] WR-46: nothing to show ("Nothing plugged in", "No network drive", "No drive to show"): the message base.
            _list.ShowState(Kind.Nothing(locale));
        }
    }

    private DriveEntry? DriveOf(Item item) => item.Lead?.Drive;

    /// <summary>[S-21767] The drive as a desktop icon.</summary>
    private void Show(Item item)
    {
        if (DriveOf(item) is { } drive)
        {
            _host.DesktopItems.ShowThing(DeskThings.Of(Strings.Current, drive));
        }
    }

    /// <summary>[S-2032] A click opens the drive in File Explorer.</summary>
    private void Open(Item item)
    {
        if (DriveOf(item) is { State: not DriveState.Missing } drive)
        {
            _host.Launcher.Open(drive.Root);
        }
    }

    /// <summary>[S-4661] The shell's own eject on a removable drive; a render never ejects.</summary>
    private bool Eject(Item item)
    {
        if (_host.IsPreview || DriveOf(item) is not { } drive || !DriveRules.IsRemovable(drive))
        {
            return false;
        }

        _host.Launcher.Eject(drive.Root);
        return true;
    }

    /// <summary>[S-11850] Hold <paramref name="drives"/> in place of the walk.</summary>
    internal void Hold(IReadOnlyList<DriveEntry> drives)
    {
        _held = drives;
        Show();
    }
}
