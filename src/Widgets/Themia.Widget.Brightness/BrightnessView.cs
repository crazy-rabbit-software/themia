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
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4440] [S-21010] The display brightness (<see cref="BrightnessCard"/>, drawn by a <see cref="LevelBar"/>): the title bar says it, the body is one
/// thick bar that sets the screens the setting says.
/// <para>
/// [S-4442] It sets every display whose brightness can be set, together, or with "Only the screen it's
/// on" the display its surface is on — one window per display, so the display is the window's. It shows
/// the level of its own display, or of the first that has one. The levels come from
/// the host's brightness service (<see cref="IBrightness"/>), which hears a built-in panel change and reads a monitor again when the
/// pointer comes by; while the thumb is held a reading never moves it.
/// </para>
/// </summary>
internal sealed partial class BrightnessView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => BrightnessModule.Opens;

    /// <summary>[S-20056] The card's parts keep their own sides.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20164] The title bar's own commands.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _card.Actions;

    private readonly LevelBar _card;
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

    /// <summary>[S-17184] The level the held bar was dragged to: the value follows the hand, not the display's next answer.</summary>
    private int? _dragged;
    private bool _detached = true;

    public BrightnessView(IWidgetHost host)
    {
        _brightness = host.Brightness;
        _card = new LevelBar(host, static () => [BrightnessStr.Panels_Brightness_Label.Text(), BrightnessStr.Brightness_Screen.Text()]);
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
        _card.Attach(_surface);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as BrightnessConfig ?? new BrightnessConfig();
        _card.Use(_config.Head);
        Lay();
    }

    public void ApplySize(WidgetArea area) => _card.Size(area);

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _card.Ground = ground;

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        RemoveHandler(PointerWheelChangedEvent, _wheel);
        _opensLight.Detach();
        _card.Detach();
        PointerEntered -= OnPointerEntered;
        Strings.Changed -= OnLanguage;
        _look?.Dispose();
        _look = null;
        _lease?.Dispose();
        _lease = null;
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

    /// <summary>[S-21010] The level on screen: the held bar's, one being written, else what the card's own screen (or the first) took; null: no screen can be dimmed.</summary>
    private int? Level => BrightnessRules.Shown(Snapshot.Displays, Own(), _config.Screens) is not { } display ? null
        : _dragged ?? (_lease is null ? null : _brightness.Asked(display.Device)) ?? display.Level;

    /// <summary>[S-4440] On a new config or reading.</summary>
    private void Lay()
    {
        if (!_detached)
        {
            _card.Show(BrightnessCard.Told(new ShownBrightness(!Snapshot.Ready, Level, _config.Screens == BrightnessScreens.ThisDisplay)));
        }
    }

    /// <summary>[S-4442] Set the screens the setting says.</summary>
    private void SetLevel(int level)
    {
        if (_detached)
        {
            return;
        }

        if (_lease is null)
        {
            // A render: the made-up displays move, nothing else does.
            var dimmed = BrightnessRules.Dimmed(_preview.Displays, Own(), _config.Screens);
            _preview = _preview with { Displays = [.. _preview.Displays.Select(d => dimmed.Contains(d) ? d with { Level = level } : d)] };
            return;
        }

        _ = _brightness.Set(Own(), _config.Screens, level);
    }

    private void OnSliderChanged(double value)
    {
        var level = (int)Math.Round(value);
        if (_grabbed)
        {
            _dragged = level;
        }

        Step(level);
    }

    /// <summary>[S-21008] The bar taken or let go; let go, the card shows what the display took.</summary>
    private void OnHeld(bool held)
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

    /// <summary>[S-4444] The wheel anywhere on the card moves the bar; part-notches carried.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_detached || Level is not { } now)
        {
            return;
        }

        var (delta, carry) = BrightnessRules.Wheel(_wheelCarry, args.GetCurrentPoint(this).Properties.MouseWheelDelta);
        _wheelCarry = carry;
        if (delta != 0)
        {
            Step(Math.Clamp(now + delta, 0, 100));
        }

        args.Handled = true;
    }

    /// <summary>[S-17184] The level follows the hand, not the display's next answer.</summary>
    private void Step(int level)
    {
        SetLevel(level);
        Lay();
    }

    /// <summary>[S-4444] The arrows, Page Up/Down, Home and End, as on Windows' slider.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || Level is not { } now || BrightnessRules.Key(key, now) is not { } next)
        {
            return false;
        }

        Step(next);
        return true;
    }

    /// <summary>Only a tile with a level to move takes the keyboard.</summary>
    public bool WantsKeys => !_detached && Level is not null;

    private void OnLanguage(Locale locale)
    {
        _card.Relabel();
        Lay();
    }
}
