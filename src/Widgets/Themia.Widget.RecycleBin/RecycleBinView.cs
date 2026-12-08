using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.RecycleBin;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4860] [S-4862] How full the Recycle Bin is, as one item of the item base (<see cref="ItemFace"/>, as the battery's): the
/// bin's glyph, its name, how many items and how much, and Empty as the item's action at its end, which hands the emptying to
/// Windows, confirmation and all; drawn off with nothing to empty. A click elsewhere on the card opens the bin. The answer is
/// the host's one answer (<see cref="IWidgetHost.RecycleBin"/>) a shortcut pointing at the bin reads too, on its cadence: one
/// query for every widget showing the bin.
/// </summary>
internal sealed partial class RecycleBinView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware
{
    /// <inheritdoc />
    public CardOpen? Opens => RecycleBinModule.Opens;

    private readonly ItemFace _face;
    private readonly OpensLight _opensLight;

    private IWidgetSurface? _surface;
    private IDisposable? _binWatch;
    private bool _detached;

    /// <summary>The answer drawn: the shared one, which a preview replaces.</summary>
    private Func<RecycleBinState?> _state;

    /// <summary>[S-6913] What the view asks of the host: the launcher, the Recycle Bin.</summary>
    private readonly IWidgetHost _widgetHost;

    public RecycleBinView(IWidgetHost host)
    {
        _widgetHost = host;
        _state = () => host.RecycleBin.Current;
        _face = new ItemFace(host);
        _face.List.Acted = item => _ = EmptyAsync();
        Children.Add(_face);

        // The whole card is the way into the bin, as its icon on the desktop is.
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        Strings.Changed += OnLanguage;
        _widgetHost.RecycleBin.Changed += Render;
        _binWatch ??= _widgetHost.RecycleBin.Watch();
        _opensLight.Attach();
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Render();
    }

    /// <summary>The box only: the item keeps its one size.</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>[S-4863] Open the bin, and Empty: the same command as the button, from the card's menu too.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        new(Glyphs.Open, RecycleBinStr.RecycleBin_Open.Text(), OpenBin),
        new(Glyphs.RecycleBin, RecycleBinStr.RecycleBin_EmptyEllipsis.Text(), () => _ = EmptyAsync()),
    ];

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        Strings.Changed -= OnLanguage;
        _widgetHost.RecycleBin.Changed -= Render;
        _binWatch?.Dispose();
        _binWatch = null;
        _opensLight.Detach();
    }

    private void OnLanguage(Locale locale) => Render();

    /// <summary>[S-4861] [S-11201] The bin as its item; Empty off while there is nothing to empty or an empty is out.</summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var item = RecycleBinLayout.Item(Strings.Current, _state(), _widgetHost.RecycleBin.Emptying);
        ToolTipService.SetToolTip(this, item.Tooltip);
        _face.Show(item, new ItemDraw([], RecycleBinLayout.Shape));
    }

    /// <summary>[S-4863] Windows asks; the widget never empties on its own say. The shared status guards and redraws.</summary>
    private Task EmptyAsync()
        => _detached || _surface?.IsPreview == true ? Task.CompletedTask : _widgetHost.RecycleBin.EmptyAsync();

    private void OpenBin()
    {
        if (_surface?.IsPreview != true)
        {
            _widgetHost.Launcher.Open(RecycleBinState.Target);
        }
    }
}
