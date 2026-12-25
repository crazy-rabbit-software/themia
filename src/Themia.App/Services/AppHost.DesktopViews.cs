using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-5525]..[S-5529] The desktop icons of each view, carried out: placed on it, taken off it, the icon menu's Hide from this
/// view. The rules are Core's (<see cref="DesktopViews"/>); each change is one undo step.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The primary display's metrics (else the first live display's): where a view no display shows is laid out.</summary>
    private ScreenMetrics DeskPrimaryScreen
        => (_windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary) ?? _windows.FirstOrDefault(w => w.IsAlive))?.Metrics ?? default;

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on (<see cref="ArrangementMetricsOf"/>): the display's that shows
    /// it, else the screen it was made on, so what is written there stays on its own lines.
    /// </summary>
    private ScreenMetrics DeskScreenOf(Arrangement layout) => ArrangementMetricsOf(layout).Screen;

    /// <summary>
    /// [S-5527] [S-13703] Place the desktop items <paramref name="keys"/> on a view at its next free cells, in the desktop's
    /// order (<see cref="DesktopViews.Fill"/>, the arrivals' and Auto arrange's reading order, [S-11876]); one undo step.
    /// An item the view shows already, or one no longer listed, is left.
    /// </summary>
    public void PlaceDesktopItems(string viewId, IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (State.FindView(viewId) is not { } current || ItemKind is not { } kind)
        {
            return;
        }

        var shown = DesktopViews.Shown(current);
        var items = keys.Where(key => !shown.Contains(key)).Select(HostDesktopItems.Instance.Find).OfType<DesktopItem>().ToList();
        if (items.Count == 0)
        {
            return;
        }

        IReadOnlyList<DesktopItem> unplaced = [];
        Mutate(state =>
        {
            if (state.FindView(viewId)?.Arrangement is { } layout)
            {
                unplaced = DesktopViews.Fill(layout, items, DeskScreenOf(layout), (DeskCellDip.Width, DeskCellDip.Height), (it, rect) => NewItemWidget(kind.Id, it, rect));
            }
        }, undo: UndoAction.Add);

        if (unplaced.Count > 0)
        {
            Log.Info(Scope, $"{unplaced.Count} desktop item(s) found no free cell on the view; Unplaced icons lists them");
        }
    }

    /// <summary>
    /// [S-13713] Desktop icons let go over the open Unplaced icons page: <paramref name="keys"/> leave the view (out of its fences,
    /// their icons off it, <see cref="UnplacedItems.Unplace"/>), one undo step, so the page lists them again. Returns
    /// the keys that left.
    /// </summary>
    public IReadOnlyList<string> UnplaceDesktopItems(string viewId, IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Count == 0 || State.FindView(viewId) is not { } current || DesktopViews.Shown(current).Count == 0)
        {
            return [];
        }

        IReadOnlyList<string> left = [];
        Mutate(state =>
        {
            if (state.FindView(viewId) is { } view)
            {
                left = UnplacedItems.Unplace(view, keys);
            }
        }, undo: UndoAction.Delete);

        Log.Info(Scope, $"{left.Count} desktop icon(s) dropped on the Unplaced icons page left the view");
        return left;
    }

    /// <summary>[S-5527] The icon menu's Hide from this view: each desktop item's icon off the view it stands on, one undo step.</summary>
    private void HideDesktopIcons(IReadOnlyList<DeskIcon> icons)
    {
        // [S-5540] The view of the display the menu was opened on, for an item two displays show.
        var byView = icons
            .Where(icon => !icon.Own)
            .Select(icon => (Icon: icon, At: DeskPlace(icon.Key)))
            .Where(one => one.At is not null)
            .GroupBy(one => one.At!.Value.Surface.CurrentViewId, one => one.Icon, StringComparer.Ordinal)
            .ToList();
        if (byView.Count == 0)
        {
            return;
        }

        Mutate(state =>
        {
            foreach (var group in byView)
            {
                if (state.FindView(group.Key) is { } view)
                {
                    DesktopViews.Hide(view, group.Select(icon => icon.Value));
                }
            }
        }, undo: UndoAction.Delete);
    }
}
