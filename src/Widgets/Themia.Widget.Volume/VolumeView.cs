using Glyphs = Themia.App.Shell.Glyphs;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Cards;
using Themia.Sdk.WinUI.Cards;
using Themia.Widget.Volume;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21013] The master level of an output device: the level's card (<see cref="VolumeCard"/>, drawn by a <see cref="LevelCardView"/>)
/// with its mute button, the outputs (a press uses one, [S-21014]) and the apps that are heard ([S-21015]) as the card has room. A click
/// elsewhere on the card opens Windows' Sound page.
/// <para>
/// [S-1220] Kept current by Core Audio's own volume notification (through the shared
/// <see cref="CoreAudio"/> worker) rather than by a poll, so the slider follows the volume keys,
/// the flyout and whatever a game just did the moment it happens. It is built so it cannot fight
/// the hand on it — while the thumb is held, snapshots leave it alone, and a dragged level is held
/// on screen until Windows confirms it.
/// </para>
/// </summary>
internal sealed partial class VolumeView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetContextActions, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => VolumeModule.Opens;

    private readonly AudioFeed _feed;
    /// <summary>[S-20056] The card's parts keep their own sides.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public bool OwnsTopEdge => true;

    private readonly LevelCardView _card;
    private readonly OpensLight _opensLight;

    /// <summary>
    /// The exact delegate instance the tile was hooked with. <c>RemoveHandler</c> matches on the delegate, so building a fresh
    /// one at teardown would unhook nothing.
    /// </summary>
    private readonly PointerEventHandler _wheel;

    private VolumeConfig _config = new();
    private IWidgetSurface? _surface;
    private AudioSnapshot? _snapshot;
    private WidgetArea _area;
    private readonly Dictionary<int, Ellipse> _rings = [];
    private readonly Dictionary<int, (Grid Lead, AppIconLead Icon)> _icons = [];
    private Dictionary<string, double> _overrides = new(StringComparer.Ordinal);

    /// <summary>[S-2732] The part of a wheel notch not spent yet (a touchpad reports a notch in pieces).</summary>
    private int _wheelCarry;

    private bool _detached;

    /// <summary>[S-11850] A sample's snapshot stands still (<see cref="ShowSampleAsync"/>): the live feed is not asked again over it.</summary>
    private bool _frozen;

    public VolumeView(IWidgetHost host)
    {
        _feed = new AudioFeed(host.Audio, OnSnapshot);
        _card = new LevelCardView((width, height, wide, bare) => VolumeCard.Of(width, height, wide, bare, Shown()), Glyphs.Speakers)
        {
            MuteLook = () => Current() is { } now
                ? (AudioLook.OutputGlyph(now.Level, now.Muted), (now.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text())
                : (Glyphs.Volume3, Str.Mixer_Mute.Text()),
            Lead = Lead,
            Presses = rows => rows == VolumeCard.Outputs && _config.AllowControl,
        };
        _card.Moved += (_, value) => OnSliderChanged(value);
        _card.HeldChanged += (_, held) => OnHeld(held);
        _card.MutePressed += () => ToggleMute();
        _card.RowPressed += (_, row) => PickDevice(Outputs().ElementAtOrDefault(row));
        Children.Add(_card);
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

    /// <summary>[S-21015] The card lays itself out in its box; whether it needs the apps that are heard follows the size.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Want();
    }

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _card.Bare = ground == WidgetGround.Transparent;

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

    /// <summary>What it asks Core Audio for: the device, and its apps while the card can say them.</summary>
    private void Want()
    {
        if (!_detached && !_frozen)
        {
            _feed.Want(new AudioWant(_config.DeviceId, Sessions: _area.IsMeasured && VolumeCard.ReadsApps(_area.Width, _area.Height, _snapshot?.Devices.Count ?? 0)));
        }
    }

    /// <summary>[S-21013] Runs on a new config and a new snapshot.</summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        Want();
        if (_snapshot?.Output is { } output)
        {
            // [S-446] Keep a dragged level until a snapshot confirms it.
            _overrides = MixerRules.ReconcileOverrides(_overrides, [new MixerRow(MixerRules.MasterKey, string.Empty, null, output.Level, output.Muted, true, false, 0)]);
        }

        // [S-1940] No device to set (none, the chosen one not connected, Core Audio not answering): why, whole, on hover.
        ToolTipService.SetToolTip(this, _snapshot?.Status switch
        {
            AudioStatus.DeviceMissing => Missing(),
            AudioStatus.NoDevice => VolumeStr.Volume_NoOutputConnected.Text(),
            AudioStatus.Unavailable => VolumeStr.WidgetsC_Volume_Unavailable.Text(),
            _ => null,
        });
        _card.Changed();
    }

    private string Missing() => VolumeStr.WidgetsC_Volume_NotConnected.Format(("device", AudioRules.DeviceName(_config.DeviceId, _snapshot?.Devices ?? [], _config.DeviceName)));

    /// <summary>[S-21014] The outputs connected, the one in use first.</summary>
    private IReadOnlyList<AudioDevice> Outputs() => VolumeCard.Order(_snapshot?.Devices ?? [], _snapshot?.Output?.Id);

    /// <summary>[S-21015] The apps that are heard.</summary>
    private IReadOnlyList<MixerRow> Heard() => PlayingApps.Heard(_snapshot?.Sessions ?? []);

    /// <summary>What the card shows now, asked for as it is laid out.</summary>
    private ShownVolume Shown()
    {
        if (_snapshot is not { } snapshot)
        {
            return new ShownVolume(null, 0, false, _config.AllowControl, string.Empty, [], []);
        }

        var now = Current();
        var status = snapshot.Status == AudioStatus.Ready && now is null ? AudioStatus.Unavailable : snapshot.Status;
        return new ShownVolume(status, now?.Level ?? 0, now?.Muted ?? false, _config.AllowControl, snapshot.Output?.Name ?? string.Empty, Outputs(), Heard(), status == AudioStatus.DeviceMissing ? Missing() : string.Empty);
    }

    /// <summary>The mark before a row: an output's ring, filled in the accent where it is the one in use; an app's icon.</summary>
    private FrameworkElement? Lead(int rows, int row)
    {
        if (rows == VolumeCard.Outputs)
        {
            if (!_rings.TryGetValue(row, out var ring))
            {
                _rings[row] = ring = new Ellipse();
            }

            var used = Outputs().ElementAtOrDefault(row)?.Id == _snapshot?.Output?.Id;
            ring.StrokeThickness = used ? FamilySpace.S1 + FamilyShape.Hairline : FamilyShape.Stroke;
            ring.Stroke = Family.Brush(used ? ColourRole.Accent : ColourRole.TextSecondary);
            return ring;
        }

        if (Heard().ElementAtOrDefault(row) is not { } app)
        {
            return null;
        }

        if (!_icons.TryGetValue(row, out var drawn))
        {
            var glyph = Family.Glyph(Glyphs.Apps);
            var lead = new Grid();
            drawn = (lead, new AppIconLead(glyph, () => this));
            lead.Children.Add(glyph);
            lead.Children.Add(drawn.Icon.Image);
            _icons[row] = drawn;
        }

        drawn.Icon.Show(app.Path);
        return drawn.Lead;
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

    /// <summary>[S-21008] The thumb taken or let go; let go, the card shows what the machine holds now (a held level stays until confirmed).</summary>
    private void OnHeld(bool held)
    {
        // A held thumb is the slider's to keep still (a snapshot never moves it); let go, the card catches up.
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
