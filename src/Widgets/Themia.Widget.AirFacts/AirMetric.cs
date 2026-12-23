using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.Widget.AirFacts;

/// <summary>
/// [S-14680] One kind of the air facts family: one of the air's readings where the user says as a single metric
/// (<see cref="MetricModule"/>), at home in its family under Weather (<see cref="AddFolderId.AirFacts"/>). SPEC.md
/// beside this file.
/// </summary>
public abstract class AirMetricModule(string key)
    : MetricModule(AirKinds.Of(key), AirFactsJsonContext.Default, AddFolderId.AirFacts, AirKinds.Rank(key))
{
    /// <summary>[S-11137] The place's search ([S-3722]); the reading is its kind, never a setting.</summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
        => menu.Lines.AddRange(WeatherPlaceRows.Lines(menu, (AirMetricConfig)config));

    public override FrameworkElement CreateView(IWidgetHost host) => new AirMetricView(host, Enum.Parse<AirFactKind>(Kind.Key));
}

/// <summary>
/// [S-14680] What one air card remembers: its place (the weather family's, [S-2840]) and its trend; its reading is its
/// kind's. It asks for the same air answer as the index (<c>airQuality</c>, [S-5101]); a trend over the hours asks the
/// place's air hours too (the air graph's one answer), only while it draws one.
/// </summary>
public abstract class AirMetricConfig(string key) : WeatherConfig, IInterests, IMetricGraph
{
    /// <summary>The reading its kind shows.</summary>
    [JsonIgnore]
    public AirFactKind Fact { get; } = Enum.Parse<AirFactKind>(key);

    /// <summary>[S-20393] The air's readings are the Copernicus service's, handed out by Open-Meteo: both ask to be credited.</summary>
    [JsonIgnore]
    public override string DataSource => "Copernicus Atmosphere Monitoring Service (CAMS) · Open-Meteo";

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public MetricTrend Trend { get; set; }

    /// <inheritdoc />
    [JsonIgnore]
    public MetricHistory History => AirKinds.Of(Fact.ToString()).History;

    /// <inheritdoc />
    [JsonIgnore]
    public MetricGraph? Graph => AirKinds.Of(Fact.ToString()).Graph;

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Span { get; set; }

    /// <summary>[S-14703] How its graph over the hours is drawn: its kind's graph's default unless another is stored.</summary>
    [JsonIgnore]
    public ChartType Chart
    {
        get => ChartStored ?? DefaultChart;
        set => ChartStored = value == DefaultChart ? null : value;
    }

    /// <summary>[S-14710] The chart type stored: only one other than its kind's default.</summary>
    [JsonPropertyName("chart")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ChartType? ChartStored { get; set; }

    /// <summary>[S-19401] An item's graph is Simple, no words written ([S-17601]): no Detailed to choose.</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    /// <summary>[S-19400] Its style: the thin row by default.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public MetricStyle Style { get; set; }

    MetricKind IMetricStyle.Kind => AirKinds.Of(Fact.ToString());

    /// <summary>[S-14710] The types its kind's graph offers; none without a graph.</summary>
    [JsonIgnore]
    public IReadOnlyList<ChartType> ChartTypes => MetricGraphs.Types(Graph);

    [JsonIgnore]
    public ChartType DefaultChart => MetricGraphs.Default(Graph);

    bool IChartLooks.OffersDetail => false;

    /// <summary>[S-14603] [S-19400] Whether it reads the place's air hours: a graph style draws them or the arrow compares this hour with the last.</summary>
    [JsonIgnore]
    public bool ReadsHours => History == MetricHistory.Series && (MetricRules.GraphAt(MetricRules.Effective((IMetricStyle)this)) is not null || MetricRules.Effective((IMetricTrend)this) != MetricTrend.None);

    /// <summary>[S-20660] The weather's shared cadence, hourly at the most ([S-5101]).</summary>
    CadenceUse? IInterests.Cadence => OnlineCadence.AirUse;

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        var interval = OnlineCadence.Air(interests.Refresh);
        if (AirInterests.For(this, interval) is { } wants)
        {
            interests.Of<AirInterest>().Add(wants);
        }

        if (HoursInterest(interval) is { } hours)
        {
            interests.Of<AirHoursInterest>().Add(hours);
        }
    }

    /// <summary>[S-14603] The place's air hours it asks for at <paramref name="interval"/>: null without a place or a trend over them.</summary>
    public AirHoursInterest? HoursInterest(TimeSpan interval)
        => ReadsHours && WebInput.AreCoordinates(Latitude, Longitude) ? new AirHoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-14603] A trend its reading cannot draw is the one it can, loudly.</summary>
    public override IReadOnlyList<string> Repair()
        => [.. base.Repair(), .. MetricRules.Repair(this) is { } note ? [note] : Array.Empty<string>(), .. ChartLooks.Repair(this, GetType().Name),
            .. MetricGraphs.RepairSpan(this, GetType().Name) is { } span ? [span] : Array.Empty<string>()];

    public override WidgetConfig Clone()
    {
        var copy = (AirMetricConfig)AirKinds.Of(Fact.ToString()).Create();
        CopyTo(copy);
        MetricGraphs.Copy(this, copy);
        return copy;
    }
}

/// <summary>
/// [S-14680] One of the air's readings at the card's place on the single metric's face (<see cref="MetricView"/>), from
/// the same air answer the index draws (<see cref="SkyFeed{TWant, T}"/>); a pollutant's trend over the place's air hours
/// (this hour against the last, the hours from the last on, [S-14603]). A reading kept through a failed refresh stays and
/// the status's problem glyph says so ([S-7042]); with none, the row stays with "--" and why is its tooltip ([S-12813]).
/// </summary>
internal sealed partial class AirMetricView : MetricView
{
    private readonly AirFactKind _fact;
    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private readonly SkyFeed<AirHoursInterest, AirHours> _hours;
    private AirMetricConfig _config;

    /// <summary>The moment the hour under way is found at: now, or the sample moment in a picture.</summary>
    private Func<DateTimeOffset> _clock = () => DateTimeOffset.Now;

    public AirMetricView(IWidgetHost host, AirFactKind fact)
        : base(host, AirKinds.Of(fact.ToString()))
    {
        _fact = fact;
        _config = (AirMetricConfig)AirKinds.Of(fact.ToString()).Create();
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Air, host.Weather.Show),
            () => AirInterests.For(_config),
            Render);
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.AirHours, host.Weather.Show),
            () => _config.HoursInterest(OnlineCadence.Air(UpdateCadence.Current)),
            Render);
    }

    protected override string MetricName => AirFactRules.Name(_fact);

    /// <summary>[S-730] Refresh: the network now.</summary>
    protected override IReadOnlyList<WidgetAction> OwnActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        _hours.Attach(ticker, TimeSpan.FromMinutes(1));
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        var own = Own(config);
        if (own.Latitude != _config.Latitude || own.Longitude != _config.Longitude)
        {
            Restart();
        }

        _config = own;
        _feed.Reload();
        _hours.Reload();
    }

    protected override void OnDetach()
    {
        _feed.Detach();
        _hours.Detach();
    }

    private void Refresh()
    {
        _feed.Refresh();
        if (_config.ReadsHours)
        {
            _hours.Refresh();
        }
    }

    /// <summary>The card's config, or its kind's default for one that is not (never another reading's).</summary>
    private AirMetricConfig Own(WidgetConfig config)
        => config is AirMetricConfig own && own.Fact == _fact ? own : (AirMetricConfig)AirKinds.Of(_fact.ToString()).Create();

    /// <summary>[S-5103] [S-14714] The index's scale: the place's (European in Europe, else the US index), as the air widget's Automatic.</summary>
    private static AirQualityScale IndexScale(AirMetricConfig config) => AirQualityRules.Resolve(AirQualityScale.Auto, config.Latitude, config.Longitude);

    private void Render()
    {
        if (_feed.Held is not { Value: { } air } held)
        {
            // [S-12813] [S-18673] A real error with nothing held is the message; loading, offline and no data keep the row, "--",
            // the reason its tooltip.
            if (!PresentFault(_feed.Status, Refresh))
            {
                Present(new MetricShown(MetricValue.Unread) { Why = OnlineParts.Caption(_feed.Status) });
            }

            return;
        }

        PresentFault(FetchStatus.Ok, Refresh);

        var (share, figure) = AirFactRules.Gauge(_fact, air, IndexScale(_config));
        var shown = new MetricShown(AirFactRules.Metric(_fact, air, IndexScale(_config)))
        {
            Reading = held.At.UtcTicks,
            Problems = OnlineParts.Problems(held),
            Share = share,
            GaugeValue = figure,
        };
        if (History == MetricHistory.Series && _hours.Held is { Value: { } hours })
        {
            // [S-14711] The graph's window: the hours its span holds.
            var span = MetricGraphs.EffectiveSpan(_config);
            var (direction, series) = MetricRules.Hours(hours.Hours, h => h.At, h => AirFactRules.Hourly(_fact, h, IndexScale(_config)), 1, _clock(), span);
            shown = shown with { Direction = direction, Series = series, Slots = span };
        }

        Present(shown);
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AirIndexConfig))]
[JsonSerializable(typeof(AirUvConfig))]
[JsonSerializable(typeof(AirPm25Config))]
[JsonSerializable(typeof(AirPollenConfig))]
[JsonSerializable(typeof(AirPm10Config))]
[JsonSerializable(typeof(AirOzoneConfig))]
[JsonSerializable(typeof(AirAlderConfig))]
[JsonSerializable(typeof(AirBirchConfig))]
[JsonSerializable(typeof(AirGrassConfig))]
[JsonSerializable(typeof(AirMugwortConfig))]
[JsonSerializable(typeof(AirOliveConfig))]
[JsonSerializable(typeof(AirRagweedConfig))]
internal sealed partial class AirFactsJsonContext : JsonSerializerContext;
