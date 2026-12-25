using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-23846] Every tap on a control counts. WinUI raises DoubleTapped in place of Tapped for the second of two quick taps, so a
/// control that hears Tapped alone (Windows' own toggle switch among them) misses every other quick click. A control that acts
/// on a tap is hooked here, never on Tapped by itself; a Button's Click has no such gap.
/// </summary>
public static class Taps
{
    /// <summary>Run <paramref name="tapped"/> for each tap on <paramref name="element"/>, the second of two quick ones too; true takes it (no parent acts on it).</summary>
    public static void Each(UIElement element, Func<bool> tapped)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(tapped);
        element.Tapped += (_, args) => args.Handled |= tapped();
        element.DoubleTapped += (_, args) => args.Handled |= tapped();
    }

    /// <summary>
    /// Windows' toggle switch, turned by every tap. Its own code turns it on a tap and at the end of a drag of its knob; the
    /// second of two quick taps does neither, so where a press left it as it was, that tap turns it.
    /// </summary>
    public static ToggleSwitch Each(ToggleSwitch toggle)
    {
        ArgumentNullException.ThrowIfNull(toggle);
        var before = toggle.IsOn;

        // Handled ones too: the switch's own thumb takes the press.
        toggle.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => before = toggle.IsOn), handledEventsToo: true);
        toggle.DoubleTapped += (_, args) =>
        {
            args.Handled = true;
            if (toggle.IsEnabled && toggle.IsOn == before)
            {
                toggle.IsOn = !toggle.IsOn;
            }
        };
        return toggle;
    }
}
