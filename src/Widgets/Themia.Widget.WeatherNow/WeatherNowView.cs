using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.WeatherNow;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11100] The weather's reading where the user says they are, from open-meteo: one item on its base
/// (<see cref="ItemFace"/>, as the battery's; <see cref="WeatherNowItems"/>): the sky's glyph, the kind's name over the
/// condition, how it feels and today's high and low, the temperature at its end. The readings are the weather facts card's,
/// the days the forecast's: never drawn here, at any size.
/// <para>
/// [S-7042] A reading kept through a failed refresh stays on screen and the status's problem glyph says so ([S-12481]), the
/// item's parts ending before it. With no reading the item stays, "--" at its end and why its line ([S-12813]). [S-12483] The
/// same joined or alone. The card is one item, lit under the pointer while a click opens MSN Weather ([S-16434]).
/// </para>
/// </summary>
internal sealed partial class WeatherNowView : Grid, IWidgetView, IWidgetOpens,
    IWidgetContextActions, IWidgetSizeAware, IWidgetSurfaceAware
{
    /// <inheritdoc />
    public CardOpen? Opens => WeatherNowModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end.</summary>
    private readonly KitStatus _status;

    /// <summary>[S-723] Its face: the reading as one item.</summary>
    private readonly ItemFace _item;

    /// <summary>WR-47: a real error's message base, in place of the item.</summary>
    private readonly MessageView _message = new();

    /// <summary>[S-16434] The card lit under the pointer while a click opens something (WR-13).</summary>
    private readonly OpensLight _opensLight;
    private IWidgetSurface? _surface;

    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private WeatherNowConfig _config = new();

    public WeatherNowView(IWidgetHost host)
    {
        _status = new KitStatus(host);
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);

        _item = new ItemFace(host);
        Children.Add(_item);
        Children.Add(_message);
        _status.Place(this);
        _opensLight = new OpensLight(this, () => _surface?.EditMode != true && Opens is not null);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>The card's box: the item base lays the item in it.</summary>
    public void ApplySize(WidgetArea area) => _item.Size(area);

    /// <summary>[S-730] "Refresh": the network now, past both the back-off and the cache.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : [];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as WeatherNowConfig ?? new WeatherNowConfig();
        _feed.Attach(ticker, _config.TickInterval);
        _opensLight.Attach();
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as WeatherNowConfig ?? new WeatherNowConfig();
        _feed.Cadence(_config.TickInterval);
        _feed.Reload();
    }

    public void Detach()
    {
        _opensLight.Detach();
        _feed.Detach();
    }

    /// <summary>
    /// [S-723] The reading as its item; a reading kept through a failed refresh says so by the status's problem glyph (the
    /// item's parts end before it); with none the item stays, "--" and why its line ([S-12813]).
    /// </summary>
    private void Render()
    {
        _status.StandAt(null);
        var unit = _feed.Want?.Unit ?? RegionFormat.Current.Temperature;
        if (_feed.Held is not { Value: { } reading } held)
        {
            _status.Clear();

            // WR-47: a real error is the message base in place of the item; WR-48: loading or offline keeps the item, "--".
            var fault = OnlineParts.ShowFault(_message, _feed.Status, Glyphs.Weather, _feed.Refresh);
            _item.Visibility = fault ? Visibility.Collapsed : Visibility.Visible;
            if (fault)
            {
                ToolTipService.SetToolTip(this, null);
                return;
            }

            var nothing = WeatherNowItems.Nothing(Strings.Current, OnlineParts.Caption(_feed.Status), unit);
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            _item.In(_config);
            _item.Show(nothing, new ItemDraw([], WeatherNowItems.Shape));
            return;
        }

        _message.Hide();
        _item.Visibility = Visibility.Visible;
        _status.Show(OnlineParts.Problems(held), busy: false);
        var item = WeatherNowItems.Item(Strings.Current, reading, unit);
        ToolTipService.SetToolTip(this, item.Tooltip);
        _item.In(_config);
        _item.Show(item, new ItemDraw([], WeatherNowItems.Shape));
    }
}
