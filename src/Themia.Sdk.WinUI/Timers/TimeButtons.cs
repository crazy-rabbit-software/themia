using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21513] The buttons of the time frame, made once for what they look like and updated in place, so a tick never makes one again: a
/// press runs the action shown now. A glyph button is 22 square with a 16 glyph, a word button 22 or 28 high, the switch the family's
/// at its one size.
/// </summary>
internal static class TimeButtons
{
    /// <summary>The room WinUI's ToggleSwitch template keeps over and under its 20 track.</summary>
    private const double SwitchTemplateAbove = 10, SwitchTemplateBelow = 8;

    /// <summary>The element for <paramref name="action"/>, <paramref name="press"/> what it runs.</summary>
    public static FrameworkElement Make(TimeAction action, TimeButtonLook look, Action press)
    {
        if (look == TimeButtonLook.Switch)
        {
            return Switch(action, press);
        }

        if (look == TimeButtonLook.Glyph)
        {
            return CardParts.Square(action.Glyph, action.Name, press);
        }

        var word = ControlsBlock.TextButton(string.Empty, action.Main, press);
        word.MinWidth = 0;
        word.Padding = new Thickness(0);
        return word;
    }

    /// <summary>The family's switch, laid out as its track alone.</summary>
    public static ToggleSwitch Switch(TimeAction action, Action press)
    {
        var toggle = new ToggleSwitch
        {
            IsOn = action.On == true,
            OnContent = string.Empty,
            OffContent = string.Empty,
            MinWidth = 0,
            Width = ControlsRules.SwitchWidth,
            MinHeight = 0,
            Margin = new Thickness(0, -SwitchTemplateAbove, 0, -SwitchTemplateBelow),
            VerticalAlignment = VerticalAlignment.Center,
            AllowFocusOnInteraction = false,
            IsTabStop = false,
            Tag = action.On == true,
        };
        toggle.Toggled += (_, _) =>
        {
            // Its tag is the state told: only a person's toggle differs from it.
            if (toggle.IsOn != (toggle.Tag is true))
            {
                press();
            }
        };
        return toggle;
    }

    /// <summary>What <paramref name="action"/> says now, on the element made for its look.</summary>
    public static void Tell(FrameworkElement element, TimeAction action, TimeButtonLook look)
    {
        switch (element)
        {
            case ToggleSwitch toggle:
                toggle.Tag = action.On == true;
                toggle.IsEnabled = action.Enabled;
                if (toggle.IsOn != (action.On == true))
                {
                    toggle.IsOn = action.On == true;
                }

                break;

            case Button { Content: FontIcon icon } button:
                button.IsEnabled = action.Enabled;
                icon.Glyph = action.Glyph;
                if (action.Main && action.Enabled)
                {
                    icon.Foreground = Family.Brush(ColourRole.Accent);
                }
                else
                {
                    icon.ClearValue(IconElement.ForegroundProperty);
                }

                break;

            case Button { Content: TextBlock text } button:
                button.IsEnabled = action.Enabled;
                text.Text = look == TimeButtonLook.LongWord ? action.LongWord ?? action.Word ?? action.Name : action.Word ?? action.Name;
                break;
        }

        ToolTipService.SetToolTip(element, action.Name);
        AutomationProperties.SetName(element, action.Name);
    }
}
