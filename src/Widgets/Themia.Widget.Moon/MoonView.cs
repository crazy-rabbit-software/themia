using Themia.Core.Links;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Moon;

namespace Themia.App.Widgets;

/// <summary>[S-21260] The moon where the observer is, computed offline, on the system widgets' card (<see cref="MeterFrameView"/>, <see cref="MoonFacts"/>).</summary>
internal sealed partial class MoonView : MeterFrameView
{
    private MoonConfig _config = new();
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public MoonView(IWidgetHost host)
        : base(host)
    {
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.EffectiveLatitude, _config.EffectiveLongitude)), LinkTie.With(LinkTopics.HoveredDate, LinkKeys.Day(_now))],
            LinkTopics.HoveredPlace, LinkTopics.HoveredDate);
    }

    protected override void Start(Ticker ticker, WidgetConfig config)
    {
        _subscription ??= ticker.Subscribe(((MoonConfig)config).TickInterval, () =>
        {
            _now = DateTimeOffset.Now;
            Refresh();
        });
    }

    protected override void Apply(WidgetConfig config)
    {
        _config = (MoonConfig)config;
        Refresh();
    }

    protected override void Stop()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    /// <inheritdoc />
    protected override IReadOnlyList<string> Titles => MoonFacts.Titles(Strings.Current);

    /// <summary>[S-169] The disc is as it is seen from the place's half of the earth.</summary>
    private void Refresh() => Show(MoonFacts.Of(Strings.Current, _now, TimeZoneInfo.Local, southern: _config.EffectiveLatitude < 0));
}
