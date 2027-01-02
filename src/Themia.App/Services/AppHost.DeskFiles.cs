using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Services;

/// <summary>
/// Files let go on the desktop's empty places and its fences ([S-1021], [S-13005]): into the desktop folder by the shell's own
/// target, as on Windows' desktop. [S-24490] Those that lie in a desktop folder already are placed as icons instead, and no file
/// of theirs is touched: Windows would only say that source and destination are the same.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>
    /// [S-24497] What letting go of <paramref name="drag"/> on <paramref name="view"/> would do (empty desktop, or one of its fences;
    /// <paramref name="place"/>: how the caption names it).
    /// </summary>
    internal DropEffect DeskFilesOver(ViewState view, WidgetDrag drag, string place)
    {
        if (DesktopFolders.Own() is not { } desktop)
        {
            return DropEffect.None;
        }

        drag.Place = place;
        var way = drag.Desk.Way(drag.Keys, drag.RightButton, drag.Allowed);
        if (way == DesktopDropWay.Windows)
        {
            return SurfaceDrops.Single(drag.ForwardOver(desktop, DropEffect.None));
        }

        // [S-24493] The others' copy or move is what the caption says: it is the part that does something to files.
        if (way == DesktopDropWay.Place && drag.Desk.Others.Count > 0 && SurfaceDrops.Single(drag.ForwardRestOver(desktop)) is var rest and not DropEffect.None)
        {
            return rest;
        }

        drag.EndForward();
        drag.Place = null;
        var keys = Listed(drag.Desk.Here);
        if (keys.Count == 0 && way == DesktopDropWay.Place)
        {
            // A hidden file: Windows shows it on no desktop, and it is in the folder already.
            return DropEffect.None;
        }

        var shown = DesktopViews.Shown(view);
        drag.Lands = keys.All(shown.Contains) ? DeskLanding.Moves : DeskLanding.Adds;
        return DesktopCommands.MoveEffect(drag.Allowed);
    }

    /// <summary>
    /// [S-24490] <paramref name="drag"/> let go at <paramref name="dip"/> of <paramref name="surface"/>, on <paramref name="fence"/> or
    /// (null) on empty desktop. Returns what the source is told: [S-24492] never a move once icons were placed.
    /// </summary>
    internal DropEffect DropDeskFiles(DesktopWindow surface, WidgetDrag drag, Point dip, string? fence)
    {
        if (DesktopFolders.Own() is not { } desktop)
        {
            return DropEffect.None;
        }

        var drop = drag.Desk;
        switch (drop.Way(drag.Keys, drag.RightButton, drag.Allowed))
        {
            case DesktopDropWay.Ask:
                // After the drop: the source waits inside it, and a menu runs until it is answered.
                var allowed = drag.Allowed;
                if (!_dispatcher.TryEnqueue(() => AskDeskFiles(surface, dip, fence, drop, allowed)))
                {
                    Log.Warn(Scope, "the menu of a right-button drop could not be queued");
                }

                return DropEffect.None;

            case DesktopDropWay.Place:
                // The icons first: what Windows brings then lands beside them ([S-11876]).
                _ = PlaceDeskItems(surface, drop.Here, Fraction(dip, surface.Metrics), fence); // ignore: said in the log where it could not
                if (drop.Others.Count == 0)
                {
                    return DropEffect.None;
                }

                Expect(Names(drop.Others));
                var rest = drag.ForwardRestDrop(desktop);
                NoteDropUndo(drag.Performed, drop.Others);
                return DesktopDrop.Answer(rest);

            default:
                // [S-13102] What the shell does is one step of the undo log once the files arrive.
                Expect(DropNames(drag));
                var done = drag.ForwardDrop(desktop, DropEffect.None);
                NoteDropUndo(drag.Performed, drag.Paths);
                return done;
        }

        // [S-5591] What arrives under these names lands here.
        void Expect(IReadOnlyList<string> names)
        {
            if (surface.Metrics.IsUsable)
            {
                ExpectLanding(LandingAt(surface, dip, names, fence));
            }
        }
    }

    /// <summary>[S-24494] The right button let go of files some of which lie on the desktop already: what an icon's own right-button drag asks ([S-23881]).</summary>
    private void AskDeskFiles(DesktopWindow surface, Point dip, string? fence, DesktopDrop drop, DropEffect allowed)
    {
        try
        {
            if (!surface.IsAlive || !surface.Metrics.IsUsable)
            {
                return;
            }

            IReadOnlyList<string> all = [.. drop.Here, .. drop.Others];
            var landing = LandingAt(surface, dip, Names(all), fence);
            if (!surface.OpenMenuAt(dip, RightDropEntries(new ItemDragOffer(all, allowed), Chosen, moves: fence is not null || TakenBack(surface.Layout, Listed(drop.Here)) is null)))
            {
                Log.Warn(Scope, "the menu of a right-button drop did not open");
            }

            void Chosen(DropEffect effect)
            {
                switch (effect)
                {
                    case DropEffect.Move:
                        _ = PlaceDeskItems(surface, drop.Here, Fraction(dip, surface.Metrics), fence); // ignore: said in the log where it could not
                        if (drop.Others.Count > 0)
                        {
                            _ = BringOnDesktopAsync(landing with { Names = Names(drop.Others) }, drop.Others,
                                allowed.HasFlag(DropEffect.Move) ? DesktopFileUndoKind.Move : DesktopFileUndoKind.Copy);
                        }

                        break;
                    case DropEffect.Copy:
                        _ = BringOnDesktopAsync(landing, all, DesktopFileUndoKind.Copy);
                        break;
                    case DropEffect.Link:
                        LinkOnDesktop(landing, all);
                        break;
                    default:
                        break; // Cancel
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "asking what a right-button drop does failed", ex);
        }
    }

    /// <summary>[S-24496] A cut of desktop items pasted: into the fence <paramref name="hint"/> names, else at the click of the menu, else what the view lacks where an arrival lands.</summary>
    private void PlacePasted(IReadOnlyList<string> keys, DesktopWindow? surface, (DesktopWindow Surface, double X, double Y)? at, DesktopLandingHint? hint)
    {
        var on = hint is { Fence: not null } ? _windows.FirstOrDefault(w => w.IsAlive && string.Equals(w.CurrentViewId, hint.ViewId, StringComparison.Ordinal)) : surface;
        if (on is null)
        {
            Log.Warn(Scope, "a cut of desktop items was pasted with no display that shows the view");
            return;
        }

        if (hint?.Fence is null && TakenBack(on.Layout, Listed(keys)) is { } refused)
        {
            SayTakenBack(refused);
            return;
        }

        if (hint?.Fence is null && at is null && hint is { X: { } x, Y: { } y } && State.FindView(on.CurrentViewId) is { } view)
        {
            // Ctrl+V at the last press: an icon the view lacks goes there; none it shows jumps to a press of long ago.
            var shown = DesktopViews.Shown(view);
            _ = PlaceDeskItems(on, [.. keys.Where(k => !shown.Contains(k))], (x, y), null); // ignore: said in the log where it could not
            return;
        }

        _ = PlaceDeskItems(on, keys, at is { } spot && hint?.Fence is null ? (spot.X, spot.Y) : null, hint?.Fence); // ignore: as above
    }

    /// <summary>Those of <paramref name="keys"/> Windows lists on the desktop: a hidden file it does not show has no icon.</summary>
    private static List<string> Listed(IReadOnlyList<string> keys)
        => [.. keys.Select(HostDesktopItems.Instance.Find).OfType<DesktopItem>().Select(item => item.Key)];

    /// <summary>
    /// [S-24490] [S-24495] The desktop items <paramref name="keys"/> placed on the view <paramref name="surface"/> shows
    /// (<see cref="DesktopPlacing.Place"/>), one undo step; [S-24951] one another view had leaves it. False when nothing was placed.
    /// </summary>
    private bool PlaceDeskItems(DesktopWindow surface, IReadOnlyList<string> keys, (double X, double Y)? at, string? fence)
    {
        var listed = Listed(keys);
        var screen = surface.Metrics;
        if (listed.Count == 0 || !screen.IsUsable || !surface.Surface.Writable || ItemKind is null || State.FindView(surface.CurrentViewId) is not { } view)
        {
            Log.Info(Scope, $"none of {keys.Count} desktop item(s) placed: {(listed.Count == 0 ? "Windows lists none of them" : "the display has not settled")}");
            return false;
        }

        // [S-25130] On the empty desktop none a fence takes back.
        if (fence is null && TakenBack(surface.Layout, listed) is { } refused)
        {
            SayTakenBack(refused);
            return false;
        }

        var shown = DesktopViews.Shown(view);
        var adds = listed.Any(key => !shown.Contains(key));
        var placed = 0;
        Mutate(_ =>
        {
            if (EditArrangement(view, surface.Surface) is { } layout)
            {
                placed = DesktopPlacing.Place(layout, listed, at, fence, screen, DeskIconSize(layout.View, screen), FenceIcon, SearchedFences);
            }
        }, undo: adds ? UndoAction.Add : UndoAction.Move);
        Log.Info(Scope, $"{listed.Count} desktop item(s) placed where they were let go, {placed} of them new on the view; no file touched");
        return true;
    }
}
