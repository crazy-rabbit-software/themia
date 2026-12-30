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
/// <param name="WindowsIcons">[S-24802] The selection is This PC, the Recycle Bin or another of Windows' own alone: no file, so
/// Windows' own desktop icon settings are opened, where they are switched off.</param>
public sealed record DeskRemoval(IReadOnlyList<string> Files, IReadOnlyList<string> Widgets, bool WindowsIcons = false)
{
    /// <summary>Whether it does nothing.</summary>
    public bool IsEmpty => Files.Count == 0 && Widgets.Count == 0 && !WindowsIcons;
}

/// <summary>
/// [S-14320] [S-5583] [S-12950] [S-24802] What Delete (and Shift+Delete, and a menu's Delete line) does to which selected
/// items. Pure: the host carries it out. An icon goes the same way in edit mode and outside it: a desktop item's file to the
/// shell's delete, an own icon's widget off the desktop (<see cref="DesktopCommands.Delete"/>, the icons' one rule). Any other
/// widget is removed in edit mode and held outside it (<see cref="WidgetLock"/>).
/// </summary>
public static class DesktopDelete
{
    /// <summary>The removal Delete makes of <paramref name="selection"/>.</summary>
    public static DeskRemoval Of(IReadOnlyList<DeskDeleting> selection, bool editMode)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var icons = DesktopCommands.Delete([.. selection.Select(s => s.Icon).OfType<DeskIcon>()]);
        var own = new HashSet<string>(icons.OwnKeys, DesktopItemKeys.Comparer);
        List<string> widgets = [.. selection
            .Where(s => s.Icon is { } icon ? own.Contains(icon.Key) : editMode)
            .Select(s => s.WidgetId)
            .Distinct(StringComparer.Ordinal)];
        return new DeskRemoval(icons.Files, widgets, selection.Count > 0 && selection.All(s => s.Icon?.Kind == DeskIconKind.ShellItem));
    }
}
