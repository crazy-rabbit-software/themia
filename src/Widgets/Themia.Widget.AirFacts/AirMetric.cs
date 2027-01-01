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

    /// <summary>[S-24921] The colours of its graph and its levels, where the metric has any.</summary>
    protected override IReadOnlyList<ColourSlot> Colours(WidgetConfig config) => Kind.Key switch
    {
        nameof(AirFactKind.Index) => [.. CommonSlots.Air(AirQualityRules.Resolve(AirQualityScale.Auto, ((AirMetricConfig)config).Latitude, ((AirMetricConfig)config).Longitude) == AirQualityScale.Us), .. CommonSlots.Warnings],
        nameof(AirFactKind.Uv) => [.. CommonSlots.Uv, .. CommonSlots.Warnings],
        nameof(AirFactKind.Pollen) =>
        [
            new(ColourRole.LevelGood, Str.Facts_Level_Pollen_Low.Local()), new(ColourRole.LevelModerate, Str.Facts_Level_Pollen_Moderate.Local()),
            new(ColourRole.LevelBad, Str.Facts_Level_Pollen_High.Local()), CommonSlots.Warnings[0],
        ],
        nameof(AirFactKind.Ozone) or nameof(AirFactKind.Pm10) or nameof(AirFactKind.Pm25) => [CommonSlots.Graph],
        _ => [new(ColourRole.Caution, Str.Facts_Level_Pollen_High.Local())],
    };

    public override FrameworkElement CreateView(IWidgetHost host) => new AirMetricView(host, Enum.Parse<AirFactKind>(Kind.Key));
}

/// <summary>
/// [S-14680] What one air card remembers: its place (the weather family's, [S-2840]); its reading is
/// its kind's. It asks for the same air answer as the index (<c>airQuality</c>, [S-5101]).
/// </summary>
public abstract class AirMetricConfig(string key) : WeatherConfig, IInterests, IMetric
{
    /// <summary>The reading its kind shows.</summary>
    [JsonIgnore]
    public AirFactKind Fact { get; } = Enum.Parse<AirFactKind>(key);

    MetricKind IMetric.Kind => AirKinds.Of(Fact.ToString());

    /// <summary>[S-20660] The weather's shared cadence, hourly at the most ([S-5101]).</summary>
    CadenceUse? IInterests.Cadence => Use;

    /// <summary>The cadence its answers are asked on.</summary>
    protected virtual CadenceUse Use => OnlineCadence.AirUse;

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public virtual void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        var interval = OnlineCadence.Air(interests.Refresh);
        if (AirInterests.For(this, interval) is { } wants)
        {
            interests.Of<AirInterest>().Add(wants);
        }
    }

    /// <summary>
    /// [S-21971] The place's air hours its graph is drawn from, at <paramref name="interval"/>: null without a place or a graph over them. Only the
    /// card knows whether its box has the graph, so the card asks, never the background sync.
    /// </summary>
    public AirHoursInterest? HoursInterest(TimeSpan interval)
        => AirFactRules.HasHours(Fact) && WebInput.AreCoordinates(Latitude, Longitude) ? new AirHoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    public override WidgetConfig Clone()
    {
        var copy = (AirMetricConfig)AirKinds.Of(Fact.ToString()).Create();
        CopyTo(copy);
        return copy;
    }
}

/// <summary>
/// [S-14680] One of the air's readings at the card's place on the one card (<see cref="MetricView"/>), from the same air answer the
/// index draws (<see cref="SkyFeed{TWant, T}"/>). A reading kept through a failed refresh stays and says since when ([S-7042],
/// [S-21969]); with none the figure is "--" and why its context ([S-12813]).
/// </summary>
internal sealed partial class AirMetricView : MetricView
{
    private readonly AirFactKind _fact;
    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private readonly SkyFeed<AirHoursInterest, AirHours> _hours;
    private AirMetricConfig _config;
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

        // [S-22404] The coming hours, from the same answers, for a box that says anything besides the reading; no other box asks.
        _hours = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.AirHours, host.Weather.Show),
            () => Reach.Context ? _config.HoursInterest(OnlineCadence.Air(UpdateCadence.Current)) : null,
            Render);
    }

    /// <summary>[S-730] Refresh: the network now.</summary>
    public override IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), Refresh)] : [];

    private void Refresh()
    {
        _hours.Refresh();
        _feed.Refresh();
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _config = Own(config);
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        _hours.Attach(ticker, TimeSpan.FromMinutes(1));
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        _config = Own(config);
        _hours.Reload();
        _feed.Reload();
    }

    protected override void OnDetach()
    {
        _feed.Detach();
        _hours.Detach();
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
            // [S-12813] [S-18673] A real error with nothing held is the message; loading, offline and no data keep the card, "--",
            // the reason its context.
            if (!PresentFault(_feed.Status, _feed.Refresh))
            {
                Present(AirRecord.Unread(_fact, IndexScale(_config), OnlineParts.Caption(_feed.Status)));
            }

            return;
        }

        PresentFault(FetchStatus.Ok, _feed.Refresh);
        var record = new AirRecord(_fact, air, Reach.Context ? _hours.Held?.Value : null, IndexScale(_config), _clock(), TimeZoneInfo.Local);
        if (Kind.Hours is { } hours && _config is IMetricSpan graph)
        {
            record = record with { Span = hours.Of(graph.Span) };
        }

        Present(record.Card() with { Stale = OnlineParts.Since(held), Where = _config.LocationName });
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

/// <summary>[S-22966] A kind of the family with a graph over time, and so with a type of it and [S-21973] the hours it is of.</summary>
public abstract class AirGraphConfig(string key) : AirMetricConfig(key), IGraphLook, IMetricSpan
{
    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Span { get; set; }

    /// <inheritdoc />
    public ChartType Chart { get; set; } = ChartType.Bars;

    public override WidgetConfig Clone()
    {
        var copy = (AirGraphConfig)base.Clone();
        (copy.Chart, copy.Span) = (Chart, Span);
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.Value), .. MetricRules.RepairSpan(this, GetType().Name) is { } span ? [span] : Array.Empty<string>()];
}
