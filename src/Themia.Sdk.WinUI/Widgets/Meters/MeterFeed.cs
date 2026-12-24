using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;

namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-17862] What a meter widget's view is told: a reading to show, a moment of its history to stand at, and when to hold
/// its face's scale meanwhile. The view fills its bases with them; the feed draws nothing.
/// </summary>
public interface IMeterFace
{
    /// <summary>[S-6330] One reading, at once, in the role its pressure paints (<see cref="MeterPlan.Role"/>).</summary>
    void Show(MeterReading reading, ColourRole role);

    /// <summary>[S-11912] [S-11914] The reading standing at a moment pointed at on a chart: <paramref name="value"/> then, <paramref name="caption"/> its time.</summary>
    void Moment(string value, string caption);

    /// <summary>[S-12814] WR-12: hold the face's scale while it stands at a moment (true), let it go after (false).</summary>
    void Hold(bool held);
}

/// <summary>
/// [S-17862] A meter widget's non-visual plumbing (owner, 2026-12-09: "the metric view should be removed as it does not fit
/// into our concept. (the features of it should be moved into the individual widgets)"): it watches its source's hub series
/// ([S-2504], [S-2506], [S-2513]), tells absent from waiting ([S-433], [S-1940]: the stand-in history and the disabled look,
/// <see cref="UnavailableLook"/>), takes part in the view's links (a moment pointed at, [S-11910]..[S-11914]; a drive,
/// [S-11953]), lights the card while a click opens something ([S-15745]) and hands each reading to its widget's own view
/// (<see cref="IMeterFace"/>), which fills the bases. It holds no element and lays nothing out.
/// </summary>
public sealed class MeterFeed : IMeterFeed
{
    private const string Scope = "meter";

    private readonly IWidgetHost _host;
    private readonly FrameworkElement _view;
    private readonly IMeterFace _face;
    private readonly WidgetLinks _links = new();
    private readonly OpensLight? _opensLight;
    private readonly LinkCard<DriveLink>? _driveCard;

    private WidgetConfig _config;
    private IWidgetSurface? _surface;
    private ISeriesWatch? _watch;
    private SeriesInterest? _series;
    private MeterReading? _last;
    private int _capacity = 60;

    // [S-1941] The history drawn in the series' place: the empty plot of a thing not on this machine.
    private Func<int, IReadOnlyList<SeriesPoint>>? _standIn;

    // [S-433] [S-1940] The source said the thing measured is gone (an adapter unplugged): its reason, the series ignored.
    private string? _absent;

    // [S-1881] Until Attach: a parked view watches nothing, whatever config it is handed.
    private bool _detached = true;

    /// <summary>[S-11912] The moment the reading stands at now, or null while it is live.</summary>
    private InstantLink? _standsAt;

    /// <param name="host">The widget's host: the system hub, the launcher.</param>
    /// <param name="view">The widget's view: the card the links, the hover light and the unavailable look act on.</param>
    /// <param name="source">The kind's reading.</param>
    /// <param name="face">The view, told each reading.</param>
    /// <param name="lights">Whether the feed lights the view where a click opens something; not where its <c>MeterFrame</c> does.</param>
    public MeterFeed(IWidgetHost host, FrameworkElement view, MeterSource source, IMeterFace face, bool lights = true)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        Source = source ?? throw new ArgumentNullException(nameof(source));
        _face = face ?? throw new ArgumentNullException(nameof(face));
        _config = WidgetConfig.CreateDefault(source.Kind);

        // [S-11910] The moment pointed at on the view's history charts; never taken from the pointer (no meter face is a
        // chart to stand on).
        if (source.Instant is { } instant)
        {
            _ = new ChartMoments(_links, instant, view, static _ => null, () => Subject, static _ => { }, OnInstant, static () => false);
        }

        // [S-11953] The drive pointed at on the view, for a meter of one drive.
        if (source.Drive is { } drive)
        {
            _driveCard = new LinkCard<DriveLink>(_links, drive, view);
        }

        // [S-15745] A meter that opens something on a click (Task Manager) lights as one item under the pointer.
        _opensLight = !lights ? null : new OpensLight(view, () => !_detached && _surface?.EditMode != true && Opens is not null);
    }

    /// <summary>The kind's reading.</summary>
    public MeterSource Source { get; }

    /// <summary>The config in force (the kind's default before the first).</summary>
    public WidgetConfig Config => _config;

    /// <summary>The newest reading shown, or what the meter shows before one.</summary>
    public MeterReading Last => _last ?? Source.Waiting;

    /// <summary>[S-2001] What a click on the card opens.</summary>
    public CardOpen? Opens => Source.Opens(_config);

    /// <summary>[S-1167] The source's commands for the card's menu.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => Source.ContextActions(this);

    /// <summary>[S-1123] [S-6706] The role a reading paints in.</summary>
    public ColourRole Role(MeterReading reading) => MeterPlan.Role(Source.PressureOf(reading), reading.Absent);

    /// <summary>[S-1161] A reading's tooltip: what it is about while available, why not while it waits; none for a thing not here (the card says it).</summary>
    public string? Tip(MeterReading reading) => reading.Available ? Source.ReadingTip : reading.Absent ? null : reading.Reason;

    /// <summary>[S-1167] Keep the surface: its edit mode and its links.</summary>
    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>Start: watch the config's series and join the view's links.</summary>
    public void Attach(WidgetConfig config)
    {
        _detached = false;
        ApplyConfig(config);
        _links.Join(_surface?.Links);
        _driveCard?.Publishes(_view);
        _opensLight?.Attach();
    }

    /// <summary>
    /// A new config: the source takes it, the drive it is about, the graph's span; the series watched again only when it
    /// names another ([S-2504]: dragging a slider never drops the watch); the last reading shown again otherwise ([S-17720]).
    /// </summary>
    public void ApplyConfig(WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _config = config.Kind == Source.Kind ? config : WidgetConfig.CreateDefault(Source.Kind);
        Source.ApplyConfig(_config, this);
        if (_driveCard is { } card)
        {
            card.Key = Source.DriveOf(_config);
        }

        // [S-1121] The span at the series' spacing ([S-2512]: a ping point is five seconds).
        var series = Source.Series(_config);
        _capacity = MeterTiming.Points(MeterTiming.SpanChoices[0], series.Key.PeriodSeconds);
        _tracks = null;
        if (!Rewatch(series) && _last is { } last)
        {
            Present(last);
        }
    }

    public void Detach()
    {
        _detached = true;
        _opensLight?.Detach();
        _driveCard?.Release();
        _links.Leave();
        _standsAt = null;

        // [S-2513] The series and its history stay in the hub while the state wants them, so the meter built in this
        // one's place (a view switch, edit mode) picks them up.
        _watch?.Dispose();
        _watch = null;
        _series = null;
        _programs?.Dispose();
        _programs = null;
        _tracks = null;
        Source.Unwatch();
    }

    /// <inheritdoc />
    public IReadOnlyList<SeriesPoint> Recent => _standIn is not null ? [] : (IReadOnlyList<SeriesPoint>?)_watch?.History(_capacity) ?? [];

    /// <summary>[S-2510] A read outside the cadence (Refresh). Not while detached.</summary>
    public void SampleNow()
    {
        if (!_detached)
        {
            _watch?.Refresh();
        }
    }

    /// <summary>
    /// [S-433] [S-1940] The source says the thing measured is gone (no adapter at its place) or back: gone, the meter is
    /// drawn absent with the reason on hover and the series ignored until it is back.
    /// </summary>
    public void SetAbsent(string? reason)
    {
        if (reason == _absent)
        {
            return;
        }

        var back = _absent is not null && reason is null;
        _absent = reason;
        if (reason is not null)
        {
            Present(MeterReading.Missing(reason));
        }
        else if (back)
        {
            Present(_watch?.Latest ?? Source.Waiting);
        }
    }

    /// <summary>
    /// [S-17603] The reading's history as the item base's graph: its series' points the hub holds over the span (the
    /// stand-in line for a thing not here, [S-1941]), one series a reading ([S-17721]) or two readings in their shades ([S-20103]), against the kind's own scale
    /// ([S-1124]), in the type the config says ([S-17720]).
    /// </summary>
    public ItemGraph Graph(ColourRole role)
    {
        var span = _capacity;
        var points = _standIn is { } still ? still(span) : (IReadOnlyList<SeriesPoint>?)_watch?.History(span) ?? [];
        var added = _standIn is not null ? points.Count : _watch?.Added ?? points.Count;
        var values = points.Select(Source.GraphValue).ToArray();
        var second = _standIn is not null ? null : points.Select(Source.GraphSecond).ToArray();
        var type = _config is IChartLooks looks ? ChartLooks.Effective(looks) : ChartType.Area;
        return new ItemGraph(values, second, 0, Source.Scale.Ceiling(values, []), ItemGraphScale.Fixed, role, span, added, type);
    }

    /// <summary>
    /// [S-6302] [S-17860] A reading on the gauge base: its share on the arc in <paramref name="role"/> ([S-1941]: the middle
    /// for a thing not here), its figure and unit in the ring and the kind's name under it (owner, 2026-12-09: "for gauge i
    /// like name under arc"; no glyph), the figure disabled without a reading.
    /// </summary>
    public GaugeFill Gauge(MeterReading reading, ColourRole role)
    {
        var split = ReadoutRules.Split(reading.Primary);
        return new GaugeFill(
            Share(reading),
            split.Value,
            split.Unit,
            Title: Source.ReadingTitle,
            Segments: Source.Sections,
            Role: ArcRole(reading, role),
            ValueRole: reading.Available ? null : ColourRole.TextDisabled) { Mark = Source.Badge(reading) };
    }

    /// <summary>[S-11914] A moment on the gauge base: its value in the ring, its time beside it, the name under it; the arc at the last reading's.</summary>
    public GaugeFill Gauge(string value, string caption)
    {
        var split = ReadoutRules.Split(value);
        var last = Last;
        return new GaugeFill(Share(last), split.Value, split.Unit, Title: Source.ReadingTitle, Segments: Source.Sections, Role: ArcRole(last, Role(last)), Aside: caption) { Mark = Source.Badge(last) };
    }

    /// <summary>[S-1123] [S-18662] The gauge's share: as the reading reads (whole percent), so its segment is the one its pressure says ([S-1941]: the middle for a thing not here).</summary>
    private static double Share(MeterReading reading)
        => reading.Available ? MeterPressures.AsRead(Unavailable.Fraction(reading) ?? 0) : Unavailable.Fraction(reading) ?? 0;

    /// <summary>
    /// [S-18661] [S-18662] The arc's role the gauge is told: none where the kind has segments and a reading (the segment's
    /// colour, which is its pressure's), else <paramref name="role"/> (a thing not here, a kind's own pressure without segments).
    /// </summary>
    private ColourRole? ArcRole(MeterReading reading, ColourRole role)
        => Source.Sections.Count > 0 && !reading.Absent ? null : role;

    /// <summary>
    /// [S-17190] [S-11912] The items at a moment: the first (the network's download) with its value then and its time in the
    /// detail's place; null where the reading has none.
    /// </summary>
    public IReadOnlyList<Item>? Items(string value, string caption)
    {
        var items = Source.Items(Last, ColourRole.Accent);
        if (items.Count == 0)
        {
            return null;
        }

        var split = ReadoutRules.Split(value);
        return [items[0] with { End = ItemEnd.Reading(split.Value, split.Unit), Subtitle = caption }, .. items.Skip(1)];
    }

    /// <summary>[S-17190] The item base's draw of <paramref name="items"/>: the device item, its bar where one has a share, even columns for two.</summary>
    public static ItemDraw Draw(IReadOnlyList<Item> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new ItemDraw([], ItemShape.Device with { Bar = items.Any(i => i.Bar is not null) });
    }

    // ---- [S-20964] the reading as facts --------------------------------------------------------------

    private MeterSpanTrack[]? _tracks;
    private IFeedWatch<IReadOnlyList<ProcessSample>?>? _programs;
    private bool _naming;

    /// <summary>The newest reading the source gave, and when: what an old card shows ([S-20968]).</summary>
    private MeterReading? _read;
    private DateTimeOffset _readAt;
    private SeriesPoint _pointed;

    /// <summary>[S-20964] A reading as its kind's facts, with the figure's colour ([S-20955]) and what every kind says alike.</summary>
    public MeterFacts Facts(MeterReading reading)
    {
        var spans = Spans();

        // [S-20968] The source stopped answering: what it said last, dimmed, over a graph that ends there.
        var old = MeterStale.Of(reading, _read, spans[0]);
        var missing = reading;
        reading = old ?? reading;
        var told = new MeterTold(reading, spans, Source.UsedBy is { } by && reading.Available ? Programs(by) : [], DateTimeOffset.Now)
        {
            Held = MeterPoints.Of(_watch, _standIn, MeterTiming.Points(MeterTiming.MaxSpanSeconds, (int)Period.TotalSeconds), _tracks is { Length: > 0 } tracks ? tracks[0].Added : 0),
        };
        var facts = reading.Available ? Source.Say(told) : Source.SayMissing(told with { Reading = missing with { Reason = MeterStale.Sentence(missing.Reason) } });
        var titles = Source.Titles;
        facts = facts with
        {
            ShortTitles = facts.ShortTitles.Count > 0 ? facts.ShortTitles : [.. titles.Skip(1)],
            Role = facts.Role == ColourRole.TextPrimary ? MeterWarning.Figure(Source.PressureOf(reading), reading.Available) : facts.Role,
            LegendStart = facts.LegendStart.Length > 0 ? facts.LegendStart : MeterWords.Legend(told.Locale, told.Span),
            Tooltip = facts.Tooltip.Length > 0 ? facts.Tooltip : Tooltip(facts),
        };
        if (old is not null)
        {
            var since = AnswerSay.From(told.Locale, TimeOnly.FromDateTime(_readAt.LocalDateTime));
            facts = facts with { Role = ColourRole.TextTertiary, Stale = since, Instead = [], Tooltip = ReadingTexts.Values([facts.Tooltip, since]) };
        }

        return facts;
    }

    /// <summary>[S-11912] The facts at the moment pointed at: each figure as it was then, and <paramref name="caption"/>, when that was, for what it means.</summary>
    public MeterFacts FactsAt(string caption)
    {
        var facts = Facts(Last) with { Stale = null };
        if (facts.Directions.Count > 0)
        {
            return facts with
            {
                Directions = [.. facts.Directions.Select((d, i) => d with
                {
                    Figure = Source.Figure(Source.SpanValue(_pointed, i)),
                    Contexts = [Str.Readings_At.Format(("what", d.Name), ("time", caption)), caption, d.Name],
                })],
            };
        }

        return facts with
        {
            Figure = Source.Figure(Source.SpanValue(_pointed, 0)),
            Lead = null,
            ShortLead = null,
            FigureAtEnd = false,
            Role = ColourRole.TextPrimary,
            SmallContexts = [caption],
            Contexts = [caption],
            BesideContexts = null,
            LegendContexts = null,
            Rows = [.. facts.Rows.Select(r => r with { Line = null })],
            Asides = [],
        };
    }

    /// <summary>All of it in a line: its name, its figure and what it means.</summary>
    private static string Tooltip(MeterFacts facts)
    {
        static string Said(IEnumerable<MeterWord> words) => string.Concat(words.Select(w => w.Value + w.Unit));
        return facts.Directions.Count > 0
            ? ReadingTexts.Values([facts.Title, .. facts.Directions.Select(d => $"{(d.Contexts.Count > 0 ? d.Contexts[0].Text : d.Name)}: {Said([d.Figure])}")])
            : ReadingTexts.Values([facts.Title, Said(facts.Lead ?? [facts.Figure]), facts.Contexts.Select(c => c.Text).FirstOrDefault(), facts.Asides.Select(c => c.Text).FirstOrDefault()]);
    }

    /// <summary>[S-20950] What each series did over the config's span, only the points come in since the last time folded.</summary>
    private MeterSpan[] Spans()
    {
        var watch = _watch;
        if (_tracks is null)
        {
            var seconds = _config is ITimeSpan span ? span.SpanSeconds : MeterTiming.MaxSpanSeconds;
            _tracks = [.. Enumerable.Range(0, Source.SpanCount).Select(_ => new MeterSpanTrack(seconds, (int)Period.TotalSeconds, Source.AtRest))];
        }

        if (_standIn is { } still)
        {
            Take(still(_tracks[0].Points), null);
        }
        else if (watch is not null && watch.Added != _tracks[0].Added)
        {
            var missing = watch.Added < _tracks[0].Added ? watch.Added : watch.Added - _tracks[0].Added;
            Take(watch.History((int)Math.Min(_tracks[0].Points, missing)), watch.Added);
        }

        return [.. _tracks.Select(t => t.Read())];

        void Take(IReadOnlyList<SeriesPoint> points, long? added)
        {
            var values = new double[points.Count];
            for (var i = 0; i < _tracks!.Length; i++)
            {
                for (var at = 0; at < values.Length; at++)
                {
                    values[at] = Source.SpanValue(points[at], i);
                }

                _tracks[i].Take(values, added ?? values.Length);
            }
        }
    }

    /// <summary>[S-20964] The card's programs came in or went: what uses the thing most is read, on the process list's own cadence, only while a row stands.</summary>
    public void ReadsPrograms(bool drawn)
    {
        var wanted = drawn && !_detached && Source.UsedBy is not null;
        if (wanted == (_programs is not null))
        {
            return;
        }

        _programs?.Dispose();
        _programs = wanted ? _host.System?.Watch(Sources.Processes, _ => Again()) : null;
        Again();
    }

    /// <summary>What uses the thing most, by the name and the icon each program gives itself.</summary>
    private IReadOnlyList<MeterRow> Programs(ProcessSort by)
    {
        var samples = _programs is { HasValue: true, Value: { } read } ? read : null;
        var paths = new List<string>();
        var rows = MeterPrograms.Rows(Strings.Current, samples, by, s =>
        {
            if (ProcessApps.PathOf(s) is not { } path)
            {
                return default;
            }

            paths.Add(path);
            return (path, ProcessApps.NameOf(path));
        });
        if (!_naming && paths.Count > 0)
        {
            _ = NameAsync(paths);
        }

        return rows;
    }

    /// <summary>Learn what the programs call themselves, then show the rows with it.</summary>
    private async Task NameAsync(IReadOnlyList<string> paths)
    {
        _naming = true;
        try
        {
            if (await ProcessApps.LearnAsync(paths).ConfigureAwait(true))
            {
                Again();
            }
        }
        catch (Exception ex)
        {
            // Nobody awaits it: said here, the rows keep the programs' image names.
            Log.Error(Scope, "showing the programs' names failed", ex);
        }
        finally
        {
            _naming = false;
        }
    }

    private void Again()
    {
        if (_last is { } last)
        {
            Present(last);
        }
    }

#if DEBUG
    /// <summary>[S-1917] Debug renders: the kind's preview states.</summary>
    public IReadOnlyList<string> PreviewStates => ["sample", .. Source.AbsentReading is null ? [] : new[] { "unavailable" }, .. Source.Sections.Count == 0 ? [] : new[] { "caution", "critical" }, .. Source.Made.Keys];

    /// <summary>
    /// [S-15744] "sample": the sample machine's reading, which the render hands the card's host; [S-1940] "unavailable": the
    /// kind's reading for a thing not on this machine; [S-18662] "critical": a share kind at 97 %, in its critical segment,
    /// [S-19681] "caution" at 80 %, in its caution segment;
    /// the live series and the source's own watch let go first.
    /// </summary>
    public void ShowPreviewState(string state)
    {
        if (Source.Made.TryGetValue(state, out var made))
        {
            _watch?.Dispose();
            _watch = null;
            Present(made.Reading);
            _standIn = span => [.. made.Points.TakeLast(span)];
            _tracks = null;
            _face.Show(made.Reading, Role(made.Reading));
            return;
        }

        MeterReading? held = state switch
        {
            "unavailable" => Source.AbsentReading,
            "critical" when Source.Sections.Count > 0 => new MeterReading(Critical, Formatting.Percent(Critical), true),
            "caution" when Source.Sections.Count > 0 => new MeterReading(Caution, Formatting.Percent(Caution), true),
            _ => null,
        };

        if (state is "waiting" or "filling" or "stale")
        {
            // [S-20964] A start: nothing read yet, or the newest twelve minutes alone; [S-20968] a source that answered and then failed.
            var kept = state == "waiting" ? [] : (IReadOnlyList<SeriesPoint>?)_watch?.History(MeterTiming.Points(state == "stale" ? 3600 : 720, (int)Period.TotalSeconds)) ?? [];
            _watch?.Dispose();
            _watch = null;
            if (state == "waiting")
            {
                // Nothing was read, so there is no old reading to go on showing ([S-20968]).
                (_read, _tracks) = (null, null);
            }

            Present(state switch { "waiting" => Source.Waiting, "stale" => MeterReading.Unavailable(Str.Shell_Meter_Unavailable.Text()), _ => Last });
            _standIn = _ => kept;
            _tracks = null;
            _face.Show(Last, Role(Last));
            return;
        }

        if (held is { } reading)
        {
            _watch?.Dispose();
            _watch = null;
            Source.Unwatch();
            _tracks = null;
            Present(reading);
            if (reading.Available && reading.Fraction is { } share)
            {
                _tracks = null;
                // [S-20747] The last of a rise to it, so the graph says what the reading does.
                _standIn = span => [.. Enumerable.Range(0, span).Select(i => new SeriesPoint(share * (0.75 + (0.25 * i / Math.Max(1, span - 1))) * (i % 7 == 3 ? 0.94 : 1)))];
                _face.Show(reading, Role(reading));
            }
        }
    }

    /// <summary>The "critical" state's share: near the top of the scale.</summary>
    private const double Critical = 0.97;

    /// <summary>[S-19681] The "caution" state's share: inside the caution segment.</summary>
    private const double Caution = 0.8;
#endif

    private TimeSpan Period => TimeSpan.FromSeconds(Math.Max(1, (_series ?? Source.Series(_config)).Key.PeriodSeconds));

    private string Subject => LinkInstants.Subject(_series ?? Source.Series(_config));

    /// <summary>[S-2504] Watch the series the config names, only when it names a different one. True when it watched again.</summary>
    private bool Rewatch(SeriesInterest series)
    {
        if (_detached || (_watch is not null && series == _series))
        {
            return false;
        }

        _watch?.Dispose();
        _watch = null;
        _read = null;
        _series = series;
        if (_host.System is not { } hub)
        {
            // Only before the host has started: there is nothing to read from yet.
            Log.Warn(Scope, $"no system hub for {Source.Kind}");
            Present(MeterReading.Unavailable(Str.WidgetsB_Meters_Unavailable.Text()));
            return true;
        }

        _watch = hub.WatchSeries(series, OnUpdate);
        Source.Watch(hub, this);

        // [S-2506] The watch never calls back from inside Watch: the newest reading is read here, so a meter built again
        // (a view switch, edit mode) shows it at once.
        Present(_watch.Latest ?? Source.Waiting);
        return true;
    }

    /// <summary>One read of the series: the reading (its point is in the hub's history the graph reads).</summary>
    private void OnUpdate(SeriesUpdate update)
    {
        if (!_detached && _absent is null)
        {
            Present(update.Reading);
        }
    }

    /// <summary>[S-6330] One reading on screen, at once; [S-1940] [S-82a] not on this machine, the disabled look with its reason.</summary>
    private void Present(MeterReading reading)
    {
        if (_detached)
        {
            return;
        }

        _last = reading;
        if (reading.Available)
        {
            (_read, _readAt) = (reading, DateTimeOffset.Now);
        }
        else if (reading.Absent)
        {
            _read = null;
        }

        UnavailableLook.Say(_view, reading.Absent ? reading.Reason : null);
        _standIn = reading.Absent ? Unavailable.History : null;

        // [S-11912] Not while the reading stands at a moment pointed at on a chart of its subject.
        if (_standsAt is null)
        {
            _face.Show(reading, Role(reading));
        }
    }

    /// <summary>Another widget of the view points at a moment, or let go of it.</summary>
    private void OnInstant(InstantLink? moment)
    {
        if (_detached)
        {
            return;
        }

        if (moment is not null && moment.Subject == Subject && ValueAt(moment.At) is { } value)
        {
            // [S-12814] WR-12: the moment's value and time are drawn at the reading's scale, never a scale of their own.
            _face.Hold(true);
            _standsAt = moment;
            _pointed = value.Point;
            _face.Moment(value.Text, LinkInstants.Caption(moment.At, DateTimeOffset.Now));
        }
        else if (_standsAt is not null)
        {
            _standsAt = null;
            Present(Last);
            _face.Hold(false);
        }
    }

    /// <summary>[S-11913] The reading's own series at <paramref name="at"/>, as the reading writes it; null outside its history.</summary>
    private (SeriesPoint Point, string Text)? ValueAt(DateTimeOffset at)
    {
        if (_watch is not { } watch)
        {
            return null;
        }

        var points = watch.History(MeterTiming.MaxSpanSeconds);
        return LinkInstants.Index(points.Length, Period, DateTimeOffset.Now, at) is { } index && Source.ValueAt(points[index]) is { } text ? (points[index], text) : null;
    }
}
