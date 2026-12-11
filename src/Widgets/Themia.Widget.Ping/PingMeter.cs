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

/// <summary>[S-1170] Round-trip time to a host, the reading as an item, with its graph or without ([S-6273]); the host's prober is the SDK's <see cref="PingPart"/>.</summary>
internal sealed class PingMeter : PingPart
{
    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    public override WidgetId Kind => new WidgetId("ping");

    public override MeterLook Look(WidgetConfig config) => Look((config as PingConfig)?.Style ?? PingStyle.Number);

    /// <summary>[S-6273] The drawing a style is.</summary>
    internal static MeterLook Look(PingStyle style) => style switch
    {

        PingStyle.GraphBehind => MeterLook.GraphBehind,
        PingStyle.GraphBelow => MeterLook.GraphUnder,
        _ => MeterLook.Item,
    };

    private string _host = string.Empty;
    private IMeterFeed? _feed;

    /// <summary>[S-18906] The host it asks in the item's title, "Ping (1.1.1.1)" (WR-77).</summary>
    public override string? Thing => _host;

    /// <summary>
    /// [S-17190] [S-18906] Its average and its loss over the span its graph shows ("avg 14 ms · 0% loss"), from the series the
    /// reading is read from (WR-77); a probe not answered says why instead.
    /// </summary>
    public override string Detail(MeterReading reading) => _feed is { } feed ? Values(Strings.Current, feed.Recent) : string.Empty;

    /// <summary>
    /// [S-18906] The ping item's values over <paramref name="points"/> (WR-77): the answers' average, then the share not answered;
    /// a point with no probe (a gap) counts for neither; empty before a probe.
    /// </summary>
    internal static string Values(Locale locale, IEnumerable<SeriesPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var probes = points.Where(p => p.Missed || double.IsFinite(p.First)).ToList();
        var window = new PingWindow(Math.Max(1, probes.Count));
        foreach (var point in probes)
        {
            window.Add(point.Answer);
        }

        var stats = window.Stats();
        return ReadingTexts.Values(
            stats.Average is { } average ? PingStr.Styles_Ping_Average.Format(locale, ("time", Formatting.Latency(locale, average))) : null,
            stats.Loss is { } loss ? PingStr.Styles_Ping_Loss.Format(locale, ("share", Formatting.Percent(locale, loss))) : null);
    }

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
