using Themia.Core.Model;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-12950] The desktop's one lock (owner, 2026-12-25: "locking widgets should not be a separate thing anymore. the widgets
/// should always be locked when not in edit mode. (except for the icon widgets)"): outside edit mode only desktop icons are
/// moved, selected and deleted; every other widget, a fence included, stays where it is and its press is its own (its click,
/// its band, its drag). In edit mode everything is. No setting holds it. Pure.
/// </summary>
public static class WidgetLock
{
    /// <summary>Whether <paramref name="widget"/> is a desktop icon (either source, [S-5600]): the one kind the lock leaves free.</summary>
    public static bool IsIcon(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return widget.Config is IDesktopItemConfig;
    }

    /// <summary>Whether a widget is held: not moved, not selected, not deleted. Outside edit mode, and not a desktop icon.</summary>
    public static bool Holds(bool editMode, bool isIcon) => !editMode && !isIcon;
}
