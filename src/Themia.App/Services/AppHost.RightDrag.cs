using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Services;

/// <summary>
/// [S-23881] The desktop's icons dragged with the right button, as on Explorer's desktop: nothing happens until it is let go,
/// then a menu asks. The icons stay where they are and the held one's picture follows the pointer. The card that was pressed
/// holds the pointer and tells its moves; from there it is the desktop's own drag ([S-5549]): the same offer, routing and drop
/// as the left button's, through the surface under the pointer. Over empty desktop or a fence the menu is Themia's (Copy here,
/// Move here, Create shortcuts here, Cancel); over a folder, a program or the Recycle Bin the target's own shell menu opens.
/// It ends at the desktop's edge: another program's window is reached only by Windows' own drag, which starts from the left
/// button here.
/// </summary>
internal sealed partial class AppHost
{
    private sealed class RightDragState(ItemDragOffer offer, DragPicture? picture)
    {
        public ItemDragOffer Offer { get; } = offer;

        public DragPicture? Picture { get; } = picture;

        /// <summary>The surface it is over, null off Themia's desktop.</summary>
        public DesktopWindow? Over { get; set; }

        public Win32.Point At { get; set; }

        public uint Keys { get; set; } = SurfaceDrops.KeyRightButton;
    }

    private RightDragState? _rightDrag;

    /// <summary>The press now held (or just let go) was a right-button drag: its release is no right-click.</summary>
    private bool _rightDragged;

    /// <summary>[S-5549] What the drag of our own that runs now offers, whichever button drags it; null for none.</summary>
    internal ItemDragOffer? RunningOffer => ItemDrag.Running ?? _rightDrag?.Offer;

    /// <summary>[S-23881] A right-button drag begins on <paramref name="key"/> of <paramref name="surface"/>: the selection it is in, else that icon alone, which is then selected.</summary>
    internal bool BeginRightDrag(string key, DesktopWindow surface)
    {
        // ignore: whether one was left over; a new drag ends it
        _ = CancelRightDrag();
        _renaming?.Finish();
        GestureOn(surface);
        LayoutDesk();
        _desk.Context(key);
        _deskActive = true;
        if (BeginDrag(key, surface.Hwnd) is not { } offer)
        {
            return false;
        }

        _rightDrag = new RightDragState(offer, DragPicture(offer));
        _rightDragged = true;
        return true;
    }

    /// <summary>A new press: the last one's drag is history.</summary>
    internal void RightDragForgotten() => _rightDragged = false;

    internal void RightDragMoved()
    {
        if (_rightDrag is null || !Win32.GetCursorPos(out var at))
        {
            return;
        }

        var surface = !OverDesktop(at) ? null : _windows.FirstOrDefault(w => w.IsAlive && w.Monitor.WorkArea is var area
            && at.X >= area.Left && at.X < area.Right && at.Y >= area.Top && at.Y < area.Bottom);
        static bool Down(Windows.System.VirtualKey key)
            => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        var keys = SurfaceDrops.KeyRightButton
            | (Down(Windows.System.VirtualKey.Shift) ? SurfaceDrops.KeyShift : 0)
            | (Down(Windows.System.VirtualKey.Control) ? SurfaceDrops.KeyControl : 0);
        RightDragOver(surface, at, keys);
    }

    /// <summary>[S-23881] The drag is at the screen point <paramref name="at"/>, over <paramref name="surface"/> (null: off the desktop).</summary>
    internal void RightDragOver(DesktopWindow? surface, Win32.Point at, uint keys)
    {
        if (_rightDrag is not { } drag)
        {
            return;
        }

        if (!ReferenceEquals(surface, drag.Over))
        {
            LeaveRightDrag(drag);
        }

        (drag.Over, drag.At, drag.Keys) = (surface, at, keys);

        // ignore: the effect; the drop asks again
        _ = surface?.OwnDragOver(keys, at, drag.Offer.Effects, drag.Picture);
    }

    /// <summary>[S-23881] The button came up: over the desktop it is dropped, once this input is done with (a menu runs a loop of its own); elsewhere, or the pointer lost, it is given up.</summary>
    internal void EndRightDrag(bool drop)
    {
        if (_rightDrag is not { } drag)
        {
            return;
        }

        if (!drop || drag.Over is not { IsAlive: true } || !_dispatcher.TryEnqueue(() => DropRightDrag(drag)))
        {
            // ignore: that there was one, known here
            _ = CancelRightDrag();
        }
    }

    private void DropRightDrag(RightDragState drag)
    {
        if (!ReferenceEquals(_rightDrag, drag))
        {
            return;
        }

        try
        {
            if (drag.Over is not { IsAlive: true } surface)
            {
                Finish(null);
                return;
            }

            if (!surface.OwnDragMoves)
            {
                Finish(() => surface.OwnDrop(drag.Keys, drag.At, drag.Offer.Effects));
                return;
            }

            // The fence under it keeps showing where the icons would land while the menu is open.
            var at = surface.ToContent(drag.At.X, drag.At.Y);
            var landing = LandingAt(surface, at, Names(drag.Offer.Paths));
            if (!surface.OpenMenuAt(at, RightDropEntries(drag.Offer, Chosen, moves: !surface.RefusesDrag), Closed))
            {
                Log.Warn(Scope, "the menu of a right-button drag did not open");
                Finish(null);
            }

            void Chosen(DropEffect effect) => Finish(effect switch
            {
                DropEffect.Move => surface.OwnDragLand,
                DropEffect.Copy => () => _ = BringOnDesktopAsync(landing, drag.Offer.Paths, DesktopFileUndoKind.Copy),
                DropEffect.Link => () => LinkOnDesktop(landing, drag.Offer.Paths.Count > 0 ? drag.Offer.Paths : drag.Offer.ShellItems),
                _ => null,
            });

            // Closed with nothing chosen: given up. After the line's own click, whichever Windows tells first.
            void Closed()
            {
                if (ReferenceEquals(_rightDrag, drag) && !_dispatcher.TryEnqueue(() => Finish(null)))
                {
                    Finish(null);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "dropping icons dragged with the right button failed", ex);
            Finish(null);
        }

        // What it does (null: nothing), once; the drag is over either way.
        void Finish(Action? act)
        {
            if (!ReferenceEquals(_rightDrag, drag))
            {
                return;
            }

            try
            {
                act?.Invoke();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "what a right-button drag was let go for failed", ex);
            }
            finally
            {
                // ignore: that there was one, known here
                _ = CancelRightDrag();
            }
        }
    }

    /// <summary>[S-23881] The right-button drag is over with nothing more done (Escape, Cancel, let go off the desktop, or what it was let go for is done). False when none runs.</summary>
    internal bool CancelRightDrag()
    {
        if (_rightDrag is not { } drag)
        {
            return false;
        }

        LeaveRightDrag(drag);
        _rightDrag = null;
        EndDrag(drag.Offer);
        return true;
    }

    private static void LeaveRightDrag(RightDragState drag)
    {
        if (drag.Over is { IsAlive: true } over)
        {
            over.OwnDragLeave();
        }
    }

    /// <summary>[S-23881] The menu's lines, as Windows words them; [S-25130] no Move here where a fence takes them back (<paramref name="moves"/> false). Static: a check reads them too.</summary>
    internal static List<ItemMenuEntry> RightDropEntries(ItemDragOffer offer, Action<DropEffect> run, bool moves = true)
    {
        List<ItemMenuEntry> lines = [.. DesktopCommands.DropChoices(offer).Where(effect => moves || effect != DropEffect.Move).Select(effect => effect switch
        {
            DropEffect.Copy => new ItemMenuEntry(Glyphs.Copy, Str.Desktop_Drop_Copy.Text(), () => run(effect)),
            DropEffect.Move => new ItemMenuEntry(null, Str.Desktop_Drop_Move.Text(), () => run(effect)),
            _ => new ItemMenuEntry(Glyphs.PasteShortcut, Str.Desktop_Drop_Shortcuts.Text(), () => run(effect)),
        })];
        lines.Add(ItemMenuEntry.Separator);
        lines.Add(new ItemMenuEntry(null, Str.Common_Cancel.Text(), () => run(DropEffect.None)));
        return lines;
    }

    private static List<string> Names(IReadOnlyList<string> paths) => [.. paths.Select(Path.GetFileName).OfType<string>().Where(n => n.Length > 0)];

    /// <summary>
    /// [S-23881] [S-24494] <paramref name="sources"/> copied or moved (<paramref name="how"/>) into the user's desktop folder, landing
    /// as <paramref name="hint"/> says; one step of the undo log.
    /// </summary>
    private async Task BringOnDesktopAsync(DesktopLandingHint hint, IReadOnlyList<string> sources, DesktopFileUndoKind how)
    {
        try
        {
            if (DesktopFolders.Own() is not { } desktop)
            {
                return;
            }

            hint = hint with { Undo = how, Sources = sources };
            ExpectLanding(hint);
            var work = how == DesktopFileUndoKind.Move ? HostFileOps.Instance.MoveAsync(sources, desktop) : HostFileOps.Instance.CopyAsync(sources, desktop);
            if (await work.ConfigureAwait(true) != FileOpOutcome.Done)
            {
                ForgetLanding(hint);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "bringing files where they were let go failed", ex);
        }
    }

    /// <summary>
    /// [S-23883] Shortcuts to <paramref name="sources"/> in the user's desktop folder, named by Windows, landing as
    /// <paramref name="hint"/> says; one step of the undo log. Paste shortcut and Create shortcuts here both.
    /// </summary>
    private void LinkOnDesktop(DesktopLandingHint hint, IReadOnlyList<string> sources)
    {
        if (DesktopFolders.Own() is not { } desktop)
        {
            return;
        }

        // A shell item's shortcut is named by Windows alone: whatever arrives next is it.
        hint = hint with { Names = [.. sources.All(Path.IsPathFullyQualified) ? Names(sources) : []], Undo = DesktopFileUndoKind.Shortcut };
        ExpectLanding(hint);
        if (!DragDropInterop.LinkInto(desktop, sources))
        {
            ForgetLanding(hint);
            Log.Warn(Scope, $"the shell made no shortcut to {sources.Count} item(s) on the desktop");
        }
    }

    /// <summary>[S-23210] What was to bring arrivals did not: a later file of a like name is not its.</summary>
    private void ForgetLanding(DesktopLandingHint hint)
    {
        if (ReferenceEquals(_landings.Pending, hint))
        {
            _landings.Clear();
        }
    }
}
