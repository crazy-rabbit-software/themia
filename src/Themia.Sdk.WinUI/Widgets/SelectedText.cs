using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Sdk.Items;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24590] Text selected in a widget stays marked as long as the user is at it: while the text has the focus, and while a menu opened from it
/// has. Windows' own box draws no selection without the focus, so a menu over it (which takes the focus for its keys) made what it acts on vanish.
/// Once the focus is anywhere else nothing stays marked on the desktop.
/// </summary>
public static class SelectedText
{
    public static void KeepShown(RichEditBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.GotFocus += static (sender, _) =>
        {
            var text = (RichEditBox)sender;
            text.SelectionHighlightColorWhenNotFocused = text.SelectionHighlightColor;
        };
        box.LostFocus += static (sender, _) =>
        {
            var text = (RichEditBox)sender;
            if (!MenuHasFocus(text))
            {
                text.SelectionHighlightColorWhenNotFocused = null;
            }
        };
    }

    /// <summary>Whether the focus <paramref name="text"/> lost went into a popup (a menu) of its window.</summary>
    public static bool MenuHasFocus(UIElement text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.XamlRoot is not { } root || FocusManager.GetFocusedElement(root) is not DependencyObject focused)
        {
            return false;
        }

        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root))
        {
            for (var node = focused; node is not null; node = VisualTreeHelper.GetParent(node))
            {
                if (ReferenceEquals(node, popup.Child))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The work area of the display <paramref name="near"/> is on, in the root's own DIPs; the root's own box where it is on none.</summary>
    public static GraphBox Room(XamlRoot root, Rect near)
    {
        try
        {
            var convert = root.CoordinateConverter;
            if (DisplayArea.GetFromRect(convert.ConvertLocalToScreen(near), DisplayAreaFallback.None) is { } display)
            {
                var room = convert.ConvertScreenToLocal(display.WorkArea);
                return new GraphBox(room.X, room.Y, room.Width, room.Height);
            }
        }
        catch (Exception ex)
        {
            Log.Warn("selected-text", "the display of the selection could not be read; its bar and menu stay inside the window", ex);
        }

        return new GraphBox(0, 0, root.Size.Width, root.Size.Height);
    }
}
