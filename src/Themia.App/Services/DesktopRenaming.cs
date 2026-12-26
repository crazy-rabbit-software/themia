using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services.Devices;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-5543] [S-5584] [S-23206] [S-23744] Renaming on the desktop: the one box that is open, on which icon of which display, and what a name typed
/// there does (Explorer's rules, <see cref="DesktopRename"/>), for a desktop item, an own icon and several selected.
/// </summary>
internal sealed class DesktopRenaming(AppHost host, DesktopSelection desk, DesktopUndo undo)
{
    private const string Scope = "host";

    private (string Key, string Widget, DesktopWindow Surface)? _box;

    /// <summary>[S-23744] The other icons selected when the box was asked for, which its name is for too; empty for one.</summary>
    private IReadOnlyList<string> _also = [];

    /// <summary>The widget that shows the box; null while none is open.</summary>
    public string? Widget => _box?.Widget;

    /// <summary>[S-23201] The display the box is on.</summary>
    public DesktopWindow? Surface => _box?.Surface;

    /// <summary>
    /// [S-5543] [S-5584] F2: the focused icon's name becomes a box on its widget (the one the keys came
    /// from, else the one holding the keyboard, else its widget on the display of the last gesture, [S-5540]). A desktop item is renamed
    /// through the shell, an own icon by its label; shell items are not renamed in place.
    /// </summary>
    public bool Begin(string? key, string? widgetId)
    {
        if (key is null || !CanRename(key))
        {
            return false;
        }

        var widget = widgetId is not null && WidgetShows(widgetId, key) ? widgetId
            : host.KeyboardHolder?.Model is { Config: IDesktopItemConfig held } holder && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(held), key) ? holder.Id
            : host.DeskPlace(key) is { } place ? place.Widget.Id
            : null;
        if (widget is null)
        {
            return false;
        }

        if (host.SurfaceHolding(widget) is not { } surface)
        {
            return false;
        }

        _box = (key, widget, surface);
        _also = desk.Selected.Count > 1 && desk.IsSelected(key)
            ? [.. host.DeskIcons(desk.Selected).Where(i => i.Kind == DeskIconKind.Item && !DesktopItemKeys.Comparer.Equals(i.Key, key) && CanRename(i.Key)).Select(i => i.Key)]
            : [];
        host.RepaintDesk();
        return true;
    }

    private bool WidgetShows(string widgetId, string key)
        => host.State.Views.SelectMany(v => v.Widgets).Any(w => w.Id == widgetId && w.Config is IDesktopItemConfig c && DesktopItemKeys.Comparer.Equals(DesktopItemKeys.Of(c), key));

    /// <summary>[S-5543] The name typed in the box is taken; why not, or null.</summary>
    public string? Commit(string key, string text, RenameEnd end)
    {
        var also = _also;
        if (_box is not { } box || !DesktopItemKeys.Comparer.Equals(box.Key, key))
        {
            Cancel();
            return null;
        }

        // [S-23206] Tab goes on to a neighbour in the order as it is now, before the new name changes a key.
        var next = end is RenameEnd.Next or RenameEnd.Previous
            ? DesktopRename.Neighbour([.. desk.Ordered.Select(b => b.Key)], key, end == RenameEnd.Previous, CanRename)
            : null;
        string? why = null;
        if (DesktopItemKeys.IsOwn(key))
        {
            Cancel();
            RenameOwnIcon(key, text);
        }
        else if (HostDesktopItems.Instance.Find(key) is { } item)
        {
            why = also.Count > 0 ? RenameSeveral(item, also, text) : Rename(item, text, closeBox: true);
        }
        else
        {
            Cancel();
        }

        if (why is not null)
        {
            if (end != RenameEnd.Leave)
            {
                return why;
            }

            // [S-23202] Left with a name Windows refuses: the item keeps its own, and the user is told; an emptied box is no name to speak of.
            Cancel();
            if (!string.IsNullOrWhiteSpace(text))
            {
                Notices.Show(new Notice(NoticeKind.Warning, why) { Key = "desktop-rename" });
            }

            return null;
        }

        if (next is not null)
        {
            host.GestureOn(box.Surface);
            desk.SelectWhenShown(next);
            _ = Begin(next, null); // ignore: one that went meanwhile opens no box
        }

        return null;
    }

    /// <summary>[S-5543] [S-5584] Whether the icon under <paramref name="key"/> can be renamed in place: an own icon, or a desktop item the shell renames.</summary>
    private bool CanRename(string key) => DesktopCommands.Rename(host.DeskIconOf(key)) switch
    {
        DeskRename.None => false,
        DeskRename.Shell => HostDesktopItems.Instance.Find(key) is { } item && DesktopRename.CanRename(item),
        _ => true,
    };

    /// <summary>
    /// [S-5570] A screen reader's value pattern sets the name: F2's rules without the box ([S-5543],
    /// [S-5584]); shell items are not renamed.
    /// </summary>
    public string? To(string key, string name)
    {
        if (DesktopItemKeys.IsOwn(key))
        {
            RenameOwnIcon(key, name);
            return null;
        }

        return HostDesktopItems.Instance.Find(key) is { } item && DesktopRename.CanRename(item)
            ? Rename(item, name, closeBox: false)
            : null;
    }

    /// <summary>
    /// [S-5584] An own icon's label is set to <paramref name="typed"/> (the target's own name, or
    /// nothing, clears it): one undo step, and none when the name is the one it has.
    /// </summary>
    private void RenameOwnIcon(string key, string typed)
    {
        if (host.DeskPlace(key) is not { } at || at.Widget.Config is not IDesktopItemConfig config
            || at.Widget.Config.Clone() is not IDesktopItemConfig probe || !probe.RenameOwn(typed))
        {
            return;
        }

        // A widget's content is no part of the layout an undo restores: the step carries the two names itself.
        host.Mutate(_ => config.RenameOwn(typed), undo: UndoAction.Change, effect: new OwnIconNameStep(at.Widget.Id, config.OwnName, probe.OwnName));
    }

    /// <summary>[S-5543] One rename by F2's rules: the sentence why not, or null once handed to the shell (or unchanged).</summary>
    private string? Rename(DesktopItem item, string text, bool closeBox)
    {
        var result = DesktopRename.Commit(item, text, DesktopRename.Siblings(item.Key, HostDesktopItems.Instance.Items));
        switch (result.Verdict)
        {
            case DesktopRenameVerdict.Invalid:
                return FileNames.Message(result.Problem);
            case DesktopRenameVerdict.Clash:
                return Str.Desktop_Rename_Clash.Text();
            case DesktopRenameVerdict.Rename when result.FullName is { } full:
                if (closeBox)
                {
                    Cancel();
                }

                _ = RenameAsync(item.Key, full);
                return null;
            default:
                if (closeBox)
                {
                    Cancel();
                }

                return null;
        }
    }

    /// <summary>
    /// [S-23744] F2 with several selected, as Explorer: the name typed for one is every one's, numbered, each keeping its
    /// extension. One operation of the shell's and one step of the undo log. Returns why not, as <see cref="Rename"/>.
    /// </summary>
    private string? RenameSeveral(DesktopItem item, IReadOnlyList<string> also, string text)
    {
        var typed = DesktopRename.Commit(item, text, []);
        if (typed.Verdict == DesktopRenameVerdict.Invalid)
        {
            return FileNames.Message(typed.Problem);
        }

        Cancel();
        if (typed is not { Verdict: DesktopRenameVerdict.Rename, FullName: { } full })
        {
            return null;
        }

        var items = HostDesktopItems.Instance.Items;
        _ = RenameAllAsync(DesktopRename.Several(item, [.. also.Select(HostDesktopItems.Instance.Find).OfType<DesktopItem>()], full, items));
        return null;
    }

    private async Task RenameAllAsync(IReadOnlyList<(string Key, string FullName)> renames)
    {
        try
        {
            List<(string Old, string New)> pairs = [.. renames.Select(r => (r.Key, Path.Combine(Path.GetDirectoryName(r.Key) ?? string.Empty, r.FullName)))];
            desk.SelectWhenShown(pairs[0].New);
            undo.ExpectRenames(pairs);
            if (await HostDesktopItems.Instance.RenamingAsync(pairs, () => ShellFileOps.RenameAllAsync(renames)).ConfigureAwait(true) != FileOpOutcome.Done)
            {
                desk.Expect(null);
                Log.Info(Scope, "not every one of several desktop items was renamed (the shell said no, or the user cancelled)");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "renaming several desktop items failed", ex);
        }
    }

    /// <summary>[S-5543] Through the shell's own rename (its prompts, Explorer's undo); the notification then rewrites the key ([S-5520]).</summary>
    private async Task RenameAsync(string key, string fullName)
    {
        try
        {
            var folder = Path.GetDirectoryName(key) ?? string.Empty;
            desk.SelectWhenShown(Path.Combine(folder, fullName));

            // [S-13102] Once a read of the desktop hears it, the rename is one step of the undo log.
            var renamed = Path.Combine(folder, fullName);
            undo.ExpectRenames([(key, renamed)]);
            if (await HostFileOps.Instance.RenameAsync(key, fullName).ConfigureAwait(true) != FileOpOutcome.Done)
            {
                // Nothing comes under the new name: the item is still what it was.
                undo.ForgetRename(renamed);
                desk.Expect(null);
                Log.Info(Scope, "a desktop item was not renamed (the shell said no, or the user cancelled)");
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "renaming a desktop item failed", ex);
        }
    }

    /// <summary>[S-5543] The box closes, the name as it was.</summary>
    public void Cancel()
    {
        if (_box is null)
        {
            return;
        }

        _box = null;
        host.RepaintDesk();
    }

    /// <summary>
    /// [S-5543] [S-23202] A press anywhere but on the item being renamed (<paramref name="pressed"/>) takes the name typed, as
    /// Explorer's desktop does; the view hands over its box's text (<see cref="IDesktopIconView.FinishRename"/>).
    /// </summary>
    public void Finish(string? pressed = null)
    {
        if (_box is not { } box || (pressed is not null && DesktopItemKeys.Comparer.Equals(pressed, box.Key)))
        {
            return;
        }

        if (box.Surface.IsAlive)
        {
            (box.Surface.CardFor(box.Widget)?.View as IDesktopIconView)?.FinishRename();
        }

        // The card may be gone, or its box not made yet: nothing was typed then.
        if (_box == box)
        {
            Cancel();
        }
    }
}
