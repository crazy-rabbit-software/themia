using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1910] One power action as a whole widget: shut down, restart, sleep, hibernate, lock, sign out
/// or turn off the display. One view for all seven, parameterised by the action its config holds ([S-17400]).
/// <para>
/// <b>The tile is the button</b> ([S-1911]): the family's Tile block, ringed ([S-1912], [S-6736]): the
/// glyph centred inside its arm ring's room with the name under it, and the item layer's hover and
/// pressed fills across the whole card. It is
/// not a <see cref="Button"/>: a button takes the press for itself, and in edit mode the press must
/// reach the card so the widget is selected and moved, never run.
/// </para>
/// <para>
/// <b>Safety</b> lives in <see cref="PowerButton"/> ([S-1913]): shut down, restart, sign out and
/// hibernate arm on the first click ("Click again to shut down", a ring draining over five seconds)
/// and run on the second. The machine is touched only through <see cref="IPowerBackend"/>, which is
/// inert until the card says this is a real widget on the desktop ([S-1251]).
/// </para>
/// <para>
/// <b>Styles</b> ([S-1919]): the button ([S-18657], the Tile block) in its tile or round look, as the toggles'; [S-17403]
/// Thin row, the thin row item (<see cref="PowerButtonFace"/>). Only the drawing differs; the whole slot stays the hit
/// target, so arming, edit mode and the click are one path.
/// </para>
/// </summary>
public sealed partial class PowerButtonView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetTopEdge, IWidgetButton, IWidgetSizeAware, IWidgetCorners
{
    /// <summary>[S-5700] The button owns its top edge, centred in its own inset; [S-17403] the thin row stands under the card's.</summary>
    public bool OwnsTopEdge => !_thin;

    /// <summary>[S-17403] The Thin row style's item.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-17403] Whether the style is the thin row rather than the button.</summary>
    private bool _thin;

    private const string Scope = "power";

    /// <summary>[S-17400] The action the config holds: its Action line, Lock until the config is applied.</summary>
    private PowerAction _action = PowerAction.Lock;
    // [S-17152] The toggles' tile (owner, 2026-11-23: "the power buttons should have the same base component as the toggle
    // buttons"): the glyph and the name, no ring round the glyph.
    private readonly TileBlock _tile = new(TileLook.Tile) { Padding = Family.Inset };

    /// <summary>
    /// [S-1913] Fires once, when the arm window runs out, to draw the widget disarmed. Cosmetic like
    /// the ring: whether a click runs the action is the press time's (<see cref="PowerButton"/>).
    /// </summary>
    private readonly DispatcherQueueTimer? _expiry;

    private IWidgetSurface? _surface;
    private PowerButton? _button;
    private WidgetArea _area;

    /// <summary>[S-15764] The why line the words' box is planned for now (empty: none).</summary>
    private string _planned = string.Empty;

    /// <summary>
    /// [S-1913] [S-1914] [S-1915] [S-15764] What the why line under the name says now (what the next click does, why it failed,
    /// why it cannot: empty at rest) and the tooltip.
    /// </summary>
    private (string Why, string Tooltip) Why(DateTimeOffset now)
    {
        var name = PowerActionRules.Label(_action);
        if (_button is not { } button)
        {
            return (string.Empty, name);
        }

        var armed = button.IsArmed(now);
        var failure = button.Available && !armed ? button.Failure : null;
        return !button.Available
            ? (PowerActionRules.UnavailableHint, $"{name}: {PowerActionRules.UnavailableHint}")
            : armed
                ? (PowerActionRules.ArmedLabel(_action), PowerActionRules.ArmedLabel(_action))
                : failure is not null
                    ? (failure, failure)
                    : (string.Empty, name);
    }
    private bool _hover;
    private bool _pressed;
    private bool _detached = true;

    /// <summary>[S-6913] What the view asks of the host: what runs the action.</summary>
    private readonly IWidgetHost _widgetHost;

    public PowerButtonView(IWidgetHost host)
    {
        _widgetHost = host;
        _face = new ItemFace(host) { Visibility = Visibility.Collapsed };
        _face.In(new FixedBase(ItemBase.Thin));

        Children.Add(_tile);
        Children.Add(_face);

        // The whole slot is hit-testable, edge to edge: the tile is the button.
        Background = Family.Brush(ColourRole.Clear);

        _expiry = DispatcherQueue.GetForCurrentThread()?.CreateTimer();
        if (_expiry is not null)
        {
            _expiry.IsRepeating = false;
        }
        else
        {
            // ignore: a design-time host. PowerButton still expires on its own clock, so safety holds;
            // only the armed look lingers until the next press or pointer exit.
            Log.Warn(Scope, "no dispatcher queue; an armed widget will not repaint when it expires");
        }
    }

    /// <summary>[S-1910] The icon of each action, shared with the picker entry.</summary>
    public static string Glyph(PowerAction action) => action switch
    {
        PowerAction.Shutdown => Glyphs.Power,
        PowerAction.Restart => Glyphs.Reset,
        PowerAction.Sleep => Glyphs.Moon,
        PowerAction.Hibernate => Glyphs.Hibernate,
        PowerAction.Lock => Glyphs.Lock,
        PowerAction.SignOut => Glyphs.SignOut,
        _ => Glyphs.Display,
    };

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;

        // [S-1251] The host's backend: inert unless the card is a real widget on the desktop.
        _action = ActionOf(config);
        _button = new PowerButton(_action, _widgetHost.Power);

        // [S-1881] Subscribed here, not in the constructor: a handler roots the view from the native
        // side, and a view parked under the Set up button is built but never attached or detached.
        PointerEntered += OnPointerEntered;
        PointerMoved += OnPointerMoved;
        PointerExited += OnPointerExited;
        PointerPressed += OnPointerPressed;
        PointerReleased += OnPointerReleased;
        PointerCaptureLost += OnPointerLost;
        PointerCanceled += OnPointerLost;
        Strings.Changed += OnLanguage;

        // [S-15742] What the tile shows under the pointer and pressed, for the renders' --hover and --pressed (WR-13): the
        // same fill the pointer's own handlers paint, the whole tile lit.
        PointerPreview.Register(this, pressed =>
        {
            _hover = !Inert;
            _pressed = pressed && _hover;
            Paint();
        }, at => CardItem.Holds(this, at));

        if (_expiry is not null)
        {
            _expiry.Tick += OnExpiry;
        }

        AutomationProperties.SetName(this, PowerActionRules.Label(_action));
        ApplyConfig(config);
    }

    /// <summary>[S-17400] The action a config holds; one this build does not know is the least harmful, Lock.</summary>
    private static PowerAction ActionOf(WidgetConfig config)
        => config is PowerButtonConfig { Action: var action } && Enum.IsDefined(action) ? action : PowerAction.Lock;

    /// <summary>
    /// [S-1919] [S-17400] The style and the action: the face of that style and action replaces the last one. A
    /// config change cannot leave the widget armed ([S-1913]).
    /// </summary>
    public void ApplyConfig(WidgetConfig config)
    {
        var action = ActionOf(config);
        if (action != _action && !_detached)
        {
            _action = action;
            _button = new PowerButton(_action, _widgetHost.Power);
            AutomationProperties.SetName(this, PowerActionRules.Label(_action));
        }

        var look = config is PowerButtonConfig { Style: var chosen } button && Enum.IsDefined(chosen) ? button.Look : TileLook.Tile;
        _thin = look is null;
        _tile.Look = look ?? TileLook.Tile;
        _tile.Visibility = _thin ? Visibility.Collapsed : Visibility.Visible;
        _face.Visibility = _thin ? Visibility.Visible : Visibility.Collapsed;

        _expiry?.Stop();
        _button?.Disarm();
        Lay();
    }

    /// <summary>[S-11882] The tile's box: the glyph, its ring and its name grow with it.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _face.Size(area);
        Lay();
    }

    /// <inheritdoc />
    public void ApplyCorners(CornerRadius corners) => _tile.Corners(corners);

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        PointerEntered -= OnPointerEntered;
        PointerMoved -= OnPointerMoved;
        PointerExited -= OnPointerExited;
        PointerPressed -= OnPointerPressed;
        PointerReleased -= OnPointerReleased;
        PointerCaptureLost -= OnPointerLost;
        PointerCanceled -= OnPointerLost;
        Strings.Changed -= OnLanguage;
        PointerPreview.Forget(this);

        if (_expiry is not null)
        {
            _expiry.Stop();
            _expiry.Tick -= OnExpiry;
        }

        _button?.Disarm();
    }

    // ---- layout ------------------------------------------------------------------------------

    /// <summary>
    /// [S-1912] [S-11882] The Tile block in the card's inset, ringed, centred in its box: the glyph on the step
    /// the box holds inside its ring's room, the name under it (<see cref="TileRules.Face"/>); no state line.
    /// The armed sentence and a failure take the name's line, so arming moves nothing. A box with no room for
    /// the name is the glyph alone: what the next click does is its tooltip, arming its ring. [S-17403] The thin row is laid by
    /// its base: only drawn again.
    /// </summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        if (_thin)
        {
            _planned = Why(DateTimeOffset.UtcNow).Why;
            Paint();
            return;
        }

        var natural = TileRules.Sizing(_tile.Look, stateLine: false).Natural;
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height) : (natural.Width, natural.Height);

        // [S-15764] The face stays in every state (WR-10): its glyph and name, and while it has something to say (armed,
        // failed, unavailable) a why line under them, planned on the lines it takes; at rest no line, so the face stands
        // centred on what it draws (the tile exemption's bands alike). Its ring is always laid out, so arming never
        // shrinks the glyph for it.
        _planned = Why(DateTimeOffset.UtcNow).Why;
        var why = _planned.Length > 0;
        var plan = TileBlock.Plan(PowerActionRules.Label(_action), why ? [_planned] : [], width - (2 * FamilySpace.Inset));
        var face = TileRules.Face(width, height, stateLine: why, nameLines: plan.NameLines, nameWidth: plan.Width, stateLines: plan.StateLines);
        // [S-12806] A box too small for the family's inset gives it up round the glyph.
        _tile.Padding = new Thickness(face.Inset);
        _tile.Use(face.Glyph, width - (2 * FamilySpace.Inset), label: face.Texted, state: face.Texted && why, face.Name, face.State, face.Mark, plan.Width, plan.StateLines);
        Paint();
    }

    /// <summary>The whole look from the state: idle, hover, pressed, armed, failed or unavailable.</summary>
    private void Paint()
    {
        if (_button is not { } button)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var armed = button.IsArmed(now);
        var failure = button.Available && !armed ? button.Failure : null;
        var name = PowerActionRules.Label(_action);

        // [S-1913] The tile says what the next click does; [S-1915] after a failure, why (the machine is still up), until the
        // next press; [S-1914] greyed with the reason. [S-15764] On the why line under the name, the face kept (its glyph,
        // the critical role saying armed or failed); a sentence the face was not laid for lays it again.
        var (why, tooltip) = Why(now);
        if (why != _planned)
        {
            Lay();
            return;
        }

        var pointed = !button.Available ? ItemState.Rest : _pressed ? ItemState.Pressed : _hover ? ItemState.Hover : ItemState.Rest;
        if (_thin)
        {
            // [S-17403] The item on the thin row; the card lit as that one item under the pointer.
            _face.Show(PowerButtonFace.Item(Strings.Current, _action, Glyph(_action), button.Available, armed, failure is not null, why, tooltip), new ItemDraw([], PowerButtonFace.Shape));
            LinkLook.Opens(this, Inert ? ItemState.Rest : pointed);
        }
        else
        {
            _tile.Show(Glyph(_action), name, why, PowerActionRules.Tile(button.Available, armed, failure is not null));
            _tile.Face(pointed);
        }

        ToolTipService.SetToolTip(this, tooltip);
        AutomationProperties.SetHelpText(this, tooltip);
        AutomationProperties.SetItemStatus(this, armed ? Str.WidgetsC_Power_ArmedStatus.Text() : string.Empty);
    }

    // ---- pointer -----------------------------------------------------------------------------

    /// <summary>[S-1911] In edit mode the card owns the press: the widget is selected, never run.</summary>
    private bool Inert => _detached || _surface?.EditMode == true || _button is not { Available: true };

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        // [S-1914] A capability change (powercfg /h on) shows the next time the pointer comes by.
        _button?.Refresh();
        _hover = Hovers(e);
        Paint();
    }

    /// <summary>[S-20520] Whether the pointer is on something a click acts on: in a card taller than its thin row, on the row.</summary>
    private bool Hovers(PointerRoutedEventArgs e) => !Inert && CardItem.Holds(this, e);

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        // A press holds its look until it lets go.
        var hover = Hovers(e);
        if (!_pressed && hover != _hover)
        {
            _hover = hover;
            Paint();
        }
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _hover = false;
        _pressed = false;

        // [S-1913] An armed tile left under the cursor would defeat the second click on the next visit.
        Disarm();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (Inert || !CardItem.Holds(this, e) || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _pressed = CapturePointer(e.Pointer);
        e.Handled = true;
        Paint();
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;

        // A press that slid off the tile before release is not a click, as with any button.
        var at = e.GetCurrentPoint(this).Position;
        var inside = at.X >= 0 && at.Y >= 0 && at.X <= ActualWidth && at.Y <= ActualHeight && CardItem.Holds(this, at);

        if (inside && !Inert)
        {
            _ = PressAsync();
        }
        else
        {
            Paint();
        }
    }

    private void OnPointerLost(object sender, PointerRoutedEventArgs e)
    {
        _pressed = false;
        Paint();
    }

    /// <summary>One click: <see cref="PowerButton"/> decides, this only follows and repaints.</summary>
    private async Task PressAsync()
    {
        if (_button is not { } button)
        {
            return;
        }

        PowerPress result;

        try
        {
            var pending = button.PressAsync(DateTimeOffset.UtcNow);

            // Decided synchronously: armed, or running. Paint that before waiting on the machine.
            ScheduleExpiry(button);
            Paint();
            result = await pending.ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{_action} could not be started", ex);
            return;
        }

        if (_detached)
        {
            return;
        }

        if (result == PowerPress.Ran && button.Failure is { } failure)
        {
            Log.Warn(Scope, failure);
        }

        Paint();
    }

    /// <summary>[S-1913] Armed: repaint once, when the window runs out. Not armed: nothing to wait for.</summary>
    private void ScheduleExpiry(PowerButton button)
    {
        if (_expiry is null)
        {
            return;
        }

        _expiry.Stop();
        var left = button.ArmLeft(DateTimeOffset.UtcNow);

        if (left > TimeSpan.Zero)
        {
            _expiry.Interval = left;
            _expiry.Start();
        }
    }

    private void OnExpiry(DispatcherQueueTimer sender, object args)
    {
        if (_detached || _button is not { } button)
        {
            return;
        }

        // A timer may fire a hair early: still armed, it waits out the rest.
        if (button.IsArmed(DateTimeOffset.UtcNow))
        {
            ScheduleExpiry(button);
            return;
        }

        button.Disarm();
        Paint();
    }

    private void Disarm()
    {
        _expiry?.Stop();
        _button?.Disarm();
        Paint();
    }

    /// <summary>[S-1110] The name and the sentences again, in the new language.</summary>
    private void OnLanguage(Locale locale)
    {
        AutomationProperties.SetName(this, PowerActionRules.Label(_action));
        Lay();
    }
}
