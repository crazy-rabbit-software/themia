#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Themia.App.Shell.Gallery;

/// <summary>Debug only: a render or a check presses a button by its tag ("header#copy", "page:Views"), its own click as a user's.</summary>
internal static class PressByTag
{
    /// <summary>Whether a button of that tag stands under <paramref name="root"/>, shown and enabled, and was pressed.</summary>
    public static bool Press(DependencyObject root, string tag)
    {
        if (Find(root, tag) is not { IsEnabled: true, Visibility: Visibility.Visible } button)
        {
            return false;
        }

        ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
        return true;
    }

    /// <summary>The first button of that tag under <paramref name="from"/>; null for none.</summary>
    public static Button? Find(DependencyObject from, string tag)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
        {
            var child = VisualTreeHelper.GetChild(from, i);
            if (child is Button { Tag: string own } button && own == tag)
            {
                return button;
            }

            if (Find(child, tag) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
