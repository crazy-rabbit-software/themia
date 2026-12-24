using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Items;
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
    private readonly HashSet<MessageView> _messages = [];
    private bool _troubled;
    private Border? _plate;

    /// <summary>Whether the view has no ground: the card draws none and no plate stands in for it.</summary>
    private bool Bare => _bare && !_troubled;

    void IGroundsMessage.Stands(MessageView message, bool shown)
    {
        _ = shown ? _messages.Add(message) : _messages.Remove(message);
        var troubled = _messages.Any(m => m.State is { Kind: StatusKind.Problem });
        if (troubled != _troubled)
        {
            _troubled = troubled;

            // Told from inside the view's own change: its edges are laid after it.
            DispatcherQueue.TryEnqueue(ApplyEdges);
        }
    }

    /// <summary>[S-22526] A click on a card whose message has an action and no room for its button is that button's; false: there is none.</summary>
    private bool RunMessage()
    {
        if (_messages.Select(m => m.CardAction).FirstOrDefault(a => a is not null) is not { } run)
        {
            return false;
        }

        run();
        return true;
    }

    /// <summary>The plate shown or not, as the edges are laid.</summary>
    private void ApplyPlate()
    {
        var shown = _bare && _troubled;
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
