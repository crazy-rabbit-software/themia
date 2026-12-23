using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Picture;

/// <summary>[S-21341] One button of a plate; <paramref name="Main"/>: the one a narrow card keeps.</summary>
public sealed record PlateButton(string Glyph, string Name, Action Run, bool Main = false);

/// <summary>
/// [S-21341] The buttons over a picture: line buttons on one small plate in the card's own colour, at the picture's lower end corner, there while the
/// pointer is over the card (<see cref="Over"/>) or the card has the keyboard focus, and only then. How many stand is <see cref="PicturePlates"/>'s.
/// </summary>
public sealed partial class PicturePlate : Grid
{
    // [S-1113] A transport reads left to right in every language.
    private readonly StackPanel _row = new() { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
    private readonly FrameworkElement _over;
    private IReadOnlyList<PlateButton> _buttons = [];
    private bool _pointer;
    private bool _focus;
    private bool _revealed;

    /// <summary>A plate over <paramref name="over"/>, the card whose pointer and focus show it; it stands in a panel as large as that card.</summary>
    public PicturePlate(FrameworkElement over)
    {
        ArgumentNullException.ThrowIfNull(over);
        _over = over;
        Children.Add(_row);
        Background = Family.Brush(ColourRole.Scrim);
        CornerRadius = Family.Radius;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        Visibility = Visibility.Collapsed;
        over.PointerEntered += (_, _) => Turn(ref _pointer, true);
        over.PointerExited += OnExited;
        over.PointerCanceled += (_, _) => Turn(ref _pointer, false);
        over.PointerCaptureLost += (_, _) => Turn(ref _pointer, false);
        over.GotFocus += (_, _) => Turn(ref _focus, true);
        over.LostFocus += (_, _) => Turn(ref _focus, false);
        over.SizeChanged += (_, _) => Lay();
    }

    /// <summary>The buttons, in their order; none: no plate.</summary>
    public void Show(IReadOnlyList<PlateButton> buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        _buttons = buttons;
        Lay();
    }

    /// <summary>Show it as under the pointer (a render's picture of it), or let it follow the pointer again.</summary>
    public void Reveal(bool revealed) => Turn(ref _revealed, revealed);

    private void OnExited(object sender, PointerRoutedEventArgs e)
    {
        // Exited bubbles up from every part inside: only leaving the card's own box counts.
        var at = e.GetCurrentPoint(_over).Position;
        if (at.X < 0 || at.Y < 0 || at.X >= _over.ActualWidth || at.Y >= _over.ActualHeight)
        {
            Turn(ref _pointer, false);
        }
    }

    private void Turn(ref bool flag, bool on)
    {
        if (flag != on)
        {
            flag = on;
            Lay();
        }
    }

    private void Lay()
    {
        var (width, height) = (_over.ActualWidth, _over.ActualHeight);
        var holds = _pointer || _focus || _revealed ? PicturePlates.Holds(width, height, _buttons.Count) : 0;
        Visibility = holds > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (holds == 0)
        {
            return;
        }

        var shown = holds == _buttons.Count ? _buttons : [_buttons.FirstOrDefault(b => b.Main) ?? _buttons[0]];
        Margin = new Thickness(0, 0, PicturePlates.Off(width), PicturePlates.Off(height));
        _row.Children.Clear();
        foreach (var button in shown)
        {
            _row.Children.Add(ToolLine.Tool(Family.Glyph(button.Glyph), FamilyShape.LineButton, button.Name, button.Run));
        }
    }
}
