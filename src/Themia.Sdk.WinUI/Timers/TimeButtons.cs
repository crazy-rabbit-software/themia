using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21513] The buttons of the timers, made once for what they look like and updated in place, so a tick never makes one again: a press runs the
/// action shown now. The main one is the accent's, the others are their glyphs alone at rest; the switch is the family's at its one size.
/// </summary>
internal static class TimeButtons
{
    /// <summary>The room WinUI's ToggleSwitch template keeps over and under its 20 track.</summary>
    private const double SwitchTemplateAbove = 10, SwitchTemplateBelow = 8;

    /// <summary>The element for <paramref name="action"/>, <paramref name="press"/> what it runs; an answer's keeps its fill.</summary>
    public static FrameworkElement Make(TimeAction action, bool answer, Action press)
    {
        if (action.On is not null)
        {
            return Switch(action, press);
        }

        var button = ControlsBlock.IconButton(action.Glyph, action.Name, press, action.Main);
        if (!action.Main && !answer)
        {
            button.BorderThickness = new Thickness(0);
            foreach (var state in new[] { string.Empty, "Disabled" })
            {
                button.Resources["ButtonBackground" + state] = Family.Brush(ColourRole.Clear);
            }
        }

        return button;
    }

    /// <summary>
    /// [S-23301] The controls a title bar holds at its end, each running <paramref name="press"/> with its place: the family's switch, else the title
    /// bars' own buttons (<see cref="ToolLine.Button"/>, as a list's tools). They keep their place before the name does.
    /// </summary>
    public static FrameworkElement InBar(IReadOnlyList<TimeAction> actions, Action<int> press)
    {
        var action = actions[0];
        if (action.On is null)
        {
            var parts = new LineParts { NameGivesWayFirst = true };
            for (var i = 0; i < actions.Count; i++)
            {
                var at = i;
                parts.Add(LinePartKind.Button, ToolLine.Button(actions[i].Glyph, actions[i].Name, () => press(at)));
            }

            return parts;
        }

        // A click beside the knob is the switch's all the same, never the bar's own.
        var held = new Border
        {
            Child = Switch(action, () => press(0)),
            Height = TimeFrameLayout.SwitchHeight,
            Margin = new Thickness(FamilySpace.S2, 0, 0, 0),
            Background = Family.Brush(ColourRole.Clear),
        };
        held.Tapped += (_, e) => e.Handled = true;
        held.DoubleTapped += (_, e) => e.Handled = true;
        return held;
    }

    /// <summary>What <paramref name="actions"/> say now, on the title bar's controls made for them.</summary>
    public static void TellInBar(FrameworkElement control, IReadOnlyList<TimeAction> actions)
    {
        switch (control)
        {
            case Border { Child: ToggleSwitch toggle }:
                Turn(toggle, actions[0]);
                Name(toggle, actions[0].Name);
                break;
            case LineParts parts:
                foreach (var (part, action) in parts.Children.Zip(actions))
                {
                    if (part is not Border { Child: FontIcon icon } button)
                    {
                        continue;
                    }

                    if (icon.Glyph != action.Glyph)
                    {
                        icon.Glyph = action.Glyph;
                    }

                    ToolLine.SetEnabled(button, action.Enabled, ColourRole.TextSecondary);
                    Name(button, action.Name);
                }

                break;
        }
    }

    /// <summary>The family's switch, laid out as its track alone.</summary>
    private static ToggleSwitch Switch(TimeAction action, Action press)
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
        return Taps.Each(toggle);
    }

    /// <summary>What <paramref name="action"/> says now, on the element made for it, in <paramref name="spot"/>.</summary>
    public static void Tell(FrameworkElement element, TimeAction action, TimeSpot spot)
    {
        ArgumentNullException.ThrowIfNull(spot);
        switch (element)
        {
            case ToggleSwitch toggle:
                Turn(toggle, action);
                break;

            case Button button:
                (button.Width, button.Height, button.IsEnabled) = (spot.Box.Width, spot.Box.Height, action.Enabled);
                if (spot.Slot == TimeSlot.Answer)
                {
                    // An answer is as round as the bar it stands in for.
                    button.CornerRadius = new CornerRadius(TimeFrameLayout.AnswerCorner(spot.Box.Height));
                }

                Dress(button, action.Glyph, spot.Word);
                break;
        }

        Name(element, action.Name);
    }

    private static void Turn(ToggleSwitch toggle, TimeAction action)
    {
        toggle.Tag = action.On == true;
        toggle.IsEnabled = action.Enabled;
        if (toggle.IsOn != (action.On == true))
        {
            toggle.IsOn = action.On == true;
        }
    }

    private static void Name(FrameworkElement element, string name)
    {
        if (AutomationProperties.GetName(element) != name)
        {
            ToolTipService.SetToolTip(element, name);
            AutomationProperties.SetName(element, name);
        }
    }

    private static void Dress(Button button, string glyph, string word)
    {
        switch (button.Content)
        {
            case FontIcon icon when word.Length == 0:
                if (icon.Glyph != glyph)
                {
                    icon.Glyph = glyph;
                }

                break;
            case TextBlock text when word.Length > 0:
                text.Text = word;
                break;
            default:
                button.Content = word.Length > 0
                    ? new TextBlock { Text = word, FontSize = FamilyType.BodySize, TextWrapping = TextWrapping.NoWrap }
                    : UiLanguage.Mirrored(new FontIcon { Glyph = glyph, FontSize = FamilyShape.Icon, Width = FamilyShape.Icon, Height = FamilyShape.Icon });
                break;
        }
    }
}
