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
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3900] One quick setting as a whole widget, a Windows 11 quick-settings tile: Wi-Fi, Bluetooth,
/// airplane mode, energy saver, night light, rotation lock, do not disturb, sound, microphone, spatial
/// sound, mono audio, color filters, game mode. One view for the one kind, parameterised by the toggle its config
/// targets ([S-16700]: the Toggles line; a new target lets go of the old source and follows the new one).
/// <para>
/// <b>The whole card is the switch</b> ([S-21053]): the state is the round button's (filled in the accent while on, a line while
/// off) or Windows' own switch's, never the card's, whose fill only answers the pointer. As with the
/// power widgets it is not a <see cref="Button"/>: in edit mode the press belongs to the card. The state
/// comes from one shared source per toggle (<see cref="IWidgetHost.Toggles"/>, the host's) that follows Windows' own
/// notifications; the clicks go through <see cref="ToggleGate"/> ([S-3905]). A debug render never
/// touches the machine ([S-1251]): it shows a made-up reading.
/// </para>
/// <para>
/// <b>Styles</b> ([S-3916]): Round (<see cref="PressLayout"/>) and Switch (<see cref="SwitchLayout"/>). Only where things stand
/// differs; the click gate, the keys and edit mode are one path. What the card says beside the name is
/// <see cref="QuickToggleFacts"/>', from the toggle's own source and, while a part that shows it can stand, one of the host's
/// feeds ([S-21044]).
/// </para>
/// </summary>
public sealed partial class QuickToggleView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetButton, IWidgetSizeAware, IWidgetCorners, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The card's drawing reaches every edge itself and leaves its inset out on a transparent card (<see cref="ApplyGround"/>).</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] The card's content owns its top edge.</summary>
    public bool OwnsTopEdge => true;

    private const string Scope = "toggles";

    private QuickToggle _toggle = QuickToggle.Wifi;
    private readonly IWidgetHost _host;
    private readonly PressFace _face = new();

    /// <summary>[S-21049] Fires once, when a refusal has been said long enough.</summary>
    private readonly DispatcherQueueTimer? _calm = DispatcherQueue.GetForCurrentThread()?.CreateTimer();
    private QuickToggleStyle _style = QuickToggleStyle.Round;
    private ToggleGate _switch = new();

    /// <summary>[S-21044] The host's feed the facts come from now, and what it last read.</summary>
    private ToggleFeed _feed;
    private IDisposable? _feedWatch;
    private ToggleFeeds _feeds = ToggleFeeds.None;
    private Ticker? _ticker;

    /// <summary>[S-21044] What a sample holds in place of the clock and the Bluetooth radio.</summary>
    private (DateTimeOffset Now, BluetoothSnapshot Bluetooth)? _sample;

    private IWidgetSurface? _surface;
    private IToggleSource? _lease;
    private ToggleReading _preview = ToggleReading.Of(false);
    private WidgetArea _area;
    private bool _hover;
    private bool _pressed;
    private bool _detached = true;

    public QuickToggleView(IWidgetHost host)
    {
        _host = host;
        Children.Add(_face);
        if (_calm is not null)
        {
            _calm.IsRepeating = false;
        }

        // The whole slot is hit-testable, edge to edge: the card is the switch.
        Background = Family.Brush(ColourRole.Clear);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _ticker = ticker;
        _toggle = Targeted(config);
        Follow();

        // [S-1881] Subscribed here, not in the constructor.
        PointerEntered += OnPointerEntered;
        PointerMoved += OnPointerMoved;
        PointerExited += OnPointerExited;
        PointerPressed += OnPointerPressed;
        PointerReleased += OnPointerReleased;
        PointerCaptureLost += OnPointerLost;
        PointerCanceled += OnPointerLost;
        Strings.Changed += OnLanguage;
        if (_calm is not null)
        {
            _calm.Tick += OnCalm;
        }

        // [S-15742] What the card shows under the pointer and pressed, for the renders' --hover and --pressed (WR-13): the
        // same fill the pointer's own handlers paint, the whole card lit.
        PointerPreview.Register(this, pressed =>
        {
            _hover = !Inert && Reading.CanSwitch;
            _pressed = pressed && _hover;
            Paint();
        }, _ => true);

        ApplyConfig(config);
    }

    /// <summary>[S-16700] The setting a config targets; one this build does not know is Wi-Fi (load validation repairs it).</summary>
    private static QuickToggle Targeted(WidgetConfig config)
        => config is QuickToggleConfig { Target: var target } && Enum.IsDefined(target) ? target : QuickToggle.Wifi;

    /// <summary>
    /// [S-3907] Follow the target's shared source, letting go of the one before. [S-1251] A debug render reads nothing and
    /// switches nothing.
    /// </summary>
    private void Follow()
    {
        _lease?.Dispose();
        _lease = null;
        _switch = new ToggleGate();

        // [S-1251] A debug render reads nothing and switches nothing; [S-16724] the widget gallery's reads, never switches.
        if (_surface is not { IsPreview: true } || _surface.ReadsLive)
        {
            _lease = _host.Toggles.Acquire(_toggle, OnChanged);
        }

        AutomationProperties.SetName(this, QuickToggleRules.Name(_toggle));
    }

    /// <summary>[S-16700] [S-3916] The target (its Toggles line) and the style.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        if (!_detached && Targeted(config) is var target && target != _toggle)
        {
            _toggle = target;
            Follow();
        }

        _style = config is QuickToggleConfig { Style: var chosen } && Enum.IsDefined(chosen) ? chosen : QuickToggleStyle.Round;
        Paint();
    }

    /// <summary>The card's box: which facts have a place on it. Where they stand is the face's own box's.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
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
        if (_calm is not null)
        {
            _calm.Stop();
            _calm.Tick -= OnCalm;
        }

        Feed(ToggleFeed.None);
        _lease?.Dispose();
        _lease = null;
    }

    private ToggleReading Reading => _lease?.Reading ?? _preview;

    // ---- what it shows -----------------------------------------------------------------------

    /// <summary>The whole look from the reading, the switch on its way, the feeds and the pointer.</summary>
    private void Paint()
    {
        if (_detached)
        {
            return;
        }

        var locale = Strings.Current;
        var reading = Reading;
        var look = _switch.Look(reading);
        var refused = _switch.Refused && look is ToggleLook.On or ToggleLook.Off;
        Feed(PressLayout.HasFacts(_area.Width, _area.Height) ? QuickToggleFacts.Feed(_toggle, look) : ToggleFeed.None);

        var card = QuickToggleFacts.Card(locale, _toggle, reading, look, refused, _feeds, _sample?.Now ?? DateTimeOffset.Now);
        var able = look != ToggleLook.Unavailable;
        _face.Show(
            _style == QuickToggleStyle.Switch
                ? (width, height, measures) => SwitchLayout.Of(card, able, refused, width, height, measures)
                : (width, height, measures) => PressLayout.Of(card, width, height, measures),
            Ink(look, refused));

        LinkLook.Opens(this, Inert || !able || look == ToggleLook.Unknown ? ItemState.Rest : _pressed ? ItemState.Pressed : _hover ? ItemState.Hover : ItemState.Rest);
        var tooltip = QuickToggleRules.Tooltip(locale, _toggle, reading, look, refused);
        ToolTipService.SetToolTip(this, tooltip);
        AutomationProperties.SetHelpText(this, tooltip);
        AutomationProperties.SetItemStatus(this, QuickToggleRules.StateText(locale, look));
    }

    /// <summary>[S-21053] What each state is drawn with.</summary>
    private PressInk Ink(ToggleLook look, bool refused)
    {
        var glyph = refused ? Glyphs.Warning : QuickToggleRules.Glyph(_toggle, on: look != ToggleLook.Off);
        return look switch
        {
            _ when refused => new PressInk(glyph, ColourRole.Caution, DiscLook.Off, Fact: ColourRole.Caution, SwitchOn: look == ToggleLook.On),
            ToggleLook.On => new PressInk(glyph, ColourRole.TextOnAccent, DiscLook.On, SwitchOn: true),
            ToggleLook.Off => new PressInk(glyph, ColourRole.TextPrimary, DiscLook.Off, SwitchOn: false),
            ToggleLook.Unavailable => new PressInk(glyph, ColourRole.TextDisabled, Name: ColourRole.TextTertiary),
            _ => new PressInk(glyph, ColourRole.TextTertiary, DiscLook.Waiting, Fact: ColourRole.TextTertiary),
        };
    }

    /// <summary>[S-21044] Follow <paramref name="feed"/> alone, and only while the card has a place for what it says; what the last one read goes with it.</summary>
    private void Feed(ToggleFeed feed)
    {
        if (feed == _feed)
        {
            return;
        }

        _feedWatch?.Dispose();
        _feedWatch = null;
        _feed = feed;
        _feeds = ToggleFeeds.None;
        switch (feed)
        {
            case ToggleFeed.Network when _host.System is { } system:
                var network = system.Watch(Sources.Network, sample => Fed(new ToggleFeeds(Network: sample)));
                _feedWatch = network;
                _feeds = network.HasValue ? new ToggleFeeds(Network: network.Value) : ToggleFeeds.None;
                break;

            case ToggleFeed.Battery when _host.System is { } system:
                var battery = system.Watch(Sources.Battery, power => Fed(new ToggleFeeds(Battery: power)));
                _feedWatch = battery;
                _feeds = battery.HasValue ? new ToggleFeeds(Battery: battery.Value) : ToggleFeeds.None;
                break;

            case ToggleFeed.Bluetooth when _sample is { } held:
                _feeds = new ToggleFeeds(Bluetooth: held.Bluetooth);
                break;

            case ToggleFeed.Bluetooth when _surface is not { IsPreview: true } && _ticker is { } ticker:
                _feedWatch = _host.Bluetooth.Watch(ticker, signal: false, () => Fed(new ToggleFeeds(Bluetooth: _host.Bluetooth.Last)));
                _feeds = new ToggleFeeds(Bluetooth: _host.Bluetooth.Last);
                break;
        }
    }

    private void Fed(ToggleFeeds feeds)
    {
        _feeds = feeds;
        Paint();
    }

    // ---- input -------------------------------------------------------------------------------

    /// <summary>In edit mode the card owns the press: the widget is selected, never switched.</summary>
    private bool Inert => _detached || _surface?.EditMode == true;

    /// <summary>[S-3905] Space or Enter switches it while the widget holds the keyboard.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (key is not (WidgetKey.Space or WidgetKey.Enter) || Inert)
        {
            return false;
        }

        _ = PressAsync();
        return true;
    }

    /// <summary>Only a toggle that can be switched takes the keyboard from the app in front.</summary>
    public bool WantsKeys => !Inert && Reading.CanSwitch;

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        // What Windows announces nowhere (a dock, a policy) shows the next time the pointer comes by.
        _lease?.Refresh();
        _hover = Hovers;
        Paint();
    }

    /// <summary>Whether a click acts now: the whole card is the switch.</summary>
    private bool Hovers => !Inert && Reading.CanSwitch;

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
        Paint();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (Inert || !Reading.CanSwitch || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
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

    /// <summary>One click: <see cref="ToggleGate"/> decides, the shared source switches, this repaints.</summary>
    private async Task PressAsync()
    {
        if (_switch.Press(Reading, DateTimeOffset.UtcNow) is not { } on)
        {
            return;
        }

        Paint();

        bool done;
        try
        {
            if (_lease is { } lease)
            {
                done = await lease.SetAsync(on).ConfigureAwait(true);
            }
            else
            {
                // A debug render: the made-up reading flips, nothing else does.
                _preview = ToggleReading.Of(on);
                done = true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{_toggle} could not be switched", ex);
            done = false;
        }

        _switch.Settled(done, DateTimeOffset.UtcNow);
        if (!done)
        {
            Calming(ToggleGate.RefusalShown);
            Log.Warn(Scope, $"Windows did not switch {_toggle} {(on ? "on" : "off")}");
        }

        Paint();
    }

    /// <summary>[S-21049] Look again whether the refusal has been said long enough in <paramref name="left"/>.</summary>
    private void Calming(TimeSpan left)
    {
        if (_calm is { } timer && !_detached)
        {
            timer.Stop();
            timer.Interval = left;
            timer.Start();
        }
    }

    private void OnCalm(DispatcherQueueTimer sender, object args)
    {
        if (_switch.Calm(DateTimeOffset.UtcNow))
        {
            Paint();
        }
        else if (_switch.Refused)
        {
            // A timer may fire a hair early.
            Calming(TimeSpan.FromMilliseconds(100));
        }
    }

    /// <summary>The shared source moved; on this view's thread. [S-21049] A reading ends a refusal.</summary>
    private void OnChanged()
    {
        _switch.Read(Reading);
        Paint();
    }

    /// <summary>[S-1110] The name and the state again, in the new language.</summary>
    private void OnLanguage(Locale locale)
    {
        AutomationProperties.SetName(this, QuickToggleRules.Name(_toggle));
        Paint();
    }
}
