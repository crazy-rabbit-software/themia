using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3900] One quick setting as a whole widget, a Windows 11 quick-settings tile: Wi-Fi, Bluetooth,
/// airplane mode, energy saver, night light, rotation lock, do not disturb, sound, microphone, spatial
/// sound, mono audio, color filters, game mode. One view for the one kind, parameterised by the toggle its config
/// targets ([S-16700]: the Toggles line; a new target lets go of the old source and follows the new one).
/// <para>
/// <b>The whole card is the switch</b> ([S-22800]): what is lit in the accent while it is on is its style's lamp (the card, a button,
/// a switch's track, a bar). As with the
/// power widgets it is not a <see cref="Button"/>: in edit mode the press belongs to the card. The state
/// comes from one shared source per toggle (<see cref="IWidgetHost.Toggles"/>, the host's) that follows Windows' own
/// notifications; every click is one change of it, the wanted state shown at once ([S-3905], <see cref="SwitchDriver"/>). A debug render never
/// touches the machine ([S-1251]): it shows a made-up reading.
/// </para>
/// <para>
/// <b>Styles</b> ([S-3916]): the four of <see cref="ToggleLayout"/>. Only where things stand differs; the click gate, the keys and edit mode are
/// one path. The card says the name alone; what else is known is <see cref="QuickToggleFacts"/>' under the pointer ([S-22807]), from the toggle's own
/// source and, while the pointer is there, one of the host's feeds ([S-21044]).
/// </para>
/// </summary>
public sealed partial class QuickToggleView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetButton, IWidgetInset, IWidgetCorners, IWidgetGroundAware, IWidgetContextActions
{
    /// <summary>[S-24072] The setting as a desktop icon.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [DeskThingLines.Action(_host, DeskThings.Of(Strings.Current, _toggle))];

    /// <summary>[S-20055] The card's drawing reaches every edge itself and leaves its inset out on a transparent card (<see cref="ApplyGround"/>).</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] The card's content owns its top edge.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>Windows' accent fill under the pointer and pressed (AccentFillColorSecondary, Tertiary).</summary>
    private const double HoverAccent = 0.9, PressedAccent = 0.8;

    private QuickToggle _toggle = QuickToggle.Wifi;
    private readonly IWidgetHost _host;
    private readonly ToggleFace _face = new();

    private QuickToggleStyle _style = QuickToggleStyle.Button;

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

    /// <summary>A render's refused state; a real one is the source's.</summary>
    private bool _previewRefused;
    private bool _hover;
    private bool _over;
    private bool _pressed;
    private bool _detached = true;

    public QuickToggleView(IWidgetHost host)
    {
        _host = host;
        Children.Add(_face);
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

        _style = config is QuickToggleConfig { Style: var chosen } && Enum.IsDefined(chosen) ? chosen : QuickToggleStyle.Button;
        Paint();
    }

    /// <summary>[S-22801] The card's corners, for the style that fills it.</summary>
    public void ApplyCorners(CornerRadius corners) => _face.Corners = corners;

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
        var look = QuickToggleRules.Look(reading);
        var refused = (_lease?.Refused ?? _previewRefused) && look is ToggleLook.On or ToggleLook.Off;
        Feed(_over && !refused ? QuickToggleFacts.Feed(_toggle, look) : ToggleFeed.None);

        var card = QuickToggleFacts.Card(locale, _toggle, reading, look, refused);
        var (style, on) = (_style, look == ToggleLook.On);
        _face.Show((width, height, measures) => ToggleLayout.Of(card, style, on, width, height, measures), Ink(look, refused));

        LinkLook.Opens(this, Inert || look is ToggleLook.Unavailable or ToggleLook.Unknown ? ItemState.Rest : _pressed ? ItemState.Pressed : _hover ? ItemState.Hover : ItemState.Rest);
        var tooltip = QuickToggleFacts.Hover(locale, _toggle, reading, look, refused, _feeds, _sample?.Now ?? DateTimeOffset.Now);
        ToolTipService.SetToolTip(this, tooltip);
        AutomationProperties.SetHelpText(this, tooltip);
        AutomationProperties.SetItemStatus(this, QuickToggleRules.StateText(locale, look));
    }

    /// <summary>[S-22806] What each state is drawn with; the accent answers the pointer as Windows' accent button does.</summary>
    private ToggleInk Ink(ToggleLook look, bool refused)
    {
        var glyph = refused ? Glyphs.Warning : QuickToggleRules.Glyph(_toggle, on: look != ToggleLook.Off);
        var strength = _pressed ? PressedAccent : _hover ? HoverAccent : 1;
        return look switch
        {
            _ when refused => new ToggleInk(glyph, false, ColourRole.Caution, Trouble: ColourRole.Caution, Plate: ColourRole.CautionGround),
            ToggleLook.On => new ToggleInk(glyph, true, ColourRole.TextPrimary, Strength: strength),
            ToggleLook.Off => new ToggleInk(glyph, false, ColourRole.TextPrimary),
            ToggleLook.Unavailable => new ToggleInk(glyph, false, ColourRole.TextDisabled, ColourRole.TextTertiary),
            _ => new ToggleInk(glyph, false, ColourRole.TextTertiary),
        };
    }

    /// <summary>[S-21044] Follow <paramref name="feed"/> alone, and only while the pointer is on the card; what the last one read goes with it.</summary>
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

        Press();
        return true;
    }

    /// <summary>Only a toggle that can be switched takes the keyboard from the app in front.</summary>
    public bool WantsKeys => !Inert && Reading.CanSwitch;

    /// <summary>
    /// [S-23842] Whether a press held is still held: the pointer may be lost, or leave and come back, with the button down
    /// (another element or window took it for a moment); the release over the card is the click all the same.
    /// </summary>
    private static bool Holds(FrameworkElement card, PointerRoutedEventArgs e) => e.Pointer.IsInContact && e.GetCurrentPoint(card).Properties.IsLeftButtonPressed;

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        // What Windows announces nowhere (a dock, a policy) shows the next time the pointer comes by.
        _lease?.Refresh();
        _over = true;
        _pressed &= Holds(this, e);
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
        _over = false;
        _hover = false;
        _pressed &= Holds(this, e);
        Paint();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (Inert || !Reading.TakesClicks || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Captured, a release outside is heard and is no click; not captured, one over the card still is ([S-23842]).
        _ = CapturePointer(e.Pointer);
        _pressed = true;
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
            Press();
        }
        else
        {
            Paint();
        }
    }

    private void OnPointerLost(object sender, PointerRoutedEventArgs e)
    {
        _pressed &= Holds(this, e);
        Paint();
    }

    /// <summary>[S-3905] One click, one change: the shared source knows what is wanted, shows it at once and sends it.</summary>
    private void Press()
    {
        if (_lease is { } lease)
        {
            lease.Press();
        }
        else if (_preview.CanSwitch)
        {
            // A debug render: the made-up reading flips, nothing else does.
            (_preview, _previewRefused) = (ToggleReading.Of(_preview.On != true), false);
        }

        Paint();
    }

    /// <summary>The shared source moved, a click was answered or its time is up; on this view's thread.</summary>
    private void OnChanged() => Paint();

    /// <summary>[S-1110] The name and the state again, in the new language.</summary>
    private void OnLanguage(Locale locale)
    {
        AutomationProperties.SetName(this, QuickToggleRules.Name(_toggle));
        Paint();
    }
}
