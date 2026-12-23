using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4860] [S-21694] How much the Recycle Bin holds and what makes it so large: the size, the count and, in a card with room, the
/// title bar with Empty, what the size comes from and the items themselves. A click on the card opens the bin. How full it is comes
/// from the host's one answer (<see cref="IWidgetHost.RecycleBin"/>), the items from its one list, which is held only while the card is large enough to
/// say something of them ([S-21690]). A preview reads neither: it shows what it is handed.
/// </summary>
internal sealed partial class RecycleBinView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetGrounds, IWidgetKeys, IWidgetTopEdge, IWidgetInset
{
    /// <inheritdoc />
    public CardOpen? Opens => RecycleBinModule.Opens;

    /// <summary>[S-20056] The rule keeps the insets, in whole DIPs, and none on no card.</summary>
    public ContentInset Inset => ContentInset.None;

    public bool OwnsTopEdge => true;

    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new(ownsTopEdge: true);
    private readonly BinPanel _panel;
    private readonly ItemList _largest;
    private readonly ItemList _last;
    private readonly Border _empty;
    private readonly OpensLight _opensLight;

    private IWidgetSurface? _surface;
    private RecycleBinConfig _config = new();
    private WidgetArea _area;
    private WidgetGround _ground;
    private IDisposable? _binWatch;
    private IDisposable? _itemsWatch;
    private IDisposable? _ages;
    private Ticker? _ticker;
    private bool _attached;

    /// <summary>What a preview shows in place of the host's: the bin, its items and the moment it is.</summary>
    private (RecycleBinState? Bin, IReadOnlyList<RecycleBinItem>? Items, DateTimeOffset Now)? _held;

    public RecycleBinView(IWidgetHost host)
    {
        _host = host;
        _empty = ToolLine.Button(Glyphs.RecycleBin, RecycleBinStr.RecycleBin_EmptyEllipsis.Text(), () => _ = EmptyAsync());
        _frame.Head.Searchable = false;
        _frame.Head.Trail = _empty;
        _frame.Titled(static () => RecycleBinStr.WidgetsC_Location_RecycleBin.Text());
        _frame.Least(static () => new HeadItem(BinCard.Barred.Width, BinCard.Barred.Height - HeadLayout.NaturalBand, Own: true));
        (_largest, _last) = (List(), List());
        _panel = new BinPanel(_largest, _last);
        _panel.ListsMoved += () => GroundsChanged?.Invoke();
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Add(_panel);
        Children.Add(_frame);

        // The whole card is the way into the bin, as its icon on the desktop is; over a row the row lights alone.
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true, Light);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] On no card every row stands on a card of its own.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_panel.Grounds);

    private RecycleBinState? Bin => _held is { } held ? held.Bin : _host.IsPreview ? null : _host.RecycleBin.Current;

    private IReadOnlyList<RecycleBinItem>? Items => _held is { } held ? held.Items : _host.IsPreview ? null : _host.RecycleBin.Items;

    private DateTimeOffset Now => _held?.Now ?? DateTimeOffset.Now;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _attached = true;
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _opensLight.Attach();
        if (!_host.IsPreview)
        {
            _host.RecycleBin.Changed -= Render;
            _host.RecycleBin.Changed += Render;
            _host.RecycleBin.ItemsChanged -= Render;
            _host.RecycleBin.ItemsChanged += Render;
            _binWatch ??= _host.RecycleBin.Watch();
        }

        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as RecycleBinConfig ?? new RecycleBinConfig();
        _frame.Show(_config.Head);
        Follow();
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _frame.Size(area);
        _panel.In(area, _ground != WidgetGround.Card);
        Follow();
    }

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        var bare = ground != WidgetGround.Card;
        _frame.Ground = ground;

        // On no card the title and the button move out to the card's edges, as the texts under them do.
        _frame.Apart = bare;
        _empty.Margin = new Thickness(0, -FamilySpace.ButtonOverflow, -HeadLayout.Overhang(bare), -FamilySpace.ButtonOverflow);
        _largest.Ground = ground;
        _last.Ground = ground;
        _panel.In(_area, bare);
    }

    /// <summary>[S-21690] Hold the bin's list while the card says something of its items, let go of it on a smaller one and a rolled-up one.</summary>
    private void Follow()
    {
        var says = _attached && !_host.IsPreview && _area.IsMeasured && !_frame.TakesNoKeys && BinCard.SaysItems(_area.Width, _area.Height);
        if (says)
        {
            _itemsWatch ??= _host.RecycleBin.WatchItems();
            _ages ??= _ticker?.Subscribe(TimeSpan.FromMinutes(1), Render);
        }
        else
        {
            _itemsWatch?.Dispose();
            _itemsWatch = null;
            _ages?.Dispose();
            _ages = null;
        }
    }

    /// <summary>[S-4863] Open the bin, and Empty while there is something to empty and no empty is out; the title bar's own.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        new(Glyphs.Open, RecycleBinStr.RecycleBin_Open.Text(), OpenBin),
        .. CanEmpty ? (WidgetAction[])[new(Glyphs.RecycleBin, RecycleBinStr.RecycleBin_EmptyEllipsis.Text(), () => _ = EmptyAsync())] : [],
        .. _frame.Actions,
    ];

    private bool CanEmpty => RecycleBinState.CanEmpty(Bin, !_host.IsPreview && _host.RecycleBin.Emptying);

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;
        _host.RecycleBin.Changed -= Render;
        _host.RecycleBin.ItemsChanged -= Render;
        Follow();
        _binWatch?.Dispose();
        _binWatch = null;
        _opensLight.Detach();
        _frame.Detach();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        ToolLine.Retip(_empty, RecycleBinStr.RecycleBin_EmptyEllipsis.Text());
        Render();
    }

    private void Render()
    {
        if (!_attached)
        {
            return;
        }

        var bin = Bin;
        _panel.Show(BinFacts.Words(Strings.Current, bin, Items, Now), Items ?? [], Now);
        ToolTipService.SetToolTip(this, RecycleBinState.Tooltip(RecycleBinStr.WidgetsC_Location_RecycleBin.Text(), bin));

        // [S-20165] Rolled up, the bar says how many.
        _frame.Head.Overview(Glyphs.RecycleBin, bin is { } known ? (int)Math.Min(known.Items, int.MaxValue) : null, count => RecycleBinStr.RecycleBin_Items.Plural(Strings.Current, count));
        _empty.Visibility = bin is { IsEmpty: false } ? Visibility.Visible : Visibility.Collapsed;
        ToolLine.SetEnabled(_empty, CanEmpty, ColourRole.TextSecondary);
    }

    /// <summary>[S-4863] Windows asks, once; the widget never empties on its own say. The host guards and redraws.</summary>
    private Task EmptyAsync() => !_attached || _host.IsPreview ? Task.CompletedTask : _host.RecycleBin.EmptyAsync();

    private void OpenBin()
    {
        if (!_host.IsPreview)
        {
            _host.Launcher.Open(RecycleBinState.Target);
        }
    }

    // ---- the rows ([S-21695]) ---------------------------------------------------------------------------

    private ItemList List()
    {
        var list = new ItemList(_host)
        {
            Arrangement = ItemStyle.DenseList,
            Margin = default,
            Opened = _ => OpenBin(),
            CanOpen = () => _surface?.EditMode != true && !_host.IsPreview,
            Menu = item => [new ItemMenuEntry(Glyphs.Undo, RecycleBinStr.RecycleBin_PutBack.Text(), () => _ = PutBackAsync(item.Id))],
            Lead = Icon,
        };
        list.GroundsChanged += () => GroundsChanged?.Invoke();
        list.CursorMoved = item => _walked = item is null ? _walked : list;
        list.PointerMoved += (_, args) => OnRows(args.GetCurrentPoint(list).Position.Y < (list.Lay.Foot ?? 0));
        list.PointerExited += (_, _) => OnRows(false);
        return list;
    }

    /// <summary>A file's or a folder's own icon, its kind's glyph until it is there.</summary>
    private IconSlot? Icon(ItemLead lead, double side)
    {
        if (lead.Key is not { } path || (Items ?? []).FirstOrDefault(i => i.Id == path) is not { } item)
        {
            return null;
        }

        var slot = new IconSlot(side, Family.Glyph(lead.Glyph, side, lead.Role));
        var pixels = (int)Math.Ceiling(side * (XamlRoot?.RasterizationScale ?? 1));
        var entry = new FolderEntry(item.Name, item.Id, item.IsFolder, item.Size, item.DeletedAt, false);
        if (_host.FileIcons.TryIcon(entry, pixels, out var cached) && cached is not null)
        {
            slot.Show(cached);
        }
        else
        {
            _ = slot.LoadAsync(() => _host.FileIcons.IconAsync(entry, pixels));
        }

        return slot;
    }

    /// <summary>What the card shows under the pointer, and whether that is on a row, which lights itself.</summary>
    private ItemState _light = ItemState.Rest;
    private bool _onRows;

    private void Light(ItemState state)
    {
        _light = state;
        LinkLook.Opens(this, _onRows ? ItemState.Rest : state);
    }

    private void OnRows(bool on)
    {
        if (_onRows != on)
        {
            _onRows = on;
            Light(_light);
        }
    }

    /// <summary>The list the keys last walked.</summary>
    private ItemList? _walked;

    public bool WantsKeys => !_frame.TakesNoKeys && _panel.Lists.Any(l => l.WantsKeys);

    /// <summary>[S-21695] The keys walk the rows; Left and Right go from one list to the other.</summary>
    public bool HandleKey(WidgetKey key)
    {
        var lists = _panel.Lists;
        if (key == WidgetKey.Escape)
        {
            _walked = null;
            _largest.Release();
            _last.Release();
            return false;
        }

        if (_frame.TakesNoKeys || lists.Count == 0)
        {
            return false;
        }

        var at = _walked is { } walked && lists.Contains(walked) ? walked : lists[0];
        if (lists.Count == 2 && key is WidgetKey.Left or WidgetKey.Right)
        {
            var to = lists[key == WidgetKey.Left ? 0 : 1];
            if (to != at || _walked is null)
            {
                at.Release();
                to.Point(0);
            }

            return true;
        }

        return at.HandleKey(key);
    }

    /// <summary>[S-21691] Put one item back; what went wrong is said, without its name (a notice is logged).</summary>
    private async Task PutBackAsync(string id)
    {
        if (_host.IsPreview)
        {
            return;
        }

        var outcome = await _host.RecycleBin.RestoreAsync(id).ConfigureAwait(true);
        if (outcome != RecycleBinRestore.Done)
        {
            Notices.Warning(
                RecycleBinStr.RecycleBin_NotPutBack.Text(),
                (outcome == RecycleBinRestore.Gone ? RecycleBinStr.RecycleBin_NotPutBack_Gone : RecycleBinStr.RecycleBin_NotPutBack_Refused).Text());
        }
    }
}
