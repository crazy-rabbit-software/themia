using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-15745] A whole card that opens what it is about on a click (<see cref="IWidgetOpens"/>: a meter's Task Manager, a
/// drive's root in Explorer) lights as that one item: the item layer's hover fill over the card's whole box under the
/// pointer, its pressed fill pressed (WR-13, owner 2026-11-19: "when hovering over a widget it also does not show the hover
/// effect"; WR-12: only the fill changes), through <see cref="LinkLook.Opens"/>; registered for the renders' <c>--hover</c>
/// and <c>--pressed</c> (<see cref="PointerPreview"/>). It lights only while <c>lights</c> says the card opens something
/// now and is not in edit mode (where the press selects it). The events of a row's hover, the pointer's moves, and the press seen even when a
/// part took it. [S-20520] In a card taller than its item only the item is lit, and only the pointer on it lights it
/// (<see cref="CardItem"/>). [S-18721] A view whose own picture covers the card's light (now playing's Full art) hands in where the light
/// is painted instead (<c>paint</c>: the picture base's foot item, <c>PictureView.LightItem</c>).
/// </summary>
public sealed class OpensLight
{
    private readonly FrameworkElement _view;
    private readonly Func<bool> _lights;
    private readonly Action<ItemState> _paint;
    private readonly PointerEventHandler _pressed;
    private readonly PointerEventHandler _released;
    private bool _attached;
    private bool _pointed;
    private ItemState _shown = ItemState.Rest;

    /// <param name="view">The view, the card's whole content.</param>
    /// <param name="lights">Whether a click on the card opens something now (and the card is not in edit mode).</param>
    /// <param name="paint">Where the light is painted; null: the card's whole box (<see cref="LinkLook.Opens"/>).</param>
    public OpensLight(FrameworkElement view, Func<bool> lights, Action<ItemState>? paint = null)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _lights = lights ?? throw new ArgumentNullException(nameof(lights));
        _paint = paint ?? (state => LinkLook.Opens(view, state));

        // [S-15754] The whole view is the item: a panel with no fill took the pointer only over its parts (a centred block),
        // so a card larger than its block lit nowhere else (WR-3, WR-13).
        if (view is Microsoft.UI.Xaml.Controls.Panel { Background: null } panel)
        {
            panel.Background = Themia.Sdk.WinUI.Kit.Family.Brush(Themia.Sdk.Kit.ColourRole.Clear);
        }
        _pressed = (_, args) =>
        {
            if (CardItem.Holds(_view, args))
            {
                Paint(ItemState.Pressed);
            }
        };
        _released = (_, _) => Paint(_pointed ? ItemState.Hover : ItemState.Rest);
    }

    /// <summary>Follow the pointer (the view's Attach).</summary>
    public void Attach()
    {
        if (_attached)
        {
            return;
        }

        _attached = true;
        _view.PointerEntered += OnPointed;
        _view.PointerMoved += OnPointed;
        _view.PointerExited += OnGone;
        _view.PointerCaptureLost += OnGone;
        _view.PointerCanceled += OnGone;
        _view.AddHandler(UIElement.PointerPressedEvent, _pressed, handledEventsToo: true);
        _view.AddHandler(UIElement.PointerReleasedEvent, _released, handledEventsToo: true);
        PointerPreview.Register(_view, pressed => Paint(pressed ? ItemState.Pressed : ItemState.Hover), at => CardItem.Holds(_view, at));
    }

    /// <summary>Let go of the pointer and of the light (the view's Detach).</summary>
    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        _view.PointerEntered -= OnPointed;
        _view.PointerMoved -= OnPointed;
        _view.PointerExited -= OnGone;
        _view.PointerCaptureLost -= OnGone;
        _view.PointerCanceled -= OnGone;
        _view.RemoveHandler(UIElement.PointerPressedEvent, _pressed);
        _view.RemoveHandler(UIElement.PointerReleasedEvent, _released);
        PointerPreview.Forget(_view);
        _pointed = false;
        Paint(ItemState.Rest);
    }

    /// <summary>The pointer came onto the item, or left it for the room under it.</summary>
    private void OnPointed(object sender, PointerRoutedEventArgs args)
    {
        var on = CardItem.Holds(_view, args);
        if (on != _pointed)
        {
            _pointed = on;
            Paint(on ? ItemState.Hover : ItemState.Rest);
        }
    }

    private void OnGone(object sender, PointerRoutedEventArgs args)
    {
        _pointed = false;
        Paint(ItemState.Rest);
    }

    private void Paint(ItemState state)
    {
        // A card that opens nothing now (or in edit mode) stays as it is; a light it showed is let go.
        var wanted = state == ItemState.Rest || _lights() ? state : ItemState.Rest;
        if (wanted == _shown && wanted == ItemState.Rest)
        {
            return;
        }

        _shown = wanted;
        _paint(wanted);
    }
}
