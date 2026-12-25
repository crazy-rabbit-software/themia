using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21005] A card whose parts stand where a pure rule says, in whole DIPs: <see cref="Lay"/> asks the rule for the card's size and gives each
/// part it shows its box (<see cref="Put"/>); a part given none is not drawn. No part's own wish moves another, so a pass never asks for the next.
/// </summary>
public abstract partial class PlacedPanel : Panel
{
    private readonly Dictionary<UIElement, GraphBox> _boxes = [];
    private readonly HashSet<UIElement> _parts = [];
    private (double Width, double Height, TypeLook Type, double TextScale)? _laid;

    protected PlacedPanel()
    {
        // Its empty room takes the pointer too: the wheel and the click on a card are the card's anywhere.
        Background = Family.Brush(Themia.Sdk.Kit.ColourRole.Clear);

        // [S-23521] A graph among its parts is drawn as the switch says.
        GlideLayer.Follow(this, Again);
    }

    /// <summary>Lay the parts in a card of this size: runs in the measure pass, on a new size, a new type or text size and after <see cref="Again"/>, never for a pass that only measures again.</summary>
    protected abstract void Lay(double width, double height);

    /// <summary>What it shows changed: lay it again. The one way to say so: invalidating the measure itself lays nothing (<c>PlacedPanelGuardTests</c>).</summary>
    protected void Again()
    {
        _laid = null;
        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>Stand <paramref name="part"/> in <paramref name="box"/>, from the card's top left; an empty box leaves it out. The first call makes it the card's.</summary>
    protected void Put(UIElement part, GraphBox box)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (!(box.Width > 0) || !(box.Height > 0))
        {
            return;
        }

        if (_parts.Add(part))
        {
            Children.Add(part);
        }

        _boxes[part] = box;
    }

    /// <summary>[S-23701] What stands in for a part now (an inline box for its words): it takes the part's room, the part is not drawn, and nothing else is laid anew.</summary>
    private (UIElement Part, UIElement Stand)? _seat;

    /// <summary>[S-23701] <paramref name="stand"/>, a child already, takes the place of <paramref name="part"/>; null gives it back (<see cref="WordsPlace"/>).</summary>
    internal void Seat(UIElement part, UIElement? stand)
    {
        _seat = stand is null ? null : (part, stand);
        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>[S-23701] The room an input standing in for <paramref name="part"/> takes: its own box, or more of its line where nothing else stands.</summary>
    protected virtual GraphBox Room(UIElement part, GraphBox box) => box;

    /// <summary>Whether <paramref name="part"/> is drawn now.</summary>
    protected bool Shows(UIElement part) => _boxes.ContainsKey(part);

    protected sealed override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0;
        var asked = (width, height, FamilyLook.Type, FamilyType.TextScale);
        if (_laid != asked)
        {
            // Writing in a part asks for another pass: one that finds nothing new writes nothing, so it is the last.
            _laid = asked;
            _boxes.Clear();
            if (width > 0 && height > 0)
            {
                Lay(width, height);
            }
        }

        foreach (var part in _parts)
        {
            var shown = _boxes.TryGetValue(part, out var box);
            if (_seat is { } seat && seat.Part == part)
            {
                // The words stay away while the input stands for them; where the part has no place now, neither is drawn.
                seat.Stand.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
                var room = shown ? Room(part, box) : default;
                seat.Stand.Measure(new Size(room.Width, room.Height));
                shown = false;
            }

            var visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (part.Visibility != visibility)
            {
                part.Visibility = visibility;
            }

            if (shown)
            {
                part.Measure(new Size(box.Width, box.Height));
            }
        }

        return new Size(width, height);
    }

    protected sealed override Size ArrangeOverride(Size finalSize)
    {
        var scale = XamlRoot?.RasterizationScale ?? 1;
        foreach (var (part, own) in _boxes)
        {
            var stand = _seat is { } seat && seat.Part == part ? seat.Stand : null;
            var box = stand is null ? own : Room(part, own);

            // A text's edges are its box's: at the end of a line the end is held, so it never passes the inset by the layout's rounding.
            var (x, width) = part is TextBlock text ? CardPixels.On(box.X, box.Width, scale, (stand is TextBox typed ? typed.TextAlignment : text.TextAlignment) == TextAlignment.Right) : (box.X, box.Width);
            (stand ?? part).Arrange(new Rect(x, box.Y, width, box.Height));
        }

        return finalSize;
    }
}
