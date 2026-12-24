using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Services.Brightness;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Brightness;
using Themia.Sdk;
using Themia.App.Services.SystemData;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI.Cards;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4440] [S-21010] The display brightness: the level's card (<see cref="BrightnessCard"/>, drawn by a <see cref="LevelCardView"/>). One
/// slider sets what the setting says; where every screen has a slider of its own, each sets its own.
/// <para>
/// [S-4442] It sets every display whose brightness can be set, together, or with "Only the screen it's
/// on" the display its surface is on — one window per display, so the display is the window's. It shows
/// the level of its own display, or of the first that has one. The levels come from
/// the host's brightness service (<see cref="IBrightness"/>), which hears a built-in panel change and reads a monitor again when the
/// pointer comes by; while the thumb is held a reading never moves it.
/// </para>
/// </summary>
internal sealed partial class BrightnessView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => BrightnessModule.Opens;

    /// <summary>[S-20056] The card's parts keep their own sides.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public bool OwnsTopEdge => true;

    private readonly LevelCardView _card;
    private readonly IWidgetHost _host;
    private readonly WatchSlot<BatteryPower?> _power = new();
    private IToggleSource? _night;
    private readonly OpensLight _opensLight;
    private readonly PointerEventHandler _wheel;

    private BrightnessConfig _config = new();
    private IWidgetSurface? _surface;
    private readonly IBrightness _brightness;
    private IDisposable? _lease;
    private string? _own;
    private BrightnessSnapshot _preview = BrightnessSnapshot.Pending;
    private IDisposable? _look;
    private int _wheelCarry;
    private bool _grabbed;

    /// <summary>The screens on the card now, by the number of their slider.</summary>
    private IReadOnlyList<ShownScreen> _screens = [];

    /// <summary>[S-1251] What a sample stands beside its made-up screens.</summary>
    private BrightnessFacts _sample = new();
    private WidgetArea _area;

    /// <summary>[S-17184] The screen whose thumb is held and the level it was dragged to: the value follows the hand, not the display's next answer.</summary>
    private (string Device, int Level)? _dragged;
    private bool _detached = true;

    public BrightnessView(IWidgetHost host)
    {
        _brightness = host.Brightness;
        _host = host;
        _card = new LevelCardView((width, height, wide, bare) => BrightnessCard.Of(width, height, wide, bare, Shown()), Glyphs.Brightness);
        _card.Moved += OnSliderChanged;
        _card.HeldChanged += OnHeld;
        Children.Add(_card);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true);
        _wheel = OnWheel;

        // The wheel anywhere on the card, as on the volume's.
        Background = Family.Brush(ColourRole.Clear);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;

        // [S-1251] A debug render reads and sets nothing.
        if (_surface is not { IsPreview: true })
        {
            _lease = _brightness.Acquire(Lay);

            // [S-4448] A monitor says nothing when its level moves: look every second while the widget shows.
            _look = ticker.Subscribe(BrightnessRules.LookEvery, OnLook);
        }
        else if (!_preview.Ready)
        {
            // A render shows one made-up display at 70 %, never this PC's.
            _preview = new BrightnessSnapshot(true, [new BrightnessDisplay(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 70)]);
        }

        AddHandler(PointerWheelChangedEvent, _wheel, true);
        PointerEntered += OnPointerEntered;
        Strings.Changed += OnLanguage;
        _opensLight.Attach();
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as BrightnessConfig ?? new BrightnessConfig();
        Lay();
    }

    /// <summary>[S-21012] The card lays itself out in its box; what it reads for its rows follows the size.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Read();
    }

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _card.Bare = ground == WidgetGround.Transparent;

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        RemoveHandler(PointerWheelChangedEvent, _wheel);
        _opensLight.Detach();
        PointerEntered -= OnPointerEntered;
        Strings.Changed -= OnLanguage;
        _look?.Dispose();
        _look = null;
        _lease?.Dispose();
        _lease = null;
        LetGo();
    }

    private BrightnessSnapshot Snapshot => _lease is null ? _preview : _brightness.Snapshot;

    /// <summary>The display this surface is on (its window's), worked out once the view is in a window.</summary>
    private string? Own()
    {
        if (_own is not null || _surface is { IsPreview: true })
        {
            return _own;
        }

        if (XamlRoot?.ContentIslandEnvironment is { } environment)
        {
            _own = _brightness.DeviceOf((nint)Microsoft.UI.Win32Interop.GetWindowFromWindowId(environment.AppWindowId));
        }

        return _own;
    }

    /// <summary>[S-21011] The screens it can dim now, each at the level on screen: a held one's, one being written, else what it took.</summary>
    private IReadOnlyList<ShownScreen> Screens() => BrightnessCard.Screens(Snapshot.Displays, Own(), _config.Screens, Level);

    private int Level(BrightnessDisplay display)
        => _dragged is { } dragged && (dragged.Device == display.Device || !Split) ? dragged.Level
            : (_lease is null ? null : _brightness.Asked(display.Device)) ?? display.Level;

    /// <summary>Whether every screen on the card has a slider of its own now.</summary>
    private bool Split => _card.Levels > 1;

    /// <summary>[S-4440] On a new config or reading.</summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        _screens = Screens();
        Read();
        ToolTipService.SetToolTip(this, Snapshot.Ready && _screens.Count == 0 ? (_config.Screens == BrightnessScreens.ThisDisplay ? BrightnessStr.Panels_Brightness_OwnNone : BrightnessStr.Panels_Brightness_None).Text() : null);
        _card.Changed();
    }

    /// <summary>What the card shows now, asked for as it is laid out.</summary>
    private ShownBrightness Shown() => new(!Snapshot.Ready, _screens, _config.Screens == BrightnessScreens.ThisDisplay, Facts());

    /// <summary>[S-21012] The battery and night light as they were read last.</summary>
    private BrightnessFacts Facts()
        => _lease is null ? _sample : new BrightnessFacts(_power.HasValue ? _power.Value : null, _night?.Reading, DateTimeOffset.Now);

    /// <summary>[S-21012] Watch the battery and night light only while a row of them can stand; let go of both else.</summary>
    private void Read()
    {
        if (_lease is null || !BrightnessCard.HasRows(_area.Width, _area.Height, _screens.Count))
        {
            LetGo();
            return;
        }

        if (_host.System is { } system)
        {
            _power.Hold(system, Sources.Battery, _ => _card.Changed());
        }

        _night ??= _host.Toggles.Acquire(QuickToggle.NightLight, _card.Changed);
    }

    private void LetGo()
    {
        _power.Release();
        _night?.Dispose();
        _night = null;
    }

    /// <summary>[S-4442] [S-21011] Set the card's one slider's screens, or, where each has its own, the screen of <paramref name="slider"/>.</summary>
    private void SetLevel(int slider, int level)
    {
        if (_detached || slider >= _screens.Count)
        {
            return;
        }

        var (own, screens) = Split ? (_screens[slider].Device, BrightnessScreens.ThisDisplay) : (Own(), _config.Screens);
        if (_lease is null)
        {
            // A render: the made-up displays move, nothing else does.
            var dimmed = BrightnessRules.Dimmed(_preview.Displays, own, screens);
            _preview = _preview with { Displays = [.. _preview.Displays.Select(d => dimmed.Contains(d) ? d with { Level = level } : d)] };
            return;
        }

        _ = _brightness.Set(own, screens, level);
    }

    private void OnSliderChanged(int slider, double value)
    {
        var level = (int)Math.Round(value);
        if (_grabbed && slider < _screens.Count)
        {
            _dragged = (_screens[slider].Device, level);
        }

        SetLevel(slider, level);

        // [S-17184] The level follows the hand, not the display's next answer.
        Lay();
    }

    /// <summary>[S-21008] The thumb taken or let go; let go, the card shows what the display took.</summary>
    private void OnHeld(int slider, bool held)
    {
        _grabbed = held;
        if (!held)
        {
            _dragged = null;
            Lay();
        }
    }

    /// <summary>[S-4441] A monitor's own buttons say nothing: the pointer coming by reads the levels again.</summary>
    private void OnPointerEntered(object sender, PointerRoutedEventArgs args)
    {
        if (_lease is not null && !_grabbed)
        {
            _brightness.Refresh();
        }
    }

    /// <summary>[S-4448] The regular look, not under the hand: a drag's own writes read the monitor.</summary>
    private void OnLook()
    {
        if (_lease is not null && !_grabbed)
        {
            _brightness.Look();
        }
    }

    /// <summary>[S-4444] [S-21011] The wheel anywhere on the card moves the slider under the pointer, else the first; part-notches carried.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        var point = args.GetCurrentPoint(this);
        var slider = _card.LevelAt(point.Position.X, point.Position.Y);
        if (_detached || slider >= _screens.Count)
        {
            return;
        }

        var (delta, carry) = BrightnessRules.Wheel(_wheelCarry, point.Properties.MouseWheelDelta);
        _wheelCarry = carry;
        if (delta != 0)
        {
            Step(slider, Math.Clamp(_screens[slider].Level + delta, 0, 100));
        }

        args.Handled = true;
    }

    private void Step(int slider, int level)
    {
        SetLevel(slider, level);
        Lay();
    }

    /// <summary>[S-4444] The arrows, Page Up/Down, Home and End, as on Windows' slider.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || _screens.Count == 0 || BrightnessRules.Key(key, _screens[0].Level) is not { } next)
        {
            return false;
        }

        Step(0, next);
        return true;
    }

    /// <summary>Only a tile with a level to move takes the keyboard.</summary>
    public bool WantsKeys => !_detached && _screens.Count > 0;

    private void OnLanguage(Locale locale) => Lay();
}
