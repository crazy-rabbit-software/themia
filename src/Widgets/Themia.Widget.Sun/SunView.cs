using Themia.Core.Links;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Sun;

namespace Themia.App.Widgets;

/// <summary>[S-21250] The sun where the observer is, computed offline, on the system widgets' card (<see cref="MeterFrameView"/>, <see cref="SunFacts"/>).</summary>
internal sealed partial class SunView : MeterFrameView
{
    private SunConfig _config = new();
    private SunSky? _sky;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public SunView(IWidgetHost host)
        : base(host)
    {
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.EffectiveLatitude, _config.EffectiveLongitude)), LinkTie.With(LinkTopics.HoveredDate, LinkKeys.Day(_now))],
            LinkTopics.HoveredPlace, LinkTopics.HoveredDate);
    }

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _subscription ??= ticker.Subscribe(((SunConfig)config).TickInterval, () =>
        {
            _now = DateTimeOffset.Now;
            Refresh();
        });
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (SunConfig)config;
        Refresh();
    }

    protected override void Stop()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    /// <inheritdoc />
    protected override IReadOnlyList<string> Titles => SunFacts.Titles(Strings.Current, _sky?.Next?.Kind);

    private void Refresh()
    {
        _sky = SunSky.Of(_now, _config.EffectiveLatitude, _config.EffectiveLongitude);
        Show(SunFacts.Of(Strings.Current, _sky, TimeZoneInfo.Local));
    }
}
