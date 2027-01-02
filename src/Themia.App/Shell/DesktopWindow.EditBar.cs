using Microsoft.UI.Xaml;
using Themia.Core.Geometry;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>[S-2320] The edit bar along the top centre of the surface in edit mode.</summary>
internal sealed partial class DesktopWindow
{
    private EditBar BuildEditBar() => new(BarCommands()) { Visibility = Visibility.Collapsed };

    /// <summary>What this display's edit bar does: everything goes through the host, for this display.</summary>
    private EditBarCommands BarCommands() => new(
        Add: ToggleWidgetGallery,
        AddIcon: ToggleIconGallery,
        Page: TogglePage,
        Selection: PressSelectionEntry,
        IntoFlyout: FocusFlyout,
        Done: () => _host.SetEditMode(false));

    /// <summary>[S-2343] The selection's entry pressed: its page opened or closed; [S-24997] while painting it ends that.</summary>
    private void PressSelectionEntry()
    {
        if (_host.Painting)
        {
            _host.StopPainting();
        }
        else
        {
            ToggleSelectionPage(focus: true);
        }
    }

    /// <summary>
    /// [S-2320] What this display's bar shows now: the selection's entry, the problems (Themia keeps no
    /// standing list of them yet: the room is kept, empty), the open entry, the room the work area gives.
    /// </summary>
    private EditBarState BarState()
    {
        // [S-2341] The selection's entry: the kind's name and glyph, or the count.
        BarSelection? selection = null;
        if (_host.Painting)
        {
            // [S-24995] On every display: a widget on any of them can be clicked.
            selection = BarSelection.Painting;
        }
        else if (_selectionModel is { } model && SelectionPage.Words(model, id => ModuleCatalog.Of(id).Name) is { } words)
        {
            selection = new BarSelection(words, SelectionPage.Glyph(model));
        }

        var metrics = Metrics;
        var widest = metrics.IsUsable ? WorkArea.Width - (2 * Sdk.Kit.ShellMetrics.Bar.Side) : double.PositiveInfinity;
        return new EditBarState(selection, 0, _open.PageId, _open.IsSelection, widest)
        {
            AddOpen = _open.IsGallery,
            IconsOpen = _open.IsIcons,
            Painting = _host.Painting,
        };
    }

    /// <summary>
    /// [S-2320] The bar follows a change made elsewhere (an undo, an import, another display), the
    /// selection's entry the selection as it is now, and the open flyout the state.
    /// </summary>
    private void SyncEditBar() => Step(() =>
    {
        SyncProperties();
        ShowEditBar();
        SyncBarMenu();

        // [S-13706] The icon gallery follows the state too.
        _widgetGallery?.SyncIcons();
    });

    /// <summary>[S-2320] The bar's entries as they are now; nothing while it is not built.</summary>
    private void ShowEditBar()
    {
        // [S-2320] Within a step the bar shows once, as the step ends.
        if (_barHeld > 0)
        {
            _barAsked = true;
            return;
        }

        _host.SyncJudgesLook();

        // [S-23584] The bar edit mode left behind fades as it stood.
        if (!_closed && !_leaving && _editBar.Built)
        {
            _editBar.Show(BarState());
        }
    }
}
