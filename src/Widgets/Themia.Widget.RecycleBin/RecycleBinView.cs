using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4860] [S-21694] How much the Recycle Bin holds and what makes it so large: the size, the count and, in a card with room, the
/// title bar with Empty, what the size comes from and the items themselves. A click on the card opens the bin. How full it is comes
/// from the host's one answer (<see cref="IWidgetHost.RecycleBin"/>), the items from its one list, which is held only while the card is large enough to
/// say something of them ([S-21690]). A preview reads neither: it shows what it is handed.
/// </summary>
internal sealed partial class RecycleBinView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetGroundAware, IWidgetTopEdge, IWidgetInset
{
    /// <inheritdoc />
    public CardOpen? Opens => RecycleBinModule.Opens;

    /// <summary>[S-20056] The rule keeps the insets, in whole DIPs, and none on no card.</summary>
    public ContentInset Inset => ContentInset.None;

    public bool OwnsTopEdge => true;

    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new(ownsTopEdge: true);
    private readonly BinPanel _panel = new();
    private readonly Border _empty;
    private readonly OpensLight _opensLight;

    private IWidgetSurface? _surface;
    private RecycleBinConfig _config = new();
    private WidgetArea _area;
    private WidgetGround _ground;
    private IDisposable? _binWatch;
    private IDisposable? _itemsWatch;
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
        _frame.Add(_panel);
        Children.Add(_frame);

        // The whole card is the way into the bin, as its icon on the desktop is.
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true);
    }

    private RecycleBinState? Bin => _held is { } held ? held.Bin : _host.IsPreview ? null : _host.RecycleBin.Current;

    private IReadOnlyList<RecycleBinItem>? Items => _held is { } held ? held.Items : _host.IsPreview ? null : _host.RecycleBin.Items;

    private DateTimeOffset Now => _held?.Now ?? DateTimeOffset.Now;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _attached = true;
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
        _panel.In(area.IsMeasured ? area.Height : 0, _ground != WidgetGround.Card);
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
        _panel.In(_area.IsMeasured ? _area.Height : 0, bare);
    }

    /// <summary>[S-21690] Hold the bin's list while the card says something of its items, let go of it on a smaller one and a rolled-up one.</summary>
    private void Follow()
    {
        var says = _attached && !_host.IsPreview && _area.IsMeasured && !_frame.TakesNoKeys && BinCard.SaysItems(_area.Width, _area.Height);
        if (says)
        {
            _itemsWatch ??= _host.RecycleBin.WatchItems();
        }
        else
        {
            _itemsWatch?.Dispose();
            _itemsWatch = null;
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
        _panel.Show(BinFacts.Words(Strings.Current, bin, Items, Now));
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

    /// <summary>[S-21691] Put one item back; what went wrong is said, without its name (a notice is logged).</summary>
    private async Task PutBackAsync(RecycleBinItem item)
    {
        if (_host.IsPreview)
        {
            return;
        }

        var outcome = await _host.RecycleBin.RestoreAsync(item.Id).ConfigureAwait(true);
        if (outcome != RecycleBinRestore.Done)
        {
            Notices.Warning(
                RecycleBinStr.RecycleBin_NotPutBack.Text(),
                (outcome == RecycleBinRestore.Gone ? RecycleBinStr.RecycleBin_NotPutBack_Gone : RecycleBinStr.RecycleBin_NotPutBack_Refused).Text());
        }
    }
}
