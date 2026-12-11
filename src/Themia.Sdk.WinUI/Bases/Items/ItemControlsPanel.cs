using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18690] [S-18691] The controls part drawn (WR-59, WR-63): a line of the controls a face shows, 4 apart. In the row item's
/// slot the primary is a text button in the accent at the row's button size (WR-67: every row as the focus session's); every
/// other control there is an icon square of that button's height (WR-70: one size); every control inline in the thin row, at the
/// tile's top right and under the gauge's name is a 22 icon square, the primary's in the accent. A switch is the family's switch wherever it stands. Built once for a shape (how
/// many, which are switches) and updated in place on every reading, so a tick never makes a button again; a press runs the
/// control the face shows now. Greyed while it does nothing (WR-12); its name its tooltip and accessible name.
/// </summary>
public sealed partial class ItemControlsPanel : StackPanel
{
    private IReadOnlyList<ItemControl> _shown = [];
    private string _shape = string.Empty;
    private readonly HashSet<ToggleSwitch> _setting = [];

    /// <summary>[S-17150] The room WinUI's ToggleSwitch template keeps over and under its 20 track (as the tile block's).</summary>
    private const double SwitchTemplateAbove = 10, SwitchTemplateBelow = 8;

    public ItemControlsPanel()
    {
        Orientation = Orientation.Horizontal;
        Spacing = ItemControls.Gap;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
    }

    /// <summary>The controls it draws now.</summary>
    public IReadOnlyList<ItemControl> Shown => _shown;

    /// <summary>Draw <paramref name="shown"/> as <paramref name="place"/> draws them.</summary>
    public void Show(IReadOnlyList<ItemControl> shown, ControlsPlace place)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var shape = $"{place}:{string.Concat(shown.Select(c => c.IsSwitch ? 's' : 'b'))}";
        _shown = shown;
        if (shape != _shape)
        {
            _shape = shape;
            _setting.Clear();
            Children.Clear();
            for (var i = 0; i < shown.Count; i++)
            {
                Children.Add(Make(i, shown[i], place));
            }
        }

        for (var i = 0; i < shown.Count && i < Children.Count; i++)
        {
            Update(Children[i], shown[i]);
        }

        Visibility = shown.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Whether the control at <paramref name="index"/> is drawn as words: the primary in the row's slot.</summary>
    private static bool Worded(int index, ControlsPlace place) => index == 0 && place == ControlsPlace.Slot;

    private FrameworkElement Make(int index, ItemControl control, ControlsPlace place)
    {
        if (control.IsSwitch)
        {
            var toggle = new ToggleSwitch
            {
                IsOn = control.On == true,
                OnContent = string.Empty,
                OffContent = string.Empty,
                MinWidth = 0,
                Width = ControlsRules.SwitchWidth,
                MinHeight = 0,

                // [S-18690] Laid out as its 20 track alone, as the tile block's ([S-17150]): the template stands 10 over and 8
                // under it, which a thin row or the tile's band would otherwise clip.
                Margin = new Thickness(0, -SwitchTemplateAbove, 0, -SwitchTemplateBelow),
                VerticalAlignment = VerticalAlignment.Center,
                AllowFocusOnInteraction = false,
                IsTabStop = false,
            };
            toggle.Toggled += (_, _) =>
            {
                if (!_setting.Contains(toggle))
                {
                    Run(index);
                }
            };
            return toggle;
        }

        if (Worded(index, place))
        {
            // At the row's button size, as an item's action button.
            var button = ControlsBlock.TextButton(control.Name, main: true, () => Run(index));
            var size = ItemLayout.ActionButton(ItemStyle.List);
            button.Height = size.Height;
            button.Padding = new Thickness(size.Padding, 0, size.Padding, 0);
            button.FontSize = size.Type.FontSize;
            if (button.Content is TextBlock words)
            {
                Family.Step(words, size.Type);
            }

            return button;
        }

        var square = ControlsBlock.IconButton(control.Glyph, control.Name, () => Run(index), main: index == 0);

        // [S-18691] WR-70: in the row's slot a square is as tall as the text button beside it.
        var side = place == ControlsPlace.Slot ? ItemControls.SlotSquare : ItemControls.Square;
        square.Width = side;
        square.Height = side;
        return square;
    }

    private void Update(UIElement element, ItemControl control)
    {
        switch (element)
        {
            case ToggleSwitch toggle:
                toggle.IsEnabled = control.Enabled;
                ToolTipService.SetToolTip(toggle, control.Name);
                AutomationProperties.SetName(toggle, control.Name);
                if (toggle.IsOn != (control.On == true))
                {
                    _setting.Add(toggle);
                    try
                    {
                        toggle.IsOn = control.On == true;
                    }
                    finally
                    {
                        _setting.Remove(toggle);
                    }
                }

                break;

            case Button { Content: TextBlock } button:
                button.IsEnabled = control.Enabled;
                ControlsBlock.Relabel(button, control.Name);
                break;

            case Button button:
                button.IsEnabled = control.Enabled;
                if (button.Content is FontIcon icon && icon.Glyph != control.Glyph)
                {
                    icon.Glyph = control.Glyph;
                }

                ToolTipService.SetToolTip(button, control.Name);
                AutomationProperties.SetName(button, control.Name);
                break;
        }
    }

    private void Run(int index)
    {
        if (index < _shown.Count && _shown[index].Enabled)
        {
            _shown[index].Run();
        }
    }

    /// <summary>
    /// [S-18694] Every control as a line of the card's menu (one list feeds the face and the menu): a switch's line its name,
    /// which says what a press does. A control that does nothing now is left out (the menu has no greyed line of a view's).
    /// </summary>
    public static IReadOnlyList<WidgetAction> Actions(IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        return [.. controls.Where(c => c.Enabled).Select(c => new WidgetAction(c.Glyph, c.Name, c.Run))];
    }
}
