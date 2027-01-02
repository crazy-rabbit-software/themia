using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Windows.Foundation;
using Themia.Core.Shell;

namespace Themia.App.Shell;

/// <summary>
/// [S-906]..[S-915] This display's view bar: what it offers, where it sits, the clicks and drags
/// on it. The rules are in Core <see cref="ViewBarRules"/>; every
/// switch goes through <see cref="AppState.ShowViewOn"/> ([S-19]).
/// </summary>
internal sealed partial class DesktopWindow : IViewBarOwner
{
    /// <summary>The layer the bar is positioned on: above the widgets, under the ghosts and the edit bar.</summary>
    private readonly Canvas _barLayer = new();

    private readonly ViewBar _viewBar;

    /// <summary>[S-913] Where a bar being dragged would drop, drawn there live; null when no drag is on.</summary>
    private ViewBarAnchor? _barDragAnchor;

    /// <summary>Draw the bar for the current state and put it at its anchor.</summary>
    private void RefreshViewBar()
    {
        _views?.Refresh();
        var state = _host.State;
        var settings = ViewBarRules.For(state, _monitor.Id);
        var show = ViewBarRules.Show(EditMode, settings, state.Views);
        var metrics = Metrics;

        if (show == ViewBarShow.None || !metrics.IsUsable)
        {
            _viewBar.Visibility = Visibility.Collapsed;
            return;
        }

        var anchor = _barDragAnchor ?? settings.Anchor;
        var items = ViewBarRules.VisibleViews(state.Views, settings)
            .Select(v => ViewItem(v, state.Views.IndexOf(v) + 1))
            .ToList();

        // [S-917] The chips that fit along this display's work area at this anchor; the rest go
        // behind the overflow chip. Refit on every refresh: a resize, a DPI or work-area change, a
        // drag to another anchor, the edit bar coming and going, a view added.
        var area = WorkArea;
        var room = ViewBarRules.Room(area, anchor, EditMode ? EditBarRect(area) : null, settings.Type);

        _viewBar.Update(
            items,
            new ViewBarLook(settings.Size, settings.Labels, ViewBarRules.IsVertical(anchor, settings.Type), EditMode, show == ViewBarShow.HiddenPreview, settings.Type),
            Design,
            room);
        _viewBar.Visibility = Visibility.Visible;
        PositionViewBar(anchor);
    }

    /// <summary>A view as this display's bar and switchers offer it.</summary>
    private ViewBarItem ViewItem(ViewState view, int number)
        => new(
            view.Id,
            view.Name,
            string.IsNullOrEmpty(view.Icon) ? null : view.Icon,
            view.Id == CurrentViewId,
            view.Id == _host.State.DefaultViewForNewDisplays,
            view.Color,
            number);

    private SurfaceViews? _views;

    /// <summary>[S-24621] The views as this display's cards read and switch them.</summary>
    internal Themia.Sdk.WinUI.IDisplayViews Views => _views ??= new SurfaceViews(this);

    private sealed class SurfaceViews(DesktopWindow surface) : Themia.Sdk.WinUI.IDisplayViews
    {
        private IReadOnlyList<ViewBarItem> _items = Now(surface);

        public IReadOnlyList<ViewBarItem> Items => _items = Now(surface);

        public event Action? Changed;

        public void Show(string viewId) => surface.SwitchTo(viewId);

        public void Duplicate(string viewId) => surface.DuplicateView(viewId);

        public void OpenSettings(string viewId) => surface.OpenViewSettings(viewId);

        /// <summary>The surface drew itself again: say so when what a switcher shows is another.</summary>
        public void Refresh()
        {
            var was = _items;
            if (!Items.SequenceEqual(was))
            {
                Changed?.Invoke();
            }
        }

        private static List<ViewBarItem> Now(DesktopWindow surface) => [.. surface._host.State.Views.Select((v, i) => surface.ViewItem(v, i + 1))];
    }

    /// <summary>[S-909] Put the bar at its anchor in the work area, clear of the edit bar.</summary>
    private void PositionViewBar(ViewBarAnchor anchor)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable || _viewBar.Visibility != Visibility.Visible)
        {
            return;
        }

        _viewBar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _viewBar.DesiredSize;
        var area = WorkArea;
        var (x, y) = ViewBarRules.Place(area, size.Width, size.Height, anchor, EditMode ? EditBarRect(area) : null);

        Canvas.SetLeft(_viewBar, x);
        Canvas.SetTop(_viewBar, y);
        _viewBar.MeltInto(EdgeMelt.Of(new DipRect(x, y, size.Width, size.Height), area));
    }

    /// <summary>
    /// The edit bar's rect in the surface's DIPs. Computed from its measured size and its
    /// alignment (centred along the top of the work area, [S-852]: it never moves) rather than read
    /// back from layout, because it has just been made visible when edit mode starts and has not been
    /// laid out yet.
    /// </summary>
    private DipRect EditBarRect(DipRect area)
    {
        _editBar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var margin = _editBar.Margin;
        var width = Math.Max(0, _editBar.DesiredSize.Width - margin.Left - margin.Right);
        var height = Math.Max(0, _editBar.DesiredSize.Height - margin.Top - margin.Bottom);
        return new DipRect(area.X + ((area.Width - width) / 2), area.Y, width, height);
    }

    /// <summary>[S-912] The bar's box in the surface's DIPs; null when it is not drawn.</summary>
    private DipRect? ViewBarBox()
    {
        if (_viewBar.Visibility != Visibility.Visible)
        {
            return null;
        }

        var width = _viewBar.ActualWidth > 0 ? _viewBar.ActualWidth : _viewBar.DesiredSize.Width;
        var height = _viewBar.ActualHeight > 0 ? _viewBar.ActualHeight : _viewBar.DesiredSize.Height;
        return width > 0 && height > 0 ? new DipRect(Canvas.GetLeft(_viewBar), Canvas.GetTop(_viewBar), width, height) : null;
    }

    /// <summary>The bar's real size arrived (or changed with a rename): move it.</summary>
    private void OnViewBarSizeChanged(object sender, SizeChangedEventArgs args)
        => PositionViewBar(_barDragAnchor ?? ViewBarRules.For(_host.State, _monitor.Id).Anchor);

    // ---- IViewBarOwner -----------------------------------------------------------------------

    /// <inheritdoc />
    public void SwitchTo(string viewId)
    {
        if (viewId != CurrentViewId)
        {
            SwitchFromPress(() => _host.ShowView(_monitor.Id, viewId));
        }
    }

    /// <inheritdoc />
    public void CommitReorder(string draggedId, string targetId) => _host.ReorderView(draggedId, targetId);

    /// <summary>[S-915] Duplicate the view (and show the copy here), or open its settings ([S-3546]: View ▾ at its submenu) — the original's chip menu.</summary>
    public void ShowChipMenu(FrameworkElement chip, string viewId, RightTappedRoutedEventArgs args)
    {
        ItemMenu.Show(chip, args,
        [
            new ItemMenuEntry(Glyphs.Duplicate, Str.App_DuplicateView.Text(), () => DuplicateView(viewId), Quick: QuickCommand.Duplicate),
            new ItemMenuEntry(Glyphs.Settings, Str.App_ViewSettingsBtn.Text(), () => OpenViewSettings(viewId), Quick: QuickCommand.Settings),
        ]);
    }

    /// <summary>A copy of the view, shown here.</summary>
    private void DuplicateView(string viewId)
    {
        var monitorId = _monitor.Id;
        SwitchFromPress(() => _host.DuplicateView(viewId, monitorId));
    }

    /// <summary>
    /// [S-918] / [S-5402] The views that did not fit (or, from a select bar, every view on the bar), in
    /// a menu opening into the display and no taller than the work area there. A standard flyout on
    /// the surface: it opens without the surface taking the keyboard outside edit mode, and a click
    /// outside it closes it.
    /// </summary>
    public void ShowViewMenu(FrameworkElement button, IReadOnlyList<ViewBarItem> views, ViewBarLabels labels)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable || ViewBarBox() is not { } bar)
        {
            return;
        }

        var side = ViewBarRules.MenuSide(_barDragAnchor ?? ViewBarRules.For(_host.State, _monitor.Id).Anchor);
        var menu = ViewBar.ViewMenu(views, labels, SwitchTo, ViewBarRules.MenuHeight(WorkArea, bar, side));
        FlyoutShow.At(menu, button, new FlyoutShowOptions { ShowMode = FlyoutShowMode.Standard, Placement = ViewBar.MenuPlacement(side) });
    }

    /// <inheritdoc />
    public void BarDragMoved(Point at)
    {
        var metrics = Metrics;
        if (!metrics.IsUsable)
        {
            return;
        }

        var anchor = ViewBarRules.PickAnchor(WorkArea, at.X, at.Y);
        if (anchor != _barDragAnchor)
        {
            _barDragAnchor = anchor;
            RefreshViewBar();
        }
    }

    /// <summary>[S-913] Dropped: the anchor under the pointer becomes this display's, saved like any other setting.</summary>
    public void BarDragEnded(Point at, bool moved)
    {
        var metrics = Metrics;
        _barDragAnchor = null;

        if (moved && metrics.IsUsable)
        {
            var anchor = ViewBarRules.PickAnchor(WorkArea, at.X, at.Y);
            var monitorId = _monitor.Id;
            _host.Mutate(state => ViewBarRules.Update(state, monitorId, bar => bar.Anchor = anchor));
            return;
        }

        RefreshViewBar();
    }
}
