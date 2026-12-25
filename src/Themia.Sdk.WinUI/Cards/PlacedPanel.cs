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
        foreach (var (part, box) in _boxes)
        {
            // A text's edges are its box's: at the end of a line the end is held, so it never passes the inset by the layout's rounding.
            var (x, width) = part is TextBlock text ? CardPixels.On(box.X, box.Width, scale, text.TextAlignment == TextAlignment.Right) : (box.X, box.Width);
            part.Arrange(new Rect(x, box.Y, width, box.Height));
        }

        return finalSize;
    }
}
