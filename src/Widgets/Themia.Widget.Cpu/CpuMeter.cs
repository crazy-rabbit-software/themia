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
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Cpu;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1140] Processor load across all cores as the meters' facts: is it busy, and with what.</summary>
internal sealed class CpuMeter : MeterSource
{
    private IFeedWatch<CpuFigures>? _figures;
    private IFeedWatch<IReadOnlyList<double>>? _cores;
    private ISystemFeeds? _hub;
    private bool _processors;
    private bool _counted;
    private int _span = MeterTiming.Automatic;
    private readonly WatchSlot<PerformanceSnapshot> _counts = new();
    private readonly List<(ISeriesWatch Watch, MeterSpanTrack? Track)> _courses = [];

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => CpuModule.Opens;

    /// <summary>[S-24068] The processor's load as a desktop icon.</summary>
    public override DeskThing? Icon(WidgetConfig config) => DeskThings.Of(Strings.Current, DeskReading.Cpu);

    public override WidgetId Kind => new("cpu");

    /// <summary>[S-1123] Caution from 70 %, Critical from 90 %.</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    public override MeterFacts Say(MeterTold told)
    {
        return Say(told.Locale, told.Reading, told.Span, _figures is { HasValue: true, Value: { } read } ? read : null)
            with { Cores = _cores is { HasValue: true, Value: { } cores } ? cores : [], CoreCourses = Courses() };
    }

    /// <summary>[S-24835] One of the processor's facts, as its own card says it.</summary>
    public override FactCard? Metric(MeterTold told, string key)
        => _figures is { HasValue: true, Value: { } read }
            ? CpuCards.Of(key, new CpuRead(read with { Processes = Counted?.Processes, Threads = Counted?.Threads, Handles = Counted?.Handles }, told.Now, []))
            : null;

    private PerformanceFigures? Counted => _counts.HasValue ? _counts.Value.Figures : null;

    /// <summary>[S-24834] Each processor's history over the config's span, only the points come in since the last time folded.</summary>
    private IReadOnlyList<MeterPlot> Courses()
    {
        var plots = new MeterPlot[_courses.Count];
        for (var i = 0; i < plots.Length; i++)
        {
            var (watch, track) = _courses[i];
            var period = watch.Interest.Key.PeriodSeconds;
            if (track?.PeriodSeconds != period)
            {
                // None yet, another span, or [S-24830] read at another cadence.
                _courses[i] = (watch, track = new MeterSpanTrack(_span, period));
            }

            if (watch.Added != track.Added)
            {
                var missing = watch.Added < track.Added ? watch.Added : watch.Added - track.Added;
                track.Take([.. watch.History((int)Math.Min(track.Wanted, missing)).Select(static p => p.First)], watch.Added);
            }

            plots[i] = new MeterPlot(track.Read(), 1);
        }

        return plots;
    }

    /// <summary>[S-24834] A history a processor there is: their number is known with their first read.</summary>
    private void Follow(IReadOnlyList<double> loads)
    {
        if (_hub is not { } hub || loads.Count == _courses.Count)
        {
            return;
        }

        LetGo();
        var cores = FeedKey.Create(SystemSource.CpuCores);
        for (var i = 0; i < loads.Count; i++)
        {
            _courses.Add((hub.WatchSeries(CpuConfig.Core(cores, i), static _ => { }), null));
        }
    }

    private void LetGo()
    {
        foreach (var (watch, _) in _courses)
        {
            watch.Dispose();
        }

        _courses.Clear();
    }

    /// <summary>[S-1140] The facts of a load, what its span did and the processor's figures.</summary>
    internal static MeterFacts Say(Locale locale, MeterReading reading, MeterSpan span, CpuFigures? figures)
    {
        ArgumentNullException.ThrowIfNull(span);
        var most = Formatting.Percent(locale, 1);
        var warm = figures?.Temperature is { } t ? CpuDetailRules.Celsius(locale, t.Celsius) : null;
        var facts = new MeterFacts(CpuStr.WidgetsA_Catalog_Cpu_Label.Text(locale), MeterWords.ShareFigure(locale, reading.Fraction ?? 0))
        {
            Share = reading.Fraction,
        };
        if (!span.HasReadings)
        {
            return facts;
        }

        var average = MeterWords.Average(locale, Formatting.Percent(locale, span.Average), most);
        var peak = MeterWords.Peak(locale, Formatting.Percent(locale, span.Highest), most);
        return facts with
        {
            Contexts = [warm is null ? average : warm],
            Hover = MeterWords.During(locale, span, peak)[0].Text,
            Plot = new MeterPlot(span, 1),
        };
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _figures?.Dispose();
        _figures = hub.Watch(Sources.Processor, _ => host.MetricsRead()); // read after the counts, so once for both
        _hub = hub;
        WatchCores();
    }

    /// <summary>[S-22610] The processors are read only while they are what the card draws.</summary>
    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
    {
        _processors = config is CpuConfig { ShowsProcessors: true };
        _counted = config is CpuConfig { Counts: true };
        if (config is ITimeSpan { SpanInForce: var span } && span != _span)
        {
            _span = span;
            for (var i = 0; i < _courses.Count; i++)
            {
                _courses[i] = (_courses[i].Watch, null);
            }
        }

        WatchCores();
    }

    private void WatchCores()
    {
        if (!_counted)
        {
            _counts.Release();
        }
        else if (_hub is { } feeds)
        {
            _counts.Hold(feeds, Sources.Performance, static _ => { });
        }

        if (!_processors)
        {
            LetGo();
            _cores?.Dispose();
            _cores = null;
        }
        else if (_hub is { } hub && _cores is null)
        {
            _cores = hub.Watch(Sources.CpuCores, Follow);
            if (_cores.HasValue)
            {
                Follow(_cores.Value);
            }
        }
    }

    public override void Unwatch()
    {
        _figures?.Dispose();
        _figures = null;
        _counts.Release();
        LetGo();
        _cores?.Dispose();
        (_cores, _hub) = (null, null);
    }
}
