using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.App.Services;

/// <summary>
/// [S-1592] The selection commands: copy, cut, paste, delete and layering. Each acts
/// on the whole selection; the ones that produce or move widgets start a placement ([S-1587]).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The selection's view, when something is selected and the view still exists.</summary>
    private ViewState? SelectionView => Selection.IsEmpty ? null : State.FindView(Selection.ViewId);

    /// <summary>
    /// [S-20890] The surface the selection is on: the first live display that shows the selection's view (a selection is made
    /// on one), else that view as no display shows it (no metrics, not settled).
    /// </summary>
    private SurfaceMetrics SelectionSurface
        => _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.CurrentViewId, Selection.ViewId, StringComparison.Ordinal))?.Surface
            ?? new SurfaceMetrics(Selection.ViewId ?? string.Empty, default, 1, Settled: false);

    /// <summary>[S-20890] The arrangement the selection is in: the one its surface shows (<see cref="SelectionSurface"/>), or null with nothing selected.</summary>
    private Arrangement? SelectionLayout => SelectionView is { } view ? ShownArrangement(view, SelectionSurface) : null;

    /// <summary>[S-72] Snapshot the selection onto the clipboard.</summary>
    public void CopySelected()
    {
        if (SelectionLayout is { } layout)
        {
            Clipboard.Copy(layout, Selection.Ids);
        }
    }

    /// <summary>[S-73] Mark the selection to be moved by the next paste. Nothing moves yet.</summary>
    public void CutSelected()
    {
        if (SelectionLayout is { } layout)
        {
            Clipboard.Cut(layout, Selection.Ids);
        }
    }

    /// <summary>[S-74] Paste: the clipboard's widgets follow the pointer until a click drops them.</summary>
    public void Paste()
    {
        if (Clipboard.Payload is { } payload)
        {
            BeginPlacement(payload);
        }
    }

    /// <summary>[S-1592] Edit mode's Delete: the selected widgets go in one write, [S-24802] the desktop icons among them as on the locked desktop (<see cref="DesktopDelete"/>: their files to the Recycle Bin).</summary>
    public void DeleteSelected()
    {
        if (SelectionLayout is not { } layout)
        {
            return;
        }

        List<DeskDeleting> picked = [.. Selection.Ids.Select(id => new DeskDeleting(id, layout.Find(id)?.Config is IDesktopItemConfig icon ? DeskIcon.Of(icon, PathExists) : null))];
        CarryOut(DesktopDelete.Of(picked, editMode: true), [.. picked.Select(p => p.Icon).OfType<DeskIcon>()], permanent: false);
        Select(null);
    }

    /// <summary>
    /// [S-881] [S-14320] The widgets <paramref name="ids"/> taken off the desktop, from every view that holds them: one undoable
    /// step of the one history (Ctrl+Z, here and on the desktop, puts them back where they were, with their config) and the way
    /// back offered, as Delete asks nothing first ([B9]). No file is touched: a fence's items stay on the free desktop where it
    /// showed them ([S-13009]; the undo brings it back with them). Edit mode's Delete and the desktop's both come here.
    /// </summary>
    private void RemoveWidgets(IReadOnlyList<string> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        var gone = new HashSet<string>(ids, StringComparer.Ordinal);
        _renaming?.Finish();
        Mutate(state =>
        {
            foreach (var view in state.Views)
            {
                // The rest first; then each fence, whose items stay where it showed them on each screen.
                var fences = view.Widgets.Where(w => gone.Contains(w.Id) && w.Config is IHoldsDesktopItems).Select(w => w.Id).ToList();
                view.RemoveAll(w => gone.Contains(w.Id) && w.Config is not IHoldsDesktopItems);
                foreach (var fence in fences)
                {
                    PutBackFenceItems(view, fence);
                }
            }
        }, undo: UndoAction.Delete);
        OfferUndo(Str.Shell_Undo_DeletedWidgets.Plural(gone.Count));
    }

    /// <summary>
    /// [S-874]/[S-1592] Bring the selection to the front, or send it to the back, keeping the order
    /// the selected widgets had among themselves.
    /// </summary>
    public void ZOrderSelected(bool front)
    {
        if (SelectionView is not { } view)
        {
            return;
        }

        var surface = SelectionSurface;
        var ids = SelectionRules.InView(ShownArrangement(view, surface), Selection.Ids);
        if (!front)
        {
            ids.Reverse();
        }

        Mutate(state =>
        {
            // [S-20895] The drawing order is the arrangement's, one for every screen.
            if (EditArrangement(view, surface) is not { } layout)
            {
                return;
            }

            foreach (var id in ids)
            {
                // ignore: false only means that widget was already at the front (back)
                _ = front ? layout.BringToFront(id) : layout.SendToBack(id);
            }
        }, undo: UndoAction.Arrange);
    }

    /// <summary>[S-1582] Ctrl+A: everything on the display under the pointer.</summary>
    public void SelectAllUnderCursor() => (SurfaceUnderCursor() ?? _windows.FirstOrDefault())?.SelectAll();
}
