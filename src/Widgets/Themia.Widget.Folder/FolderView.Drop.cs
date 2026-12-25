using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Widgets;

internal partial class FolderView
{
    /// <summary>
    /// [S-1332] [S-20250] The view of one folder, which files are dropped into. A list that is no folder is the plain view, no
    /// drop target at all: the surface then treats a drop over it as over any widget that takes none.
    /// </summary>
    private sealed partial class OfPlace(IWidgetHost host, FolderSource source, FileListConfig config) : FolderView(host, source, config), IWidgetDropTarget
    {
        // ---- drop in --------------------------------------------------------------------------------

        /// <summary>Where a drop at <paramref name="local"/> (this view's DIPs) goes: the folder row under the pointer, else the folder on screen.</summary>
        private (string Destination, ItemVisual? Folder) DropDestination(Point local)
        {
            // Root coordinates: FindElementsInHostCoordinates hit-tests against the window's content.
            if (_scroll.Visibility == Visibility.Visible && VisualAtPoint(TransformToVisual(null).TransformPoint(local)) is { Entry.IsDirectory: true } folder)
            {
                return (folder.Entry.FullPath, folder);
            }

            return (CurrentPath, null);
        }

        /// <summary>
        /// [S-1332] What a drop into <paramref name="destination"/> does: plain drop moves, Ctrl copies
        /// (<see cref="FileDrops.Choose"/>); virtual files can only be copied. None when every dragged item
        /// is already there or is the destination's own ancestor (<see cref="FileDrops.Pastable"/>), so the
        /// drag says "nothing to do" instead of offering a move that would not move anything.
        /// </summary>
        private static DropEffect DropEffectFor(IWidgetDrag drag, string destination)
        {
            if (drag.Paths.Count == 0)
            {
                // [S-23740] Files with no path yet, or held back till the drop: the folder's own target says whether there are any.
                return drag.Allowed.HasFlag(DropEffect.Copy) ? DropEffect.Copy : DropEffect.None;
            }

            var effect = FileDrops.Choose(drag.Ctrl, drag.Shift, drag.Allowed & (DropEffect.Copy | DropEffect.Move));
            return effect != DropEffect.None && FileDrops.Pastable(drag.Paths, destination, effect).Count > 0 ? effect : DropEffect.None;
        }

        /// <inheritdoc />
        DropEffect IWidgetDropTarget.DragOver(IWidgetDrag drag, Point local)
        {
            if (CurrentPath.Length == 0)
            {
                SetDropVisual(null);
                return DropEffect.None;
            }

            var (destination, folder) = DropDestination(local);
            var effect = DropEffectFor(drag, destination);

            if (effect == DropEffect.None)
            {
                SetDropVisual(null);
                drag.EndForward();
                return DropEffect.None;
            }

            // The shell's target for that folder has the last word (a read-only share answers None).
            var answered = SurfaceDrops.Single(drag.ForwardOver(destination, effect));
            SetDropVisual(answered == DropEffect.None ? null : folder);
            drag.Place = FolderPath.DisplayName(destination);
            return answered;
        }

        /// <inheritdoc />
        void IWidgetDropTarget.DragLeave() => SetDropVisual(null);

        private void SetDropVisual(ItemVisual? folder)
        {
            if (ReferenceEquals(folder, _dropVisual))
            {
                return;
            }

            if (_dropVisual is { } old)
            {
                old.DropTarget = false;
                Paint(old);
            }

            _dropVisual = folder;

            if (folder is not null)
            {
                folder.DropTarget = true;
                Paint(folder);
            }
        }

        /// <summary>
        /// [S-1332] Files from Explorer, Outlook or another folder widget, into the folder row under the
        /// pointer or the folder on screen, carried out by that folder's shell drop target with the effect
        /// <see cref="DropEffectFor"/> chose. The watcher ([S-1333]) shows the result.
        /// </summary>
        DropEffect IWidgetDropTarget.Drop(IWidgetDrag drag, Point local)
        {
            SetDropVisual(null);

            if (CurrentPath.Length == 0)
            {
                return DropEffect.None;
            }

            var (destination, _) = DropDestination(local);
            var effect = DropEffectFor(drag, destination);

            if (effect == DropEffect.None)
            {
                return DropEffect.None;
            }

            var done = drag.ForwardDrop(destination, effect);
            Themia.Core.Diagnostics.Log.Debug(DropScope, $"drop of {drag.ItemCount} item(s) into the folder: {done}");
            return done;
        }
    }
}
