using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Links;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24533] A whole card that is one thing (a drive's card, today's date): the pointer on the parts it is told about
/// (<see cref="Publishes"/>) points at its <see cref="Ties"/>. Under the pointer the card itself has the item layer's hover fill ([S-11962]); what
/// another widget points at changes nothing on it. A card that is nothing takes no part. What it shows is
/// <see cref="LinkCardState"/>'s; painted only when that changes, never rebuilt.
/// </summary>
public sealed class LinkCard
{
    private readonly FrameworkElement _card;
    private readonly LinkCardState _state;
    private readonly bool _fills;
    private readonly List<UIElement> _parts = [];
    private LinkLight _shown;

    /// <param name="links">The widget's place on the links.</param>
    /// <param name="card">The view, as a whole card.</param>
    /// <param name="fills">Whether the pointer on the card fills it; not where the card lights for what a click on it opens (<see cref="OpensLight"/>) or does nothing on one.</param>
    public LinkCard(WidgetLinks links, FrameworkElement card, bool fills)
    {
        ArgumentNullException.ThrowIfNull(links);
        (_card, _fills, _state) = (card, fills, new LinkCardState(links.Point));
    }

    /// <summary>What the card is now (its drive), and belongs to; none: nothing.</summary>
    public void Is(params IEnumerable<LinkTie?> ties)
    {
        _state.Ties = LinkTie.All(ties);
        Light();
    }

    /// <summary>The pointer on <paramref name="part"/> (the card, its header, its path) publishes the card's thing.</summary>
    public void Publishes(UIElement part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (_parts.Contains(part))
        {
            return;
        }

        _parts.Add(part);
        part.PointerEntered += OnPointed;
        part.PointerMoved += OnPointed;
        part.PointerExited += OnLeft;
        part.PointerCanceled += OnLeft;
        part.PointerCaptureLost += OnLeft;
        LinkProbe.Wired?.Invoke(part, () => Point(part, on: true), () => Point(part, on: false));
    }

    /// <summary>Let go of every part's pointer (Detach) and of the hover this card set.</summary>
    public void Release()
    {
        foreach (var part in _parts)
        {
            part.PointerEntered -= OnPointed;
            part.PointerMoved -= OnPointed;
            part.PointerExited -= OnLeft;
            part.PointerCanceled -= OnLeft;
            part.PointerCaptureLost -= OnLeft;
            LinkProbe.Unwired?.Invoke(part);
        }

        _parts.Clear();
        _state.Leave();
        Light();
    }

    /// <summary>The pointer is on a part; [S-20520] on the card itself it is on its thing only over its item.</summary>
    private void OnPointed(object sender, PointerRoutedEventArgs args)
        => Point((UIElement)sender, !ReferenceEquals(sender, _card) || CardItem.Holds(_card, args));

    private void OnLeft(object sender, PointerRoutedEventArgs args) => Point((UIElement)sender, on: false);

    private void Point(UIElement part, bool on)
    {
        if (on == _state.Pointing)
        {
            return;
        }

        if (on)
        {
            _state.Enter(wholeCard: ReferenceEquals(part, _card));
        }
        else
        {
            _state.Leave();
        }

        Light();
    }

    private void Light()
    {
        var light = _state.Light;
        light = light == LinkLight.Pointed && !_fills ? LinkLight.None : light;
        if (light == _shown)
        {
            return;
        }

        _shown = light;
        LinkLook.Card(_card, light);
    }
}
