using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.WeatherNow;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21190] What it is like out, and the coming hours, on the system widgets' card (<see cref="MeterFrameView"/>): the reading from one answer, the
/// hours from the weather graphs' (<see cref="WeatherNowFacts"/>). A card whose hours are not held keeps their place.
/// </summary>
internal sealed partial class WeatherNowView : MeterFrameView, IWidgetLookAware
{
    /// <summary>How often it reads the clock again: a wet hour begins, "now" moves on.</summary>
    private static readonly TimeSpan Often = TimeSpan.FromMinutes(5);

    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private readonly SkyFeed<HoursInterest, WeatherHours> _hours;
    private readonly TextRuler _ruler = new();
    private readonly IWidgetHost _host;
    private WeatherNowConfig _config = new();

    /// <summary>[S-24821] The type its facts were measured in; null before there were any.</summary>
    private TypeLook? _type;

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    public WeatherNowView(IWidgetHost host)
        : base(host)
    {
        _host = host;
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Hours, host.Weather.Show),
            () => _config.HoursInterest(_config.TickInterval),
            Render);
        Icons = (glyph, side) => Family.Glyph(glyph ?? Glyphs.Weather, side, ColourRole.TextPrimary);
    }

    /// <inheritdoc />
    public override CardOpen? Opens => WeatherNowModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-730] "Refresh": the network now, past both the back-off and the cache. [S-24078] Its icon is of the same place, [S-24100] on Use my location where the device is.</summary>
    protected override IReadOnlyList<WidgetAction> Lines =>
        !_config.HasLocation ? []
            : [Again, DeskThingLines.Action(_host, _config.UseDeviceLocation ? DeskThings.WeatherHere(Strings.Current) : DeskThings.Weather(_config.LocationName, _config.Latitude!.Value, _config.Longitude!.Value))];

    private WidgetAction Again => new(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh);

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _feed.Attach(ticker, Often);
        _hours.Attach(ticker, _config.TickInterval);
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _hours.Reload();
        _feed.Reload();
    }

    protected override void Stop()
    {
        _feed.Detach();
        _hours.Detach();
    }

    private void Refresh()
    {
        _hours.Refresh();
        _feed.Refresh();
    }

    /// <summary>[S-11101] The sky in words; without a reading the subject.</summary>
    protected override IReadOnlyList<string> Titles => _feed?.Held?.Value is { } reading ? WeatherNowFacts.Titles(Strings.Current, reading.Code) : [WeatherNowStr.WeatherNow_Title.Text()];

    /// <inheritdoc />
    public void ApplyLook(Microsoft.UI.Xaml.Media.FontFamily? font)
    {
        if (_type is { } measured && !ReferenceEquals(measured, FamilyLook.Type))
        {
            Render();
        }
    }

    private void Render()
    {
        if (_feed.Held is not { Value: { } reading } held)
        {
            Lead = null;
            ShowNothing(_feed.Status, Refresh);
            return;
        }

        var sky = new NowSky(reading, _hours.Held?.Value, _feed.Want?.Unit ?? RegionFormat.Current.Temperature, _pinned ?? DateTimeOffset.Now, TimeZoneInfo.Local, Strings.Current);
        Lead = Family.Glyph(WeatherNowRound.Sky(sky, reading.Code, sky.Now), FamilyShape.Icon, ColourRole.TextPrimary);
        _type = FamilyLook.Type;
        Show(WeatherNowFacts.Of(sky, (text, step) => _ruler.Wide(text, MeterSteps.Of(step)), OnlineParts.Since(held)), OnlineParts.Problems(held));
    }
}
