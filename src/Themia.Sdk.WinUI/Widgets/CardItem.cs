using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Items;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20520] Where the one item of a card stands (WR-13: "Hover lights exactly the item under the pointer, edge to edge"). A
/// card may be taller than its item (WR-153, [S-20191]); the room under it is the card's, not the item's. The one answer to
/// how far down the card is its item, read by everything that lights it (<see cref="OpensLight"/>, <see cref="LinkCard{T}"/>,
/// the card's own fill) or acts on a click on it (the card's open, a toggle's press). Read from the item list as it is laid
/// now (the one whose card lights for it, <see cref="ItemList.LightsItems"/> off), so no view says it; a face that is no such
/// item (a gauge, a graph to the card's foot, a message, a picture, a list whose items light themselves) is the whole card.
/// </summary>
public static class CardItem
{
    /// <summary>The item's foot in <paramref name="view"/>, in the DIPs of <paramref name="within"/> (the view's own by default); null: the whole card.</summary>
    public static double? Foot(FrameworkElement view, UIElement? within = null)
    {
        ArgumentNullException.ThrowIfNull(view);

        // Not in a card yet: nothing is laid, and no two elements share a root to measure over.
        return view.IsLoaded && Find(view) is { CardFoot: { } foot } list
            ? list.TransformToVisual(within ?? view).TransformPoint(new Point(0, foot)).Y
            : null;
    }

    /// <summary>Whether <paramref name="at"/> (in <paramref name="view"/>'s DIPs) is on the item of its card.</summary>
    public static bool Holds(FrameworkElement view, Point at) => ItemPointer.On(at.Y, Foot(view));

    /// <summary>Whether the pointer of <paramref name="args"/> is on the item of <paramref name="view"/>'s card.</summary>
    public static bool Holds(FrameworkElement view, PointerRoutedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return Holds(view, args.GetCurrentPoint(view).Position);
    }

    /// <summary>The list shown under <paramref name="node"/>; none under a face with a graph, which reaches the card's foot.</summary>
    private static ItemList? Find(DependencyObject node)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var found = VisualTreeHelper.GetChild(node, i) switch
            {
                UIElement { Visibility: Visibility.Collapsed } or ItemGraphFace => null,
                ItemList list => list,
                DependencyObject child and (Panel or Border) => Find(child),
                _ => null,
            };
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }
}
