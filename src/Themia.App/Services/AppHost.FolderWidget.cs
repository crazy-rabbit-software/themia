using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>[S-24981] "Show as widget" on a desktop folder: a Folder widget of it beside its icon.</summary>
internal sealed partial class AppHost
{
    /// <summary>[S-24981] The kind that shows a folder's contents, or null in a build without it.</summary>
    private static WidgetDescriptor? FolderKind
        => ModuleCatalog.Widgets.FirstOrDefault(d => typeof(IShowsFolder).IsAssignableFrom(d.ConfigType));

    /// <summary>
    /// [S-24981] A Folder widget of the desktop folder <paramref name="key"/> at its kind's own size, on the view the menu opened on,
    /// beside the icon. The icon and the folder stay as they are; one undo step. A licence that holds no more widgets refuses it, as any.
    /// </summary>
    private void ShowFolderAsWidget(string key)
    {
        var surface = _windows.FirstOrDefault(w => w.IsAlive && w.Hwnd == _deskMenuAt.Owner) ?? KeyboardSurface ?? DesktopKeysSurface;
        if (FolderKind is not { } kind || surface is null || !surface.Metrics.IsUsable)
        {
            return;
        }

        var pick = new WidgetPick(kind.Id);
        var widget = WidgetInstance.Create(pick, default);
        var view = State.ViewForMonitor(surface.Monitor.Id);
        var box = PlacementPayload.NewSize(pick, pick.Natural.Width, pick.Natural.Height, surface.Metrics, surface.SizesNow);
        if (widget.Config is not IShowsFolder shows
            || FolderBeside.Place(ShownArrangement(view, surface.Surface), key, (box.W, box.H), surface.Metrics) is not { } rect
            || !AllowCreate(Themia.Core.Licensing.LicenseUsage.Counted([widget.Config])))
        {
            return;
        }

        shows.Folder = key;
        widget.Rect = rect;
        Mutate(
            _ =>
            {
                // [S-20895] Put on what the display shows.
                if (EditArrangement(view, surface.Surface) is not null)
                {
                    view.Add(widget);
                }
            },
            undo: UndoAction.Add);
        Log.Info(Scope, "a desktop folder is shown as a widget");
    }
}
