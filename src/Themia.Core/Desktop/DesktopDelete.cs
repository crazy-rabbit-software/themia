using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-14320] One selected widget as Delete sees it: its id and, for a desktop icon (either source), the icon as the
/// desktop's commands see it (<see cref="DeskIcon"/>); null for any other widget (a clock, a list, a fence).
/// </summary>
public readonly record struct DeskDeleting(string WidgetId, DeskIcon? Icon);

/// <summary>
/// [S-14320] What one Delete does: the desktop items' files handed to the shell's own delete (the Recycle Bin, or for good
/// with Shift, the shell's prompt as the user set it up), and the widgets taken off the desktop (one undoable step of the
/// one history, their places and config kept by the step). Never both for one item: a
/// desktop item's widget goes with its file, by the listing.
/// </summary>
public sealed record DeskRemoval(IReadOnlyList<string> Files, IReadOnlyList<string> Widgets)
{
    /// <summary>Whether it does nothing.</summary>
    public bool IsEmpty => Files.Count == 0 && Widgets.Count == 0;
}

/// <summary>
/// [S-14320] [S-5524] [S-5583] [S-12950] What Delete (and Shift+Delete, and a menu's Delete line) does to which selected
/// items, given edit mode. Pure: the host carries it out.
/// <list type="bullet">
/// <item>Edit mode ([S-5524]): every selected widget leaves this view, a desktop item's too (its file stays; it is listed as
/// unplaced); no file is touched.</item>
/// <item>Outside edit mode, desktop icons alone (<see cref="WidgetLock"/>): the desktop items' files go to the shell's delete
/// and the own icons' widgets are removed (<see cref="DesktopCommands.Delete"/>, the icons' one rule, [S-5583]). Any other
/// widget is held: it is removed in edit mode.</item>
/// </list>
/// </summary>
public static class DesktopDelete
{
    /// <summary>The removal Delete makes of <paramref name="selection"/>.</summary>
    public static DeskRemoval Of(IReadOnlyList<DeskDeleting> selection, bool editMode)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (editMode)
        {
            return new DeskRemoval([], [.. selection.Select(s => s.WidgetId).Distinct(StringComparer.Ordinal)]);
        }

        var icons = DesktopCommands.Delete([.. selection.Select(s => s.Icon).OfType<DeskIcon>()]);
        var own = new HashSet<string>(icons.OwnKeys, DesktopItemKeys.Comparer);
        List<string> widgets = [.. selection
            .Where(s => s.Icon is { } icon && own.Contains(icon.Key))
            .Select(s => s.WidgetId)
            .Distinct(StringComparer.Ordinal)];
        return new DeskRemoval(icons.Files, widgets);
    }
}
