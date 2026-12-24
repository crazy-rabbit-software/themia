using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20219] The card, as an item that stands on a ground of its own (<see cref="IWidgetGrounds"/>) asks for the corners the card paints
/// that ground with: the item's fill takes them, so no square stands past a round corner.
/// </summary>
public interface IGroundCorners
{
    /// <summary>The radius of the card's grounds, in the view's DIPs.</summary>
    double GroundRadius { get; }

    /// <summary>The corners of the grounds of the card <paramref name="item"/> stands in; square outside a card.</summary>
    static CornerRadius Of(DependencyObject item)
    {
        for (var node = item; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is IGroundCorners card)
            {
                return new CornerRadius(card.GroundRadius);
            }
        }

        return default;
    }
}
