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
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4440] [S-19755] The display brightness as one item of the bases (<see cref="BrightnessFace"/>, drawn by an
/// <see cref="ItemFace"/> in its style's base): the sun, the title over the slider part on the row item ([S-19740]), on one line
/// with it on the thin row, the level as the value; the tile shows the level and its bar. No display names.
/// <para>
/// [S-4442] It sets every display whose brightness can be set, together, or with "Only the screen it's
/// on" the display its surface is on — one window per display, so the display is the window's. It shows
/// the level of its own display, or of the first that has one. The levels come from
/// the host's brightness service (<see cref="IBrightness"/>), which hears a built-in panel change and reads a monitor again when the
/// pointer comes by; while the thumb is held a reading never moves it.
/// </para>
/// </summary>
internal sealed partial class BrightnessView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys
{
    /// <inheritdoc />
    public CardOpen? Opens => BrightnessModule.Opens;

    private readonly ItemFace _face;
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

    /// <summary>[S-17184] The level the held thumb was dragged to: the value follows the hand, not the display's next answer.</summary>
    private int? _dragged;
    private bool _detached = true;

    public BrightnessView(IWidgetHost host)
    {
        _brightness = host.Brightness;
        _face = new ItemFace(host);
        Children.Add(_face);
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

    /// <summary>The box only: what the card shows does not change with it ([S-2438]).</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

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

    /// <summary>The level on screen: one being written, else what the display took; null where it shows none.</summary>
    private int? Level()
    {
        if (BrightnessRules.Shown(Snapshot.Displays, Own(), _config.Screens) is not { } shown)
        {
            return null;
        }

        return (_lease is null ? null : _brightness.Asked(shown.Device)) ?? shown.Level;
    }

    /// <summary>[S-4440] On a new area, config or reading.</summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        var snapshot = Snapshot;
        if (!snapshot.Ready)
        {
            // Not looked at yet: never a wrong level (§11), the default ([S-12813]): "--" and the slider disabled at the middle.
            Show(BrightnessFace.Item(null, null, OnSliderChanged, OnHeld));
            return;
        }

        // [S-4445] [S-1940] Nothing to set (no display has a brightness, or not the one this is on): the same face, disabled at
        // the middle ([S-1941]), the reason on hover.
        var level = Level();
        var reason = level is not null ? null
            : snapshot.Displays.Count == 0 ? BrightnessStr.Panels_Brightness_None.Text() : BrightnessStr.Panels_Brightness_OwnNone.Text();
        Show(BrightnessFace.Item(level is null ? null : _grabbed && _dragged is { } dragged ? dragged : level, reason, OnSliderChanged, OnHeld));
    }

    /// <summary>[S-19755] The item on its style's base; the card's tooltip its words.</summary>
    private void Show(Themia.Sdk.Items.Item item)
    {
        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
        _face.In(_config);
        _face.Show(item, BrightnessFace.Draw(Strings.Current));
    }

    private void SetLevel(int level)
    {
        if (_detached)
        {
            return;
        }

        if (_lease is null)
        {
            // A debug render: the made-up displays move, nothing else does.
            var dimmed = BrightnessRules.Dimmed(_preview.Displays, Own(), _config.Screens);
            _preview = _preview with { Displays = [.. _preview.Displays.Select(d => dimmed.Contains(d) ? d with { Level = level } : d)] };
            return;
        }

        _ = _brightness.Set(Own(), _config.Screens, level);
    }

    private void OnSliderChanged(double value)
    {
        var level = (int)Math.Round(value);
        _dragged = level;
        SetLevel(level);

        // [S-17184] The level follows the hand, not the display's next answer.
        Lay();
    }

    /// <summary>[S-19740] The thumb taken or let go; let go, the card shows what the display took.</summary>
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

    /// <summary>[S-4444] The wheel anywhere on the tile, part-notches carried.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_detached || Level() is not { } level)
        {
            return;
        }

        var (delta, carry) = BrightnessRules.Wheel(_wheelCarry, args.GetCurrentPoint(this).Properties.MouseWheelDelta);
        _wheelCarry = carry;
        if (delta != 0)
        {
            Step(Math.Clamp(level + delta, 0, 100));
        }

        args.Handled = true;
    }

    private void Step(int level)
    {
        SetLevel(level);
        Lay();
    }

    /// <summary>[S-4444] The arrows, Page Up/Down, Home and End, as on Windows' slider.</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || Level() is not { } level || BrightnessRules.Key(key, level) is not { } next)
        {
            return false;
        }

        Step(next);
        return true;
    }

    /// <summary>Only a tile with a level to move takes the keyboard.</summary>
    public bool WantsKeys => !_detached && Level() is not null;

    private void OnLanguage(Locale locale) => Lay();
}
