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
/// [S-3900] One quick setting as a whole widget, a Windows 11 quick-settings tile: Wi-Fi, Bluetooth,
/// airplane mode, energy saver, night light, rotation lock, do not disturb, sound, microphone, spatial
/// sound, mono audio, color filters, game mode. One view for the one kind, parameterised by the toggle its config
/// targets ([S-16700]: the Toggles line; a new target lets go of the old source and follows the new one).
/// <para>
/// <b>The tile is the switch</b> ([S-3904]): accent-filled while on, the Windows 11 subtle fills on hover
/// and press while off, dimmed with the reason in the tooltip where it cannot be switched. As with the
/// power widgets it is not a <see cref="Button"/>: in edit mode the press belongs to the card. The state
/// comes from one shared source per toggle (<see cref="IWidgetHost.Toggles"/>, the host's) that follows Windows' own
/// notifications; the clicks go through <see cref="ToggleGate"/> ([S-3905]). A debug render never
/// touches the machine ([S-1251]): it shows a made-up reading.
/// </para>
/// <para>
/// <b>Styles</b> ([S-3916]): the button ([S-18657], the family's Tile block) in its looks tile and round ([S-6715]), and
/// [S-16706] Switch, the thin row item with its switch (<see cref="QuickToggleFace"/>). Only the drawing differs; the whole
/// slot stays the hit target in every style (the switch a second way in), so the click gate, the keys and edit mode are one
/// path. On the thin row the card lights as the one item under the pointer (<see cref="LinkLook.Opens"/>, WR-92).
/// </para>
/// </summary>
public sealed partial class QuickToggleView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetButton, IWidgetSizeAware, IWidgetCorners
{
    /// <summary>[S-5700] The button owns its top edge, padded by itself; [S-16706] the thin row stands under the card's.</summary>
    public bool OwnsTopEdge => !_thin;

    private const string Scope = "toggles";

    private QuickToggle _toggle = QuickToggle.Wifi;
    private readonly IWidgetHost _host;
    private readonly TileBlock _tile = new() { Padding = Family.Inset };

    /// <summary>[S-16706] The Switch style's item on the thin row.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-16706] Whether the style is the thin row (Switch) rather than the button.</summary>
    private bool _thin;
    private ToggleGate _switch = new();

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
        _face = new ItemFace(host) { Visibility = Visibility.Collapsed };
        _face.In(new FixedBase(ItemBase.Thin));
        Children.Add(_tile);
        Children.Add(_face);

        // The whole slot is hit-testable, edge to edge: the tile is the switch.
        Background = Family.Brush(ColourRole.Clear);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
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

        // [S-15742] What the tile shows under the pointer and pressed, for the renders' --hover and --pressed (WR-13): the
        // same fill the pointer's own handlers paint, the whole tile lit.
        PointerPreview.Register(this, pressed =>
        {
            _hover = !Inert && Reading.CanSwitch;
            _pressed = pressed && _hover;
            Paint();
        }, at => CardItem.Holds(this, at));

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

    /// <summary>[S-16700] [S-3916] The target (its Toggles line) and the style: the Tile block's look, or the thin row.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        if (!_detached && Targeted(config) is var target && target != _toggle)
        {
            _toggle = target;
            Follow();
        }

        var look = config is QuickToggleConfig { Style: var chosen } toggle && Enum.IsDefined(chosen) ? toggle.Look : TileLook.Tile;
        _thin = look is null;
        _tile.Look = look ?? TileLook.Tile;
        _tile.Visibility = _thin ? Visibility.Collapsed : Visibility.Visible;
        _face.Visibility = _thin ? Visibility.Visible : Visibility.Collapsed;
        Lay();
    }

    /// <summary>[S-11882] The tile's box: the glyph and its words grow with it.</summary>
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

        _lease?.Dispose();
        _lease = null;
    }

    private ToggleReading Reading => _lease?.Reading ?? _preview;

    // ---- layout ------------------------------------------------------------------------------

    /// <summary>
    /// [S-3906] [S-11882] The Tile block in the card's inset, centred in its box: the glyph on the step the
    /// box holds above the name and the state line (<see cref="TileRules.Face"/>), both planned whatever
    /// they say so switching moves nothing. A box with no room for the words is the glyph alone (the name
    /// is the tooltip, the state the fill). [S-16706] The thin row is laid by its base: only drawn again.
    /// </summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        if (_thin)
        {
            Paint();
            return;
        }

        var natural = TileRules.Sizing(_tile.Look, stateLine: false).Natural;
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height) : (natural.Width, natural.Height);
        // [S-17151] The name alone, no On/Off line under it in any look (owner, 2026-11-23: "from the toggles and the buttons
        // remove the on/off text in general"): the fill, the circle or the switch says the state, the tooltip in words.
        var locale = Strings.Current;
        var plan = TileBlock.Plan(QuickToggleRules.Name(locale, _toggle), [], width - (2 * FamilySpace.Inset));
        var face = TileRules.Face(width, height, stateLine: false, nameLines: plan.NameLines, nameWidth: plan.Width, stateLines: 0);
        // [S-12806] A box too small for the family's inset gives it up round the glyph.
        _tile.Padding = new Thickness(face.Inset);
        _tile.Use(face.Glyph, width - (2 * FamilySpace.Inset), label: face.Texted, state: false, face.Name, face.State, face.Mark, plan.Width, 0);
        Paint();
    }

    /// <summary>[S-15764] What the state line says now.</summary>
    private string StateNow(Locale locale) => QuickToggleRules.StateLine(locale, _switch.Look(Reading), _switch.Refused);

    /// <summary>The whole look from the reading, the switch on its way and the pointer.</summary>
    private void Paint()
    {
        if (_detached)
        {
            return;
        }

        var locale = Strings.Current;
        var reading = Reading;
        var look = _switch.Look(reading);
        var live = look is ToggleLook.On or ToggleLook.Off;

        var pointed = !live ? ItemState.Rest : _pressed ? ItemState.Pressed : _hover ? ItemState.Hover : ItemState.Rest;
        if (_thin)
        {
            // [S-16706] The item on the thin row; the card lit as that one item under the pointer (WR-92: only while a click acts).
            _face.Show(QuickToggleFace.Item(locale, _toggle, reading, look, _switch.Refused, OnSwitch), new ItemDraw([], QuickToggleFace.Shape));
            LinkLook.Opens(this, Inert ? ItemState.Rest : pointed);
        }
        else
        {
            _tile.Show(QuickToggleRules.Glyph(_toggle, on: look != ToggleLook.Off), QuickToggleRules.Name(locale, _toggle), StateNow(locale), QuickToggleRules.Tile(look));
            _tile.Face(pointed);
        }

        var tooltip = QuickToggleRules.Tooltip(locale, _toggle, reading, look, _switch.Refused);
        ToolTipService.SetToolTip(this, tooltip);
        AutomationProperties.SetHelpText(this, tooltip);
        AutomationProperties.SetItemStatus(this, QuickToggleRules.StateText(locale, look));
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
        _hover = Hovers(e);
        Paint();
    }

    /// <summary>[S-20520] Whether the pointer is on something a click acts on: in a card taller than its thin row, on the row.</summary>
    private bool Hovers(PointerRoutedEventArgs e) => !Inert && Reading.CanSwitch && CardItem.Holds(this, e);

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
        Paint();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (Inert || !Reading.CanSwitch || !CardItem.Holds(this, e) || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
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

        _switch.Settled(done);
        if (!done)
        {
            Log.Warn(Scope, $"Windows did not switch {_toggle} {(on ? "on" : "off")}");
        }

        Paint();
    }

    /// <summary>[S-16706] The item's switch flipped: the same click as a press on the card, never in edit mode.</summary>
    private void OnSwitch()
    {
        if (Inert)
        {
            Paint();
            return;
        }

        _ = PressAsync();
    }

    /// <summary>The shared source moved; on this view's thread.</summary>
    private void OnChanged() => Paint();

    /// <summary>[S-1110] The name and the state again, in the new language.</summary>
    private void OnLanguage(Locale locale)
    {
        AutomationProperties.SetName(this, QuickToggleRules.Name(_toggle));
        Lay();
    }
}

/// <summary>[S-16706] [S-17403] A single item drawn on the one base the view's style decides: no shared base line, no tile value.</summary>
internal sealed class FixedBase(ItemBase on) : IItemBase
{
    public ItemBase Base { get; set; } = on;

    bool IItemBase.OffersBase => false;

    public ReadoutText? TileWidest(Locale locale) => null;
}
