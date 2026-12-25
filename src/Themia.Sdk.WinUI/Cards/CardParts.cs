using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>[S-21006] The small parts the controls' cards share.</summary>
public static class CardParts
{
    /// <summary>A button with another glyph and name (a mute that is on now); the pointer stays on it.</summary>
    public static void Look(Button button, string glyph, string name)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (button.Content is FontIcon icon && icon.Glyph != glyph)
        {
            icon.Glyph = glyph;
        }

        if (AutomationProperties.GetName(button) != name)
        {
            AutomationProperties.SetName(button, name);
            ToolTipService.SetToolTip(button, name);
        }
    }
}
