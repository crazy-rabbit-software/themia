using Themia.App.Services;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Ping;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1170] Round-trip time to a host, and what its probes say ([S-21381]); the host's prober is the SDK's <see cref="PingPart"/>.</summary>
internal sealed class PingMeter : PingPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    public override WidgetId Kind => new WidgetId("ping");

    public override MeterLook Look(WidgetConfig config) => MeterLook.Item;
    private string _host = string.Empty;
    private IMeterFeed? _feed;

    /// <summary>[S-18906] The host it asks in the card's title, "Ping (1.1.1.1)" (WR-77).</summary>
    public override string? Thing => _host;

    /// <summary>[S-21382] The line under the latency.</summary>
    public override string Detail(MeterReading reading) => _feed is { } feed && PingWords.Context(Strings.Current, PingHour.Read(feed.Recent, Math.Max(1, feed.Recent.Count), TimeSpan.FromSeconds(SystemCadence.PeriodSeconds(SystemSource.Ping)))) is [var line, ..] ? line : string.Empty;

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        base.Watch(hub, host);
        _feed = host;
    }

    public override void Unwatch()
    {
        base.Unwatch();
        _feed = null;
    }

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
        base.ApplyConfig(config, host);
        _host = config is IPingHost ping ? PingHosts.Effective(ping) : string.Empty;
    }
}
