using Glyphs = Themia.App.Shell.Glyphs;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Volume;

namespace Themia.App.Widgets;

/// <summary>
/// [S-19750] The master level of an output device as one item of the bases (<see cref="VolumeFace"/>, drawn by an
/// <see cref="ItemFace"/> in its style's base): the speaker in its state as the lead (a press mutes), the title over the slider
/// part on the row item ([S-19740]), on one line with it on the thin row, the level as the value; the tile shows the level and its
/// bar. A click elsewhere on the card opens Windows' Sound page.
/// <para>
/// [S-1220] Kept current by Core Audio's own volume notification (through the shared
/// <see cref="CoreAudio"/> worker) rather than by a poll, so the slider follows the volume keys,
/// the flyout and whatever a game just did the moment it happens. It is built so it cannot fight
/// the hand on it — while the thumb is held, snapshots leave it alone, and a dragged level is held
/// on screen until Windows confirms it.
/// </para>
/// <para>
/// [S-2731] Muted, the level is drawn in the disabled role and the speaker crossed out; the slider stands at 0.
/// </para>
/// </summary>
internal sealed partial class VolumeView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetContextActions
{
    /// <inheritdoc />
    public CardOpen? Opens => VolumeModule.Opens;

    private readonly AudioFeed _feed;
    private readonly ItemFace _face;
    private readonly OpensLight _opensLight;

    /// <summary>
    /// The exact delegate instance the tile was hooked with. <c>RemoveHandler</c> matches on the delegate, so building a fresh
    /// one at teardown would unhook nothing.
    /// </summary>
    private readonly PointerEventHandler _wheel;

    private VolumeConfig _config = new();
    private IWidgetSurface? _surface;
    private AudioSnapshot? _snapshot;
    private Dictionary<string, double> _overrides = new(StringComparer.Ordinal);

    /// <summary>[S-2732] The part of a wheel notch not spent yet (a touchpad reports a notch in pieces).</summary>
    private int _wheelCarry;

    private bool _detached;

    /// <summary>[S-11850] A sample's snapshot stands still (<see cref="ShowSampleAsync"/>): the live feed is not asked again over it.</summary>
    private bool _frozen;

    public VolumeView(IWidgetHost host)
    {
        _feed = new AudioFeed(host.Audio, OnSnapshot);
        FlowDirection = FlowDirection.LeftToRight;
        _face = new ItemFace(host);
        Children.Add(_face);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true);

        // [S-2732] The wheel anywhere on the card, not only over the slider's track. A clear background makes the card's empty
        // room hit-testable, so the wheel lands there too.
        _wheel = OnWheel;
        AddHandler(PointerWheelChangedEvent, _wheel, true);
        Background = Family.Brush(ColourRole.Clear);
    }

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        _feed.Preview = surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        // [S-1220] No ticker: the level moves when Core Audio says it moved.
        _detached = false;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _opensLight.Attach();
        ApplyConfig(config);
    }

    /// <summary>The box only: what the card shows does not change with it ([S-2438]).</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>[S-1110] The next lay-out re-reads every text.</summary>
    private void OnLanguage(Locale locale) => Lay();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as VolumeConfig ?? new VolumeConfig();
        Lay();
    }

    /// <inheritdoc />
    public IReadOnlyList<WidgetAction> ContextActions => _config.DeviceId is null
        ? []
        : [new WidgetAction(Glyphs.Speakers, VolumeStr.WidgetsC_Volume_FollowDefault.Text(), () => PickDevice(null))];

    private void OnSnapshot(AudioSnapshot snapshot)
    {
        if (_detached)
        {
            return;
        }

        _snapshot = snapshot;
        Lay();
    }

    /// <summary>The level on screen: a dragged one Windows has not confirmed yet, else the device's.</summary>
    private (double Level, bool Muted)? Current()
    {
        if (_snapshot?.Output is not { } output)
        {
            return null;
        }

        return _overrides.TryGetValue(MixerRules.MasterKey, out var held)
            ? (held, output.Muted && held <= 0)
            : (output.Level, output.Muted);
    }

    /// <summary>[S-2730] Runs on a new area, a new config and a new snapshot.</summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        if (!_frozen)
        {
            _feed.Want(new AudioWant(_config.DeviceId, Sessions: false));
        }

        if (_snapshot is not { } snapshot)
        {
            // Until Core Audio first answers: the face with "--" beside the disabled slider, no reason ([S-12813]).
            Show(VolumeFace.Item(null, muted: false, canSet: false, null, () => ToggleMute(), OnSliderChanged, OnHeld));
            return;
        }

        if (snapshot.Status != AudioStatus.Ready || snapshot.Output is null)
        {
            // [S-1940] No device to set (none, the chosen one not connected, Core Audio not answering): the face stays (WR-48),
            // the speaker and the slider disabled at the middle ([S-1941]), "--", the reason on hover.
            var reason = snapshot.Status switch
            {
                AudioStatus.DeviceMissing => VolumeStr.WidgetsC_Volume_NotConnected.Format(("device", AudioRules.DeviceName(_config.DeviceId, snapshot.Devices, _config.DeviceName))),
                AudioStatus.NoDevice => VolumeStr.WidgetsC_Volume_NoDevice.Text(),
                _ => VolumeStr.WidgetsC_Volume_Unavailable.Text(),
            };
            Show(VolumeFace.Item(null, muted: false, canSet: false, reason, () => ToggleMute(), OnSliderChanged, OnHeld));
            return;
        }

        // [S-446] Keep a dragged level until a snapshot confirms it.
        var master = new MixerRow(MixerRules.MasterKey, string.Empty, null, snapshot.Output.Level, snapshot.Output.Muted, true, false, 0);
        _overrides = MixerRules.ReconcileOverrides(_overrides, [master]);

        if (Current() is not { } level)
        {
            return;
        }

        // Read-only is a state of the controls, not a reason to hide them: a greyed slider still shows the level, and a card
        // that drops its slider when control is switched off looks like a different widget.
        Show(VolumeFace.Item(level.Level, level.Muted, _config.AllowControl, null, () => ToggleMute(), OnSliderChanged, OnHeld));
    }

    /// <summary>[S-19750] The item on its style's base; the card's tooltip its words.</summary>
    private void Show(Item item)
    {
        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
        _face.In(_config);
        _face.Show(item, VolumeFace.Draw(Strings.Current));
    }

    // ---- writes -------------------------------------------------------------------------------

    private void SetLevel(double level)
    {
        if (_detached || !_config.AllowControl || Current() is not { } current)
        {
            return;
        }

        _overrides[MixerRules.MasterKey] = level;

        // Moving a muted endpoint above silence unmutes it, which is what the volume flyout does
        // and what anybody dragging a slider expects.
        if (current.Muted && level > 0)
        {
            _feed.SetMute(MixerRules.MasterKey, false);
        }

        _feed.SetLevel(MixerRules.MasterKey, level);
    }

    /// <summary>[S-1226] [S-2732] A step from where the slider shows now (a muted tile steps up from silence).</summary>
    private bool Step(int delta)
    {
        if (_detached || !_config.AllowControl || Current() is not { } current)
        {
            return false;
        }

        SetLevel(AudioRules.Step(current.Muted ? 0 : current.Level, delta));
        Lay();
        return true;
    }

    private bool ToggleMute()
    {
        if (_detached || !_config.AllowControl || Current() is not { } current)
        {
            return false;
        }

        _feed.SetMute(MixerRules.MasterKey, !current.Muted);
        return true;
    }

    /// <summary>[S-19740] The thumb taken or let go; let go, the card shows what the machine holds now (a held level stays until confirmed).</summary>
    private void OnHeld(bool held)
    {
        // A held thumb is the base's to keep still (a snapshot never moves it); let go, the card catches up.
        if (!held)
        {
            Lay();
        }
    }

    private void OnSliderChanged(double value)
    {
        SetLevel(VolumeRules.Scalar(value));

        // [S-17225] The level follows the hand: the held level is what Current() gives now.
        Lay();
    }

    /// <summary>[S-2732] One arrow step per notch, carrying a touchpad's part-notches to the next event.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_detached || !_config.AllowControl || Current() is null)
        {
            return;
        }

        var (delta, carry) = AudioRules.Wheel(_wheelCarry, args.GetCurrentPoint(this).Properties.MouseWheelDelta);
        _wheelCarry = carry;

        if (delta != 0)
        {
            Step(delta);
        }

        // Taken even for a part-notch: the tile is the volume, so the wheel over it is too.
        args.Handled = true;
    }

    // ---- keys ([S-1226], [S-2733]) ---------------------------------------------------------------

    public bool HandleKey(WidgetKey key)
    {
        var action = AudioRules.VolumeKey(key);

        return action.Kind switch
        {
            AudioKeyKind.Step => Step(action.Delta),
            AudioKeyKind.ToggleMute => ToggleMute(),
            _ => false,
        };
    }

    // ---- following the default ([S-1222]) ----------------------------------------------------

    /// <summary>
    /// [S-1614] A pick makes the device Windows' default and the tile keeps following the default;
    /// when Windows refuses, the tile binds to the device and says why ([S-1616]).
    /// </summary>
    private async void PickDevice(AudioDevice? device)
    {
        if (_surface is not { IsPreview: false } surface)
        {
            return;
        }

        try
        {
            if (await _feed.PickAsync(device, _config.DeviceId, _config.DeviceName, _snapshot?.DefaultId) is not { } after || _detached)
            {
                return;
            }

            _config.DeviceId = after.DeviceId;
            _config.DeviceName = after.DeviceName;
            _overrides.Clear();
            surface.RequestSave();
            Lay();

            if (after.Notice is { } notice)
            {
                // [S-1616]/[S-880] Said once, as a notice: the widget is bound now, nothing to answer.
                Themia.App.Services.Notices.Warning(VolumeStr.WidgetsC_Volume_DefaultNotChanged.Text(), notice);
            }
        }
        catch (Exception ex)
        {
            Themia.Core.Diagnostics.Log.Error("audio", "the volume tile could not change its device", ex);
        }
    }

    public void Detach()
    {
        _detached = true;
        Strings.Changed -= OnLanguage;

        RemoveHandler(PointerWheelChangedEvent, _wheel);
        _opensLight.Detach();
        _feed.Dispose();
    }
}
