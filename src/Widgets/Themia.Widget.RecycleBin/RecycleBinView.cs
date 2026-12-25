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
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4860] [S-21694] How full the Recycle Bin is, on the meters' card (<see cref="MeterFrame"/>): the count and the size in its title bar
/// beside Empty, one bar under it. A click on the card opens the bin. The figures are the host's one answer
/// (<see cref="IWidgetHost.RecycleBin"/>); a preview shows what it is handed.
/// </summary>
internal sealed partial class RecycleBinView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => RecycleBinModule.Opens;

    /// <summary>[S-20056] The body keeps the card's box and stands in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    private readonly IWidgetHost _host;
    private readonly MeterFrame _frame;
    private readonly Border _empty;

    private IWidgetSurface? _surface;
    private RecycleBinConfig _config = new();
    private WidgetArea _area;
    private IDisposable? _watch;
    private bool _attached;

    /// <summary>What a preview shows in place of the host's answer; its value null: not counted yet.</summary>
    private (RecycleBinState? Bin, bool Set) _held;

    public RecycleBinView(IWidgetHost host)
    {
        _host = host;
        _empty = ToolLine.Button(Glyphs.RecycleBin, RecycleBinStr.RecycleBin_EmptyEllipsis.Text(), () => _ = EmptyAsync());
        _frame = new MeterFrame(host, static () => [RecycleBinStr.WidgetsC_Location_RecycleBin.Text(), RecycleBinStr.RecycleBin_Short.Text()], this) { Button = _empty };
        Children.Add(_frame);
    }

    private RecycleBinState? Bin => _held.Set ? _held.Bin : _host.IsPreview ? null : _host.RecycleBin.Current;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        if (!_host.IsPreview)
        {
            _host.RecycleBin.Changed -= Render;
            _host.RecycleBin.Changed += Render;
            _watch ??= _host.RecycleBin.Watch();
        }

        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as RecycleBinConfig ?? new RecycleBinConfig();
        _frame.Use(_config.Head, MeterStyle.Bar);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Offer();
        _frame.Size(area);
    }

    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;

        // The bin's glyph, not its button's box, ends where the bar's rule does, one gap after the size.
        _empty.Margin = new Thickness(HeadForms.PhraseEnd, -FamilySpace.ButtonOverflow, -HeadLayout.Overhang(ground != WidgetGround.Card), -FamilySpace.ButtonOverflow);
    }

    /// <summary>[S-20969] The plate under a figure that warns takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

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
        _watch?.Dispose();
        _watch = null;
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

        Offer();
        _frame.Show(BinFacts.Of(Strings.Current, Bin));
    }

    /// <summary>[S-4862] The button stands while there is something to empty, off while an empty is out; a small card keeps its size instead and has Empty on its menu.</summary>
    private void Offer()
    {
        var shown = Bin is { IsEmpty: false } && (!_area.IsMeasured || HeadForms.HasSearch(_area.Width));
        _empty.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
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
}
