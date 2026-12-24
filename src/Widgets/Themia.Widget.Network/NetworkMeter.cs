using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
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
    private IFeedWatch<ThroughputSample?>? _samples;
    private string? _adapter;
    private string? _adapterName;

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => NetworkReadingModule.Opens;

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
        => (_adapter, _adapterName) = config is NetworkReadingConfig reading ? (reading.Adapter, reading.AdapterName) : (null, null);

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
        var sample = _samples is { HasValue: true, Value: { } all } ? NetworkAdapterRules.Narrow(all, _adapter) : null;
        var facts = Say(told.Locale, role, Titles[0], told.Reading, told.Spans, sample, told.Now);
        if (role == NetworkRole.Both)
        {
            return facts;
        }

        // [S-1194] Download and Upload stand side by side: one box, one form.
        var other = role == NetworkRole.Upload ? NetworkRole.Download : NetworkRole.Upload;
        var names = new NetworkMeter(other) { _adapter = _adapter, _adapterName = _adapterName }.Titles;
        return facts with { ShortTitles = [.. Titles.Skip(1)], Twin = Say(told.Locale, other, names[0], told.Reading, told.Spans, sample, told.Now) with { ShortTitles = [.. names.Skip(1)] } };
    }

    /// <summary>[S-1193] [S-1194] The facts of a throughput: both directions, or the one the kind is about.</summary>
    internal static MeterFacts Say(Locale locale, NetworkRole role, string title, MeterReading reading, IReadOnlyList<MeterSpan> spans, ThroughputSample? sample, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(spans);
        InterfaceRate[] busy = [.. (sample?.Interfaces ?? []).OrderByDescending(i => i.Total).ThenByDescending(i => i.SessionDown + i.SessionUp)];
        var carrier = busy.Length > 0 ? busy[0] : (InterfaceRate?)null;
        if (role != NetworkRole.Both)
        {
            return One(locale, new Way(locale, role == NetworkRole.Upload, reading, sample), title, reading, spans[0], carrier, now);
        }

        InterfaceRate[] others = [.. busy.Where(i => i.Total >= MeterWords.AtRest || i.SessionDown + i.SessionUp > 0)];
        return new MeterFacts(title, MeterWord.Of(MeterWords.Rate(locale, reading.Value ?? 0)))
        {
            Directions = [Side(locale, new Way(locale, false, reading, sample), spans[0], others, now), Side(locale, new Way(locale, true, reading, sample), spans[1], others, now)],
            OthersTitle = NetworkStr.Styles_Network_ByConnection.Text(locale),

            // The one connection that carries all of it, where the title does not name it; of several none is said for the sum. A tunnel (an
            // adapter of no medium of its own) goes over another, so it does not count beside one that has a medium.
            Contexts = (others.Any(i => i.Medium != AdapterMedium.Other) ? [.. others.Where(i => i.Medium != AdapterMedium.Other)] : others) is [{ Name: { Length: > 0 } name }] && !title.EndsWith($"({name})", StringComparison.Ordinal) ? [name] : [],
        };
    }

    /// <summary>One direction's words and numbers.</summary>
    private readonly record struct Way(Locale Locale, bool Up, MeterReading Reading, ThroughputSample? Sample)
    {
        public double Rate => (Up ? Reading.Second : Reading.Value) ?? double.NaN;

        public string Name => (Up ? NetworkStr.Styles_Network_Up : NetworkStr.Styles_Network_Down).Text(Locale);

        public string Verb => (Up ? NetworkStr.Styles_Network_SentAlone : NetworkStr.Styles_Network_ReceivedAlone).Text(Locale);

        public MeterWording Moved(double bytes) => new(Amount(MeterWords.Amount(Locale, bytes)), Amount(MeterWords.AmountHeld(Locale)));

        private string Amount(string size) => (Up ? NetworkStr.Styles_Network_Sent : NetworkStr.Styles_Network_Received).Format(Locale, ("size", size));

        public double? Session => Sample is { } s ? Math.Max(0, Up ? s.SessionUp : s.SessionDown) : null;

        public MeterRow? Since => Session is { } bytes
            ? MeterRow.Of(NetworkStr.Styles_Network_Since.Text(Locale), MeterWords.Amount(Locale, bytes), NetworkStr.Styles_Network_SinceShort.Text(Locale)) with { Held = MeterWords.AmountHeld(Locale) }
            : null;
    }

    private static MeterDirection Side(Locale locale, Way way, MeterSpan span, IReadOnlyList<InterfaceRate> others, DateTimeOffset now)
    {
        List<MeterRow> rows = [];
        if (span.HasReadings)
        {
            rows.Add(MeterRow.Of(way.Verb, MeterWords.Amount(locale, span.Moved)) with { Held = MeterWords.AmountHeld(locale) });
            rows.Add(MeterWords.AverageRow(locale, MeterWords.Rate(locale, span.Average), MeterWords.RateHeld(locale)));
        }

        if (way.Since is { } since)
        {
            rows.Add(since);
        }

        return new MeterDirection(way.Name, way.Up ? "↑" : "↓", way.Rate, double.IsFinite(way.Rate) ? MeterWords.RateFigure(locale, way.Rate) : new MeterWord("--"))
        {
            Contexts = MeterWords.Direction(locale, span, way.Name, MeterWords.Rate(locale, span.Highest), MeterWords.RateHeld(locale)),
            Rows = rows,
            Others = [.. others.Select(i => MeterRow.Thing(i.Name, MeterWords.Rate(locale, way.Up ? i.Up : i.Down)))],
            Plot = span.HasReadings ? new MeterPlot(span) { Floor = Sources.NetworkChartFloor } : null,
            PeakAt = span.HasReadings ? MeterWords.PeakAt(locale, span, now) : string.Empty,
        };
    }

    private static MeterFacts One(Locale locale, Way way, string title, MeterReading reading, MeterSpan span, InterfaceRate? carrier, DateTimeOffset now)
    {
        var other = new Way(locale, !way.Up, reading, way.Sample);
        List<MeterRow> rows = [];
        if (span.HasReadings)
        {
            rows.Add(MeterWords.AverageRow(locale, MeterWords.Rate(locale, span.Average), MeterWords.RateHeld(locale)));
        }

        if (double.IsFinite(other.Rate))
        {
            rows.Add(MeterRow.Of(Strings.Format(locale, Str.Readings_Now, ("what", Strings.Get(locale, other.Up ? Str.Details_Network_Upload : Str.Details_Network_Download))), MeterWords.Rate(locale, other.Rate), other.Name) with { Held = MeterWords.RateHeld(locale) });
        }

        if (way.Since is { } since)
        {
            rows.Add(since);
        }

        if (carrier is { } c)
        {
            MeterWording value = c.Name;
            rows.Add(MeterRow.Of(
                NetworkStr.Styles_Network_Connection.Text(locale),
                c.LinkBitsPerSecond > 0 ? MeterWords.And(locale, value, NetworkDetailRules.LinkSpeed(locale, c.LinkBitsPerSecond)).Text : c.Name,
                NetworkStr.Styles_Network_Over.Text(locale)));
        }

        var facts = new MeterFacts(title, double.IsFinite(way.Rate) ? MeterWords.RateFigure(locale, way.Rate) : new MeterWord("--")) { Rows = rows };
        if (!span.HasReadings)
        {
            return facts;
        }

        var peak = MeterWords.Peak(locale, MeterWords.Rate(locale, span.Highest), MeterWords.RateHeld(locale));
        var moved = MeterWords.During(locale, span, way.Moved(span.Moved), new MeterWording(MeterWords.Amount(locale, span.Moved), MeterWords.AmountHeld(locale)));
        return facts with
        {
            Contexts = moved,
            Instead = MeterWords.Quiet(locale, span),
            Asides = MeterWords.During(locale, span, peak),
            LegendEnds = MeterWords.LegendEnds(locale, span, peak, now),
            Plot = new MeterPlot(span) { Floor = Sources.NetworkChartFloor },
        };
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _samples?.Dispose();
        _samples = hub.Watch(Sources.Network, _ => { });
    }

    public override void Unwatch()
    {
        _samples?.Dispose();
        _samples = null;
    }
}
