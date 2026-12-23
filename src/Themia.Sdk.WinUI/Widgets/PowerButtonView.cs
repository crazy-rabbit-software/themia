using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1910] One power action as a whole widget: shut down, restart, sleep, hibernate, lock, sign out
/// or turn off the display. One view for all seven, parameterised by the action its config holds ([S-17400]).
/// <para>
/// <b>The whole card is the button</b> ([S-1911]): the glyph bare, the name and what a press does ([S-21060]..[S-21063]), and the
/// card's own hover and pressed fills. It is
/// not a <see cref="Button"/>: a button takes the press for itself, and in edit mode the press must
/// reach the card so the widget is selected and moved, never run.
/// </para>
/// <para>
/// <b>Safety</b> lives in <see cref="PowerButton"/> ([S-1913]): shut down, restart, sign out and
/// hibernate arm on the first click ("Click again to shut down", a line running out over five seconds)
/// and run on the second. The machine is touched only through <see cref="IPowerBackend"/>, which is
/// inert until the card says this is a real widget on the desktop ([S-1251]).
/// </para>
/// </summary>
public sealed partial class PowerButtonView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetTopEdge, IWidgetButton, IWidgetSizeAware, IWidgetCorners, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The card's drawing reaches every edge itself and leaves its inset out on a transparent card (<see cref="ApplyGround"/>).</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] The card's content owns its top edge.</summary>
    public bool OwnsTopEdge => true;

    private const string Scope = "power";

    /// <summary>[S-17400] The action the config holds: its Action line, Lock until the config is applied.</summary>
    private PowerAction _action = PowerAction.Lock;
    private readonly PressFace _face = new();

    /// <summary>
    /// [S-1913] Fires once, when the arm window runs out, to draw the widget disarmed. Cosmetic like
    /// the ring: whether a click runs the action is the press time's (<see cref="PowerButton"/>).
    /// </summary>
    private readonly DispatcherQueueTimer? _expiry;

    private IWidgetSurface? _surface;
    private PowerButton? _button;
    private WidgetArea _area;

    /// <summary>[S-21063] The feeds the rows come from now, and what they last read.</summary>
    private readonly List<IDisposable> _watches = [];
    private (bool Rows, PowerAction Action) _fedFor;

    /// <summary>[S-21063] The apps' sessions as last read, or a sample's: a preview never reads what this PC plays.</summary>
    private IReadOnlyList<AudioSessionInfo> _sessions = [];

    /// <summary>[S-21065] Whether the line of this arming has been started.</summary>
    private bool _runs;
    private PowerFeeds _feeds = PowerFeeds.None;

    private bool _hover;
    private bool _pressed;
    private bool _detached = true;

    /// <summary>[S-6913] What the view asks of the host: what runs the action.</summary>
    private readonly IWidgetHost _widgetHost;

    public PowerButtonView(IWidgetHost host)
    {
        _widgetHost = host;
        Children.Add(_face);

        // The whole slot is hit-testable, edge to edge: the card is the button.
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
        }, _ => true);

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
    /// [S-17400] The action: the face of that action replaces the last one. A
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

        _expiry?.Stop();
        _button?.Disarm();
        Paint();
    }

    /// <summary>The card's box: whether rows have a place on it. Where things stand is the face's own box's.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Heard();
        Paint();
    }

    /// <inheritdoc />
    public void ApplyCorners(CornerRadius corners) => _face.Rounded(corners);

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground) => _face.Bare = ground == WidgetGround.Transparent;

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

        Feed(rows: false);
        _button?.Disarm();
    }

    // ---- what it shows -----------------------------------------------------------------------

    /// <summary>The whole look from the state: at rest, armed, on its way, failed or unavailable, and the pointer.</summary>
    private void Paint()
    {
        if (_detached || _button is not { } button)
        {
            return;
        }

        var locale = Strings.Current;
        var look = PowerButtonFacts.Look(button, DateTimeOffset.UtcNow);
        Feed(rows: look is PowerLook.Rest or PowerLook.Armed or PowerLook.Failed && PressLayout.HasRows(_area.Width, _area.Height));
        Run(button, look);
        var card = PowerButtonFacts.Card(locale, _action, look, button.Outcome, _feeds);
        _face.Show((width, height, measures) => PressLayout.Of(card, width, height, measures), Ink(look));

        LinkLook.Opens(this, Inert || look == PowerLook.Running ? ItemState.Rest : _pressed ? ItemState.Pressed : _hover ? ItemState.Hover : ItemState.Rest);

        // [S-1913] What the next click does; [S-1915] after a failure why, whole; [S-1914] why it cannot.
        var name = PowerActionRules.Label(locale, _action);
        var tooltip = look switch
        {
            PowerLook.Unavailable => $"{name}: {PowerActionRules.UnavailableHint}",
            PowerLook.Armed => PowerActionRules.ArmedLabel(locale, _action),
            PowerLook.Failed => button.Failure ?? name,
            _ => name,
        };
        ToolTipService.SetToolTip(this, tooltip);
        AutomationProperties.SetHelpText(this, tooltip);
        AutomationProperties.SetItemStatus(this, look == PowerLook.Armed ? Str.WidgetsC_Power_ArmedStatus.Text() : string.Empty);
    }

    /// <summary>[S-21062] What each state is drawn with; the glyph always bare.</summary>
    private PressInk Ink(PowerLook look) => look switch
    {
        PowerLook.Armed => new PressInk(Glyph(_action), ColourRole.Critical, Name: ColourRole.Critical),
        PowerLook.Failed => new PressInk(Glyphs.Warning, ColourRole.Caution),
        PowerLook.Unavailable => new PressInk(Glyph(_action), ColourRole.TextDisabled, Name: ColourRole.TextTertiary),
        _ => new PressInk(Glyph(_action), ColourRole.TextPrimary),
    };

    /// <summary>[S-21065] Armed, the line starts from what is left of the window; it runs by itself, so it is started once an arming.</summary>
    private void Run(PowerButton button, PowerLook look)
    {
        if (look != PowerLook.Armed)
        {
            _runs = false;
        }
        else if (!_runs)
        {
            var now = DateTimeOffset.UtcNow;
            _runs = true;
            if (_surface is { IsPreview: true })
            {
                _face.Stand(button.ArmRemaining(now));
            }
            else
            {
                _face.RunOut(button.ArmRemaining(now), button.ArmLeft(now));
            }
        }
    }

    /// <summary>[S-21063] Follow what the rows say, only while a row can stand.</summary>
    private void Feed(bool rows)
    {
        if (_fedFor == (rows, _action))
        {
            return;
        }

        _fedFor = (rows, _action);
        foreach (var watch in _watches)
        {
            watch.Dispose();
        }

        _watches.Clear();
        _feeds = PowerFeeds.None;
        if (!rows)
        {
            return;
        }

        if (PowerButtonFacts.NeedsPlaying(_action))
        {
            if (_surface is not { IsPreview: true })
            {
                _sessions = [];
                var sound = new AudioFeed(_widgetHost.Audio, read =>
                {
                    _sessions = read.Sessions;
                    Heard();
                    Paint();
                });
                _watches.Add(sound);
                sound.Want(new AudioWant(null, Sessions: true));
            }

            Heard();
        }

        if (_widgetHost.System is not { } system)
        {
            return;
        }

        if (PowerButtonFacts.NeedsBattery(_action))
        {
            var battery = system.Watch(Sources.Battery, power => Fed(_feeds with { Battery = power }));
            _watches.Add(battery);
            _feeds = _feeds with { Battery = battery.HasValue ? battery.Value : null };
        }

        if (PowerButtonFacts.NeedsUptime(_action))
        {
            var processor = system.Watch(Sources.Processor, figures => Fed(_feeds with { Uptime = figures.Uptime }));
            _watches.Add(processor);
            _feeds = _feeds with { Uptime = processor.HasValue ? processor.Value.Uptime : null };
        }
    }

    /// <summary>[S-21063] What is heard now, by name; on a narrow card how many.</summary>
    private void Heard()
        => _feeds = _feeds with { Playing = PlayingApps.Says(PlayingApps.Heard(_sessions), narrow: _area.Width < CardForms.Of(FactRows.Room)) };

    private void Fed(PowerFeeds feeds)
    {
        _feeds = feeds;
        Paint();
    }

    // ---- pointer -----------------------------------------------------------------------------

    /// <summary>[S-1911] In edit mode the card owns the press: the widget is selected, never run.</summary>
    private bool Inert => _detached || _surface?.EditMode == true || _button is not { Available: true };

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        // [S-1914] A capability change (powercfg /h on) shows the next time the pointer comes by.
        _button?.Refresh();
        _hover = Hovers;
        Paint();
    }

    /// <summary>[S-21062] Whether a click acts now: the whole card is the button; nothing while the action is on its way.</summary>
    private bool Hovers => !Inert && _button is { Running: false };

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        // A press holds its look until it lets go.
        var hover = Hovers;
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
        if (Inert || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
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
        var inside = at.X >= 0 && at.Y >= 0 && at.X <= ActualWidth && at.Y <= ActualHeight;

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
        Paint();
    }
}
