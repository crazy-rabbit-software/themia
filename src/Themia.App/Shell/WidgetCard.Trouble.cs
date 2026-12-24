using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-22531] The ground of a trouble on a Transparent card: while a message in it says one, a plate of the caution colour's own ground lies under the
/// whole card with a card's corners, as under a figure that warns ([S-20969]), and the view stands on it as on a card, its padding kept.
/// </summary>
internal sealed partial class WidgetCard : IGroundsMessage
{
    private readonly HashSet<MessageView> _troubles = [];
    private Border? _plate;

    /// <summary>Whether the view has no ground: the card draws none and no plate stands in for it.</summary>
    private bool Bare => _bare && _troubles.Count == 0;

    void IGroundsMessage.Trouble(MessageView message, bool shown)
    {
        var was = _troubles.Count > 0;
        if (shown ? _troubles.Add(message) : _troubles.Remove(message))
        {
            if (was != _troubles.Count > 0)
            {
                // Told from inside the view's own change: its edges are laid after it.
                DispatcherQueue.TryEnqueue(ApplyEdges);
            }
        }
    }

    /// <summary>The plate shown or not, as the edges are laid.</summary>
    private void ApplyPlate()
    {
        var shown = _bare && _troubles.Count > 0;
        if (_plate is null)
        {
            if (!shown || Children.IndexOf(_surface) is not (>= 0 and var under))
            {
                return;
            }

            _plate = new Border { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius), IsHitTestVisible = false };
            Children.Insert(under, _plate);
        }

        _plate.Background = Family.Brush(ColourRole.CautionGround);
        _plate.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
    }
}
