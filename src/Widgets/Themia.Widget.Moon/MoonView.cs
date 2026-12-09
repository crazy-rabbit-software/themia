using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11120] The moon where the observer is, computed offline: one item of the item base (<see cref="ItemFace"/>, as
/// the battery's; <see cref="MoonLayout.Item"/>): the moon drawn at its phase as its lead (<see cref="SkyMoonDisc"/>, mirrored
/// for a southern observer and a role lower while below the horizon, [S-169]), the phase's name, the next full or new moon,
/// how much is lit at its end and as its bar. The rise and set are the moon times' atom.
/// </summary>
internal sealed partial class MoonView : Grid, IWidgetView, IWidgetSizeAware
{
    /// <summary>[S-11120] The moon at its phase: the item's own picture, in its lead's slot.</summary>
    private readonly SkyMoonDisc _disc = new();

    private readonly ItemFace _face;

    private MoonConfig _config = new();

    private Ticker? _ticker;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public MoonView(IWidgetHost host)
    {
        // [S-11120] The moon at the item's glyph size (28), centred in its lead's slot.
        _disc.Resize(FamilyType.Big28.FontSize);
        _disc.Root.HorizontalAlignment = HorizontalAlignment.Center;
        _disc.Root.VerticalAlignment = VerticalAlignment.Center;
        _face = new ItemFace(host);
        _face.List.Lead = (lead, side) => lead.Key == MoonLayout.LeadKey ? Own() : null;

        // [S-11120] WR-13: the card opens nothing (no OpensLight), so its one item lights under the pointer as a list's does.
        _face.List.LightsItems = true;

        Children.Add(_face);
    }

    /// <summary>The disc in a holder of the slot's size (a picture leaves its old holder first).</summary>
    private Grid Own()
    {
        (_disc.Root.Parent as Panel)?.Children.Remove(_disc.Root);
        return new Grid { Children = { _disc.Root } };
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;

        // [S-1110] The texts follow the app's language. A static event: Detach unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale) => Refresh();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MoonConfig ?? new MoonConfig();

        // One cadence for good: the config cannot change it, so subscribe once.
        _subscription ??= _ticker?.Subscribe(_config.TickInterval, Tick);
        Refresh();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Tick()
    {
        _now = DateTimeOffset.Now;
        Refresh();
    }

    /// <summary>The card's word on its room: the item's.</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>Recompute the readout. Called on a tick, a config change and a language change.</summary>
    private void Refresh()
    {
        var latitude = _config.EffectiveLatitude;
        var longitude = _config.EffectiveLongitude;
        var up = SkyPath.PositionOf(MoonPhase.SublunarPoint(_now), latitude, longitude).Up;
        _disc.Update(MoonPhase.At(_now).Phase, latitude < 0, up);

        var item = MoonLayout.Item(Strings.Current, _now, TimeZoneInfo.Local);
        ToolTipService.SetToolTip(this, item.Tooltip);
        _face.Show(item, new ItemDraw([], MoonLayout.Shape));
    }
}
