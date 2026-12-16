using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-5525]..[S-5529] Which desktop icons each view shows, carried out: the Views card's choice and list, and the icon
/// menu's Hide from this view. The rules are Core's (<see cref="DesktopViews"/>); each change is one undo step.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The primary display's metrics (else the first live display's): where a view no display shows is laid out.</summary>
    private ScreenMetrics DeskPrimaryScreen
        => (_windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary) ?? _windows.FirstOrDefault(w => w.IsAlive))?.Metrics ?? default;

    /// <summary>[S-19620] The primary display's own metrics, its own grid: what a layout shown nowhere is stretched over.</summary>
    private ScreenMetrics DeskPrimaryOwnScreen
        => (_windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary) ?? _windows.FirstOrDefault(w => w.IsAlive))?.OwnMetrics ?? default;

    /// <summary>
    /// The metrics of the display showing <paramref name="layout"/>; [S-19620] shown nowhere, the primary display's with the
    /// layout's own grid's screen stretched over it (<see cref="GridGeometry.ViewScreen"/>, a design's too), so what is
    /// written there stays on the layout's own lines.
    /// </summary>
    private ScreenMetrics DeskScreenOf(ViewLayout layout)
        => MetricsOf(layout) is { IsUsable: true } shown ? shown : GridGeometry.ViewScreen(DeskPrimaryOwnScreen, layout.Extent);

    /// <summary>
    /// [S-5528] Set which desktop icons a view shows, one undo step: to None its item widgets go; to All every listed item
    /// it lacks is laid in at the first free spots ([S-5521]); to Chosen what it shows now is its chosen set.
    /// </summary>
    public void SetViewDesktopIcons(string viewId, ViewDesktopIcons value)
    {
        if (State.FindView(viewId) is not { } current || current.DesktopIcons == value)
        {
            return;
        }

        IReadOnlyList<DesktopItem> unplaced = [];
        Mutate(state =>
        {
            if (state.FindView(viewId) is not { } view || !DesktopViews.Set(view, value))
            {
                return;
            }

            if (value == ViewDesktopIcons.All && ItemKind is { } kind && HostDesktopItems.Instance.HasListing)
            {
                foreach (var layout in view.Layouts)
                {
                    unplaced = DesktopViews.Fill(layout, HostDesktopItems.Instance.Items, DeskScreenOf(layout), (DeskCellDip.Width, DeskCellDip.Height),
                        (item, rect) => NewItemWidget(kind.Id, item, rect));
                }
            }
        });

        Log.Info(Scope, $"a view shows {value} desktop icons now");
        if (unplaced.Count > 0)
        {
            Log.Info(Scope, $"{unplaced.Count} desktop item(s) found no free cell on the view; Add widget lists them");
        }
    }

    /// <summary>[S-5527] Show one desktop item on a view at its first free spot, or hide it from that view; one undo step.</summary>
    public void ShowDesktopItemOn(string viewId, string key, bool shown)
    {
        if (State.FindView(viewId) is not { } current || ItemKind is not { } kind)
        {
            return;
        }

        if (!shown)
        {
            if (DesktopViews.Shown(current).Contains(key))
            {
                Mutate(state => _ = state.FindView(viewId) is { } view ? DesktopViews.Hide(view, [key]) : 0, undo: UndoAction.Delete);
            }

            return;
        }

        PlaceDesktopItems(viewId, [key]);
    }

    /// <summary>
    /// [S-5527] [S-13703] Place the desktop items <paramref name="keys"/> on a view at its next free cells, in the desktop's
    /// order (<see cref="DesktopViews.Fill"/>, the arrivals' and Auto arrange's reading order, [S-11876]); one undo step.
    /// An item the view shows already, or one no longer listed, is left; nothing on a view that shows no desktop icons.
    /// </summary>
    public void PlaceDesktopItems(string viewId, IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (State.FindView(viewId) is not { } current || ItemKind is not { } kind || !DesktopViews.Holds(current))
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
            foreach (var layout in state.FindView(viewId)?.Layouts ?? [])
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
    /// their icons off it, <see cref="UnplacedItems.Unplace"/>), one undo step, so the page lists them again. The view's
    /// Desktop icons value stays (an All view stays All, the decision of 2026-11-21: as Hide from this view, [S-5527]). Returns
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
        var value = current.DesktopIcons;
        Mutate(state =>
        {
            if (state.FindView(viewId) is { } view)
            {
                left = UnplacedItems.Unplace(view, keys);
            }
        }, undo: UndoAction.Delete);

        Log.Info(Scope, $"{left.Count} desktop icon(s) dropped on the Unplaced icons page left a view that shows {value} desktop icons; it still does");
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
