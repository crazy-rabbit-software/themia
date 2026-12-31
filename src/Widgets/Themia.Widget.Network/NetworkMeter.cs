using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Network;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1193] [S-1194] What a network reading says of the throughput.</summary>
internal enum NetworkRole
{
    /// <summary>Download and upload, each for itself.</summary>
    Both,

    Download,

    Upload,
}

/// <summary>
/// [S-1193] [S-1194] The three network readings as the meters' facts: how fast is it going, and what goes over which connection. One source for
/// the three kinds, their role handed in; the throughput's series (download first, upload second) is the chosen adapter's or every counted one's.
/// </summary>
internal sealed class NetworkMeter(NetworkRole role) : MeterSource
{
    private string? _adapter;
    private string? _adapterName;
    private readonly WatchSlot<IReadOnlyDictionary<string, string>> _addresses = new();
    private readonly WatchSlot<ThroughputSample?> _traffic = new();
    private ISystemFeeds? _hub;
    private bool _measured;
    private bool _addressed;

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => NetworkReadingModule.Opens;

    /// <summary>[S-24068] The traffic, both ways, as a desktop icon.</summary>
    public override DeskThing? Icon(WidgetConfig config) => role == NetworkRole.Both ? DeskThings.Of(Strings.Current, DeskReading.Network, _adapter) : null;

    public override WidgetId Kind => new(role switch
    {
        NetworkRole.Download => "networkDownload",
        NetworkRole.Upload => "networkUpload",
        _ => "network",
    });

    /// <summary>[S-1124] A rate stands against its own peak, never under 1 KB/s, as the hub's series says.</summary>
    public override ChartScale Scale => ChartScale.Peak(Sources.NetworkChartFloor);

    public override bool CountsBytes => true;

    /// <summary>"Network", "Download", "Upload": what it measures, not the add page's longer name.</summary>
    public override string ReadingName => role switch
    {
        NetworkRole.Download => Str.Details_Network_Download.Text(),
        NetworkRole.Upload => Str.Details_Network_Upload.Text(),
        _ => base.ReadingName,
    };

    /// <summary>[S-18905] The chosen adapter in the title, "Network (Wi-Fi)" (WR-77); none on Automatic.</summary>
    public override string? Thing => AdapterThing(_adapter, _adapterName);

    /// <summary>[S-18905] The adapter's name as last seen where one is chosen; null on Automatic or without a name.</summary>
    internal static string? AdapterThing(string? adapter, string? name)
        => NetworkAdapterRules.Normalise(adapter) is null || string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    public override IReadOnlyList<string> Titles =>
    [
        ReadingTitle,
        .. Thing is null ? Array.Empty<string>() : [ReadingName],
        (role switch
        {
            NetworkRole.Download => NetworkStr.Styles_Network_Down,
            NetworkRole.Upload => NetworkStr.Styles_Network_Up,
            _ => NetworkStr.Styles_Network_Short,
        }).Text(),
    ];

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
        (_adapter, _adapterName) = config is NetworkReadingConfig reading ? (reading.Adapter, reading.AdapterName) : (null, null);
        (_measured, _addressed) = config is NetworkReadingConfig { Shown.Count: > 0 } picked ? (true, picked.Addressed) : (false, false);
        WatchFacts();
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _hub = hub;
        WatchFacts();
    }

    public override void Unwatch()
    {
        _hub = null;
        _addresses.Release();
        _traffic.Release();
    }

    /// <summary>[S-24835] The adapters and their addresses, only while a metric out of them is on the card.</summary>
    private void WatchFacts()
    {
        if (!_addressed)
        {
            _addresses.Release();
        }
        else if (_hub is { } hub)
        {
            _addresses.Hold(hub, Sources.LocalAddresses, static _ => { });
        }

        if (!_measured)
        {
            _traffic.Release();
        }
        else if (_hub is { } hub)
        {
            _traffic.Hold(hub, Sources.Network, static _ => { });
        }
    }

    /// <summary>[S-24835] One of the connection's facts, as its own card says it.</summary>
    public override FactCard? Metric(MeterTold told, string key)
    {
        ArgumentNullException.ThrowIfNull(told);
        return _hub is { } hub && _traffic.HasValue
            ? NetworkCards.Of(told.Locale, key, new NetworkRead(_traffic.Value, _addresses.HasValue ? _addresses.Value : new Dictionary<string, string>(), new PublicAddressReading(PublicAddressState.Off), _adapter, _adapterName) { Running = hub.Now - hub.Started })
            : null;
    }

    /// <summary>[S-1195] The download's and the upload's span, out of the one series; the one span of a single direction.</summary>
    public override int SpanCount => role == NetworkRole.Both ? 2 : 1;

    public override double SpanValue(SeriesPoint point, int index) => role == NetworkRole.Upload || index == 1 ? point.Second : point.First;

    /// <summary>[S-1195] The rate its chart stands for: a single direction's own, the faster of the two for both.</summary>
    public override double GraphValue(SeriesPoint point) => role switch
    {
        NetworkRole.Upload => point.Second,
        NetworkRole.Both when point.Second > point.First => point.Second,
        _ => point.First,
    };

    /// <summary>[S-11912] A point as the reading writes it.</summary>
    public override string? ValueAt(SeriesPoint point) => GraphValue(point) is var value && double.IsFinite(value) ? MeterWords.Rate(value) : null;

    public override MeterFacts Say(MeterTold told)
    {
        var facts = Say(told.Locale, role, Titles[0], told.Reading, told.Spans);
        return role == NetworkRole.Both ? facts : facts with { ShortTitles = [.. Titles.Skip(1)] };
    }

    /// <summary>[S-1193] [S-1194] The facts of a throughput: both directions, or the one the kind is about.</summary>
    internal static MeterFacts Say(Locale locale, NetworkRole role, string title, MeterReading reading, IReadOnlyList<MeterSpan> spans)
    {
        ArgumentNullException.ThrowIfNull(spans);
        if (role != NetworkRole.Both)
        {
            return One(locale, new Way(locale, role == NetworkRole.Upload, reading), title, reading, spans[0]);
        }

        return new MeterFacts(title, MeterWord.Of(MeterWords.Rate(locale, reading.Value ?? 0)))
        {
            Directions = [Side(locale, new Way(locale, false, reading), spans[0]), Side(locale, new Way(locale, true, reading), spans[1])],
        };
    }

    /// <summary>One direction's words and numbers.</summary>
    private readonly record struct Way(Locale Locale, bool Up, MeterReading Reading)
    {
        public double Rate => (Up ? Reading.Second : Reading.Value) ?? double.NaN;

        public string Name => (Up ? NetworkStr.Styles_Network_Up : NetworkStr.Styles_Network_Down).Text(Locale);
    }

    private static MeterDirection Side(Locale locale, Way way, MeterSpan span)
    {
        return new MeterDirection(way.Name, way.Up ? "↑" : "↓", way.Rate, double.IsFinite(way.Rate) ? MeterWords.RateFigure(locale, way.Rate) : new MeterWord("--"))
        {
            Hover = MeterWords.Direction(locale, span, way.Name, MeterWords.Rate(locale, span.Highest)),
            Plot = span.HasReadings ? new MeterPlot(span) { Floor = Sources.NetworkChartFloor } : null,
        };
    }

    private static MeterFacts One(Locale locale, Way way, string title, MeterReading reading, MeterSpan span)
    {
        var facts = new MeterFacts(title, double.IsFinite(way.Rate) ? MeterWords.RateFigure(locale, way.Rate) : new MeterWord("--"));
        if (!span.HasReadings)
        {
            return facts;
        }

        var peak = MeterWords.Peak(locale, MeterWords.Rate(locale, span.Highest), MeterWords.RateHeld(locale));
        var moved = MeterWords.During(locale, span, new MeterWording(MeterWords.Amount(locale, span.Moved), MeterWords.AmountHeld(locale)));
        return facts with
        {
            Contexts = moved,
            Instead = MeterWords.Quiet(locale, span),
            Hover = MeterWords.During(locale, span, peak)[0].Text,
            Plot = new MeterPlot(span) { Floor = Sources.NetworkChartFloor },
        };
    }
}
