using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Bases.Head;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-20160]..[S-20164] Rolling up, the one mechanism of every kind with a head (owner, 2026-12-22, WR-142: "rolling up fences
/// should be extended to other widgets as well"): a click on the head rolls the widget up or lets it down, a double-click that
/// renames takes its first click back, the pointer over a rolled-up widget opens it while it is there, so does its search, and
/// the card's menu has Roll up and Unroll. All of it only while the widget's option is on (<see cref="HeadConfig.RollUp"/>).
/// Its rules are <see cref="RollUps"/> and <see cref="HeadPeek"/>; the host changes the config, stands the card in its head's rows and glides it
/// (<see cref="IWidgetSurface.RollUp"/>, <see cref="IWidgetSurface.Peek"/>). The kind's <see cref="HeadFrame"/> owns it and tells it of the config.
/// </summary>
internal sealed class HeadRoll
{
    private readonly HeadView _head;
    private readonly HeadFrame _view;
    private readonly FrameworkElement _body;
    private readonly Func<bool>? _held;
    private readonly HeadPeek _peek = new();

    /// <summary>[S-1881] The handlers on the window's root, held: <c>RemoveHandler</c> removes only the delegate object that was added.</summary>
    private readonly PointerEventHandler _rootMoved;
    private readonly PointerEventHandler _rootExited;

    private HeadConfig? _config;
    private IWidgetSurface? _surface;

    /// <summary>The window's root, heard while the widget stands open for now: a fence's icons are drawn over its card, so leaving the card is not leaving it.</summary>
    private UIElement? _watched;

    /// <summary>The left button is down (the widget being moved, an icon dragged from it): nothing closes under it.</summary>
    private bool _pressed;

    /// <summary>How the widget stood before the last click on its head, which a double-click takes back.</summary>
    private (bool Up, bool Peeking)? _before;

    /// <summary>[S-13028] The roll-up last drawn; null before the first.</summary>
    private bool? _shown;

    /// <summary>[S-13028] Rolled up, the card still gliding down to its head: the body stays till it is there.</summary>
    private bool _closing;

    /// <param name="held">What else keeps an open-for-now widget open (a fence: a drag of the desktop's icons).</param>
    public HeadRoll(HeadFrame frame, Func<bool>? held)
    {
        ArgumentNullException.ThrowIfNull(frame);
        (_head, _view, _body, _held) = (frame.Head, frame, frame.Body, held);
        (_rootMoved, _rootExited) = (OnRootMoved, OnRootExited);
        _head.TakesBack = TakeBack;
        _head.BoxChanged += Look;
        _view.SizeChanged += (_, _) => OnSized();
    }

    /// <summary>Whether the body is not drawn: rolled up and at rest.</summary>
    public bool BodyHidden => _body.Visibility == Visibility.Collapsed;

    /// <summary>The body went or came back (a list whose items stand on cards of their own tells its grounds again).</summary>
    public event Action? BodyChanged;

    /// <summary>[S-20164] The card menu's line: Roll up or Unroll, while the option is on.</summary>
    public IReadOnlyList<WidgetAction> Actions => Acts && _config is { } config && RollUps.Rolls(config)
        ? [new(config.RolledUp ? Glyphs.ChevronDown : Glyphs.ChevronUp, (config.RolledUp ? Str.Kit_HeadUnroll : Str.Kit_HeadRollUp).Text(), FromMenu)]
        : [];

    /// <summary>Whether gestures act: on the desktop, outside edit mode, never in a preview.</summary>
    private bool Acts => _surface is { EditMode: false, IsPreview: false, WidgetId: not null };

    /// <summary>The view is on a card: hear its gestures.</summary>
    public void Attach(IWidgetSurface? surface)
    {
        Detach();
        _surface = surface;
        _head.Tapped += OnTapped;
        _view.PointerEntered += OnEntered;
        _view.PointerExited += OnExited;
    }

    /// <summary>
    /// The view leaves its card: before the head's search or rename is closed. [S-20163] A widget it held open is rolled up
    /// again on its config alone (the card is going; the next layout draws it so).
    /// </summary>
    public void Detach()
    {
        _head.Tapped -= OnTapped;
        _view.PointerEntered -= OnEntered;
        _view.PointerExited -= OnExited;
        Watch(false);
        if (_peek.Open && _config is { } config)
        {
            RollUps.Peek(config, open: false);
        }

        _peek.Left();
        (_pressed, _closing, _before, _surface) = (false, false, null, null);
    }

    /// <summary>
    /// The config as it is now: the head and the body follow. [S-13028] Rolled up just now, the body stays while the card's foot
    /// glides up over it, so what it draws is covered rather than gone at once; let down, it is there at once.
    /// </summary>
    public void Show(HeadConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _config = config;
        if (!config.Peeking)
        {
            _peek.Ended();
        }

        var up = RollUps.IsUp(config);
        _closing = up && (_closing || (_shown == false && _surface is { IsPreview: false }));
        _shown = up;
        _head.Rolled = RollUps.Rolls(config) ? up : null;
        ShowBody(!up || _closing);
    }

    private void ShowBody(bool shown)
    {
        var visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (_body.Visibility != visibility)
        {
            _body.Visibility = visibility;
            BodyChanged?.Invoke();
        }
    }

    /// <summary>[S-13028] The card reached its head's height: the rolled-up body goes.</summary>
    private void OnSized()
    {
        if (_closing && _view.AtHead)
        {
            _closing = false;
            ShowBody(false);
        }
    }

    // ---- the gestures -------------------------------------------------------------------------------

    /// <summary>[S-10912] A click on the head rolls the widget up or lets it down; one on a widget open for now keeps it open.</summary>
    private void OnTapped(object sender, TappedRoutedEventArgs e)
    {
        _before = null;

        // [S-20300] A title that is renamed by a double-click never opens what the card opens: the first click would, under it.
        e.Handled |= Acts && _head.Renames is not null;
        if (!Acts || _head.Searching || _head.Renaming || _config is not { } config || !RollUps.Rolls(config))
        {
            return;
        }

        e.Handled = true;
        _before = (config.RolledUp, _peek.Open);
        Roll(!config.RolledUp);
    }

    /// <summary>[S-10910] The click before a rename's double-click rolled nothing for good: the widget as it stood before it.</summary>
    private void TakeBack()
    {
        if (_before is not { } before)
        {
            return;
        }

        _before = null;
        Roll(before.Up);
        if (before.Peeking)
        {
            _peek.Inside = true;
            Look();
        }
    }

    /// <summary>[S-20164] The menu's Roll up ends a search first: a rolled-up widget has nothing found to show.</summary>
    private void FromMenu()
    {
        _head.CloseSearch();
        if (_config is { } config)
        {
            Roll(!config.RolledUp);
        }
    }

    /// <summary>Rolled up by hand it stays so while the pointer is still on it: the pointer opens it when it comes again.</summary>
    private void Roll(bool up)
    {
        if (up)
        {
            _peek.Inside = false;
        }

        _surface?.RollUp(up);
    }

    private void OnEntered(object sender, PointerRoutedEventArgs e)
    {
        _peek.Inside = true;
        Look();
    }

    /// <summary>
    /// [S-20462] The pointer came over the widget or left it holding an icon of the desktop, whose card hears it in the widget's place:
    /// the hover's own rule. [S-20454] It is no drag begun in the widget, so it holds nothing open: not by the button that is down,
    /// nor by the desktop's own word that a drag runs. Carried off, let go or given up are the same here.
    /// </summary>
    public void Hover(bool inside)
    {
        if (inside)
        {
            _peek.CarriedOver();
            Look();
            return;
        }

        _peek.Inside = false;
        Look();
        _peek.CarriedOff();
    }

    /// <summary>[S-10913] The pointer left the card: onto one of a fence's icons, drawn over it, it has not left the widget.</summary>
    private void OnExited(object sender, PointerRoutedEventArgs e) => At(e, _peek.Open && Inside(e));

    private void OnRootMoved(object sender, PointerRoutedEventArgs e) => At(e, Inside(e));

    /// <summary>The pointer left the desktop (another window over it): it is over no widget, whatever its place.</summary>
    private void OnRootExited(object sender, PointerRoutedEventArgs e) => At(e, !ReferenceEquals(e.OriginalSource, _watched) && Inside(e));

    private void At(PointerRoutedEventArgs e, bool inside)
    {
        _pressed = e.GetCurrentPoint(_view).Properties.IsLeftButtonPressed;
        _peek.Inside = inside;
        Look();
    }

    private bool Inside(PointerRoutedEventArgs e)
    {
        var at = e.GetCurrentPoint(_view).Position;
        return at.X >= 0 && at.Y >= 0 && at.X < _view.ActualWidth && at.Y < _view.ActualHeight;
    }

    /// <summary>
    /// [S-20163] Whether the widget stands open for now, by where the pointer is, the head's box and what holds it. Asked at every
    /// event that could end it, so what held it (a rename, a drag) letting go never leaves it open.
    /// </summary>
    private void Look()
    {
        if (_surface is not { } surface || _config is not { } config || !(Acts || _peek.Open))
        {
            return;
        }

        var dragging = _pressed || _held?.Invoke() == true;
        if (_peek.Step(RollUps.Rolls(config) && config.RolledUp, config.HoverPeek, _head.Searching, _head.Renaming, dragging) is { } open)
        {
            surface.Peek(open);
        }

        Watch(_peek.Open);
    }

    /// <summary>[S-10913] Hear the window's root (every pointer move, handled or not) while the widget is open for now.</summary>
    private void Watch(bool on)
    {
        if (on == (_watched is not null))
        {
            return;
        }

        if (_watched is { } watched)
        {
            watched.RemoveHandler(UIElement.PointerMovedEvent, _rootMoved);
            watched.RemoveHandler(UIElement.PointerExitedEvent, _rootExited);
            _watched = null;
        }
        else if (_view.XamlRoot?.Content is { } root)
        {
            root.AddHandler(UIElement.PointerMovedEvent, _rootMoved, handledEventsToo: true);
            root.AddHandler(UIElement.PointerExitedEvent, _rootExited, handledEventsToo: true);
            _watched = root;
        }
    }
}
