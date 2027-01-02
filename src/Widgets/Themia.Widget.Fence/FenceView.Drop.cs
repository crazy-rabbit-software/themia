using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Windows.Foundation;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-13005] Files from outside dropped on a fence (Explorer, a browser, an app): into the user's desktop folder through the
/// shell's own drop target (copy, move, link, the right-drag menu, virtual files), and they arrive in this fence; [S-24490] those
/// that lie on the desktop already are placed in it, no file touched. Never in
/// edit mode, never on a search fence. [S-13041] The desktop's own icons never drop here: they land on the fence's cells by
/// the desktop's one move and drop computation (the surface takes even a shell drag of them over the fence), and a drop over
/// one of the fence's folder icons is that icon's own, as on the free desktop.
/// </summary>
internal sealed partial class FenceView : IWidgetDropTarget
{
    DropEffect IWidgetDropTarget.DragOver(IWidgetDrag drag, Point local)
    {
        try
        {
            if (!Acts || WidgetId is not { } id)
            {
                return DropEffect.None;
            }

            // [S-25058] On a tab: into that one, which opens after a moment.
            var tab = TabAt(local);
            Fences.HoldOverTab(tab is { Shown: false } other ? other.Id : null);
            var effect = tab is null && Searches ? DropEffect.None : Fences.FilesOver(tab?.Id ?? id, drag, tab?.Title ?? Head.Title);
            LightTab(effect == DropEffect.None ? null : tab?.Id);
            return effect;
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a drag over a fence failed", ex);
            return DropEffect.None;
        }
    }

    void IWidgetDropTarget.DragLeave()
    {
        // A fence shows nothing of a drag of files over it but the caption, and the tab it is on.
        LightTab(null);
        Fences.HoldOverTab(null);
    }

    DropEffect IWidgetDropTarget.Drop(IWidgetDrag drag, Point local)
    {
        try
        {
            LightTab(null);
            Fences.HoldOverTab(null);
            var tab = TabAt(local);
            return !Acts || WidgetId is not { } id || (tab is null && Searches) ? DropEffect.None : Fences.DropFiles(tab?.Id ?? id, drag);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a drop on a fence failed", ex);
            return DropEffect.None;
        }
    }
}
